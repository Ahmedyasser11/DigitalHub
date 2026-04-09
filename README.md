# Digital Hub API

This repo is an ASP.NET Core Web API built for a backend technical exercise: an **event-driven audit trail** on top of **Clean Architecture** and **CQRS**. The idea is straightforward — when someone enrolls in a course or pays for one, we still answer the HTTP request quickly, while audit rows are written in the background so logging never becomes the bottleneck.

What follows matches what the brief asked for in the README: how the solution is laid out, how auditing actually works, and how to run it on your machine. After that, there is an **Extra** section for everything we added beyond the original PDF (auth, payments, optional search, and so on).

---

## Project structure

The solution is split the way most Clean Architecture samples are, with dependencies pointing inward so the domain never depends on infrastructure.

**Domain** (`DigitalHub.Domain`) holds the entities and nothing else: `ApplicationUser` (the “user” in the assignment is modeled here via ASP.NET Identity), `Course`, `Enrollment`, `Payment`, and `AuditLog`. There are no framework references in the domain layer beyond what Identity needs for the user type.

**Application** (`DigitalHub.Application`) is where commands and queries live. MediatR wires handlers, FluentValidation runs before handlers, and interfaces like `IApplicationDbContext` and `IAuditEventPublisher` keep the application layer testable and free of EF or hosting details.

**Infrastructure** (`DigitalHub.Infrastructure`) implements those abstractions: EF Core against PostgreSQL, the in-memory audit channel, a `BackgroundService` that persists audit rows, and optionally RabbitMQ plus Elasticsearch for search-heavy reads.

**API** (`DigitalHub.Api`) is thin: controllers, DI composition, JWT configuration, Swagger, and applying migrations when the app starts.

If you prefer a one-glance map:

| Layer | What lives here |
|--------|------------------|
| Domain | Entities (`ApplicationUser`, `Course`, `Enrollment`, `Payment`, `AuditLog`) |
| Application | Commands/queries, validators, audit contracts (`AuditEvent`, `IAuditEventPublisher`) |
| Infrastructure | DbContext, migrations, `AuditEventChannel`, `AuditPersistenceWorker`, optional MQ/ES |
| API | Controllers, auth, Swagger, startup |

---

## How the audit system works

The brief wanted something **event-driven** and **non-blocking**. Here is the actual flow in plain terms.

When a command handler finishes the business work — for example saving a new `Enrollment` — it does **not** insert into `AuditLog` on the same thread in a way that would duplicate heavy work. Instead it builds an `AuditEvent` (who, what action, which entity, when, plus optional JSON metadata) and calls `IAuditEventPublisher.PublishAsync`. That publisher is backed by an **unbounded in-memory channel** (`Channel<AuditEvent>`). Writing to the channel is cheap; the HTTP handler can return right after the domain save succeeds and the event is queued.

A hosted service, `AuditPersistenceWorker`, inherits `BackgroundService` and **reads from that channel in a loop**. For each event it opens a **new DI scope**, grabs a fresh `DbContext`, inserts one `AuditLog` row (mapping `UserId`, `Action`, `EntityName`, `EntityId`, `CreatedAt`, `Metadata`), and saves. So the expensive part — talking to PostgreSQL for audit — happens off the request path.

Enrollment emits an audit with action `EnrollCourse` (entity points at the course; extra detail sits in `Metadata`). Paying for a course emits `PayCourse`. Other features (user CRUD, course CRUD, unenroll) also emit audits so the log stays useful beyond the two core scenarios.

If you enable RabbitMQ in configuration, the worker **still** writes SQL first, then tries to publish a message for downstream consumers. If Elasticsearch is configured and the indexer is running, audit documents can be searched from Kibana; the API’s `GET /api/auditlogs` tries Elasticsearch when possible and falls back to SQL if search is down or empty. None of that changes the core guarantee: the API response is not waiting on Elasticsearch.

---

## Steps to run the project locally

You will need the **.NET 9 SDK** and a running **PostgreSQL** instance (local install or Docker).

1. Clone the repository and open a terminal at the repo root.
2. Edit `src/DigitalHub.Api/appsettings.json` if needed so `ConnectionStrings:DefaultConnection` points at your Postgres host, port, database name, user, and password. The default assumes `localhost`, database `digitalhub`, user `postgres`, password `postgres`.
3. From the repo root, restore EF tools once if you have not: `dotnet tool restore`.
4. Apply migrations (creates schema):  
   `dotnet tool run dotnet-ef database update --project src/DigitalHub.Infrastructure --startup-project src/DigitalHub.Api`
5. Run the API:  
   `cd src/DigitalHub.Api` then `dotnet run`.
6. Open Swagger at `https://localhost:<port>/swagger` (or the URL shown in the console). Almost every endpoint expects a JWT — log in first (see **Extra** below), then use **Authorize** in Swagger and paste the `accessToken`.

If the app fails on startup with Postgres errors about tables **already existing**, you probably have an old volume or database from a previous schema. The fix is to drop that database or run `docker compose down -v` when using Docker, then migrate again on a clean database.

**A lighter option for dependencies only: from the repo root, `docker compose -f docker-compose.infra.yml up -d` starts Postgres, RabbitMQ, Elasticsearch, and Kibana while you run the API with `dotnet run` on the host.**

---

## Extra

Everything below goes **beyond** the original assignment PDF. The subsections here call out the pieces reviewers often ask about in depth: **authentication and authorization**, **FluentValidation**, the **generic response envelope**, and **Elasticsearch / Kibana**. Shorter notes at the end cover payments and Docker.

---

### Authentication and authorization

**What “authentication” means here.** The brief only required a `User` entity. In this solution, users are **ASP.NET Core Identity** accounts (`ApplicationUser`: email, password hash, `FullName`, plus standard Identity columns). You prove who you are once via **`POST /api/auth/login`** with email and password. The API validates credentials and issues a **JWT** (JSON Web Token) that includes your user id and **role** claims. You do not send the password on every request afterward — you send `Authorization: Bearer <accessToken>` instead.

**JWT configuration** lives under **`Jwt`** in `appsettings.json`: `Issuer`, `Audience`, **`SigningKey`** (use a long random secret — at least **32 characters**), and **`ExpiresMinutes`**. Optional **`Seed:AdminEmail`** / **`Seed:AdminPassword`** create a first **Admin** user on startup if that email does not exist; omit or clear them in production if you use another bootstrap process.

**What “authorization” means here.** After authentication, the API decides **whether this caller may perform this action**. Controllers use **`[Authorize]`** so unauthenticated callers are rejected (except login). Stricter rules use **`[Authorize(Roles = "Admin")]`** (and similar) so only certain roles can hit sensitive endpoints — for example **`GET /api/auditlogs`** is **Admin**-only; enrolling students is **Admin** or **StudentAffairs**; a normal **User** can browse courses, pay only for **their own** `userId`, and read **their own** user profile. Those rules are enforced with ASP.NET Core’s role checks on top of JWT role claims.

**Swagger and the green Authorize button.** In **`/swagger`**, call **login**, copy **`accessToken`** from the response, click **Authorize** (top right), pick the **bearer** security scheme, and paste **only the token** (do not type `Bearer ` yourself — Swagger adds it). Until you clear authorization, “Try it out” will attach the header for you, which is the easiest way to demo protected routes without Postman.

---

### FluentValidation

Input rules live next to the application layer as **FluentValidation** classes (`AbstractValidator<T>` per command or query). Examples: email format and length, required ids, non-empty titles, minimum password length when creating users, sensible bounds on query parameters (e.g. audit log `take`).

Those validators are not called manually from controllers. MediatR runs a **`ValidationBehavior`** **before** the corresponding handler: if any rule fails, the handler **never runs**, and the API returns **400 Bad Request** with a body that includes both a human-readable **`error`** and an **`errors`** map (property name → validation messages). That keeps handlers focused on business logic and gives API clients a consistent way to show field-level mistakes.

---

### Generic API responses (`ApiEnvelope`)

Instead of returning raw DTOs with inconsistent error shapes, the API wraps successful payloads in a small **generic envelope** type `ApiEnvelope<T>`: a boolean **`success`**, optional **`data`**, optional **`error`**, and for validation failures an **`errors`** dictionary. Helpers like **`Envelope.Ok(...)`** / **`Envelope.Fail(...)`** keep controllers uniform.

Business outcomes that are not validation errors (not found, conflict, forbidden, unauthorized) still map to the right **HTTP status** (**404**, **409**, **403**, **401**) via **`HttpResponses`** and **`FailureKind`** from the application layer, while the JSON body often still follows the same envelope pattern so clients can always check **`success`** first. The goal is one predictable contract for both happy paths and failures.

---

### Elasticsearch and Kibana

**Role in the architecture.** PostgreSQL is still the **system of record** for `AuditLog` rows. **Elasticsearch** is an optional **search and analytics** layer: once documents are indexed, you can query them from the API and explore them visually in **Kibana** without writing SQL.

**How audit rows reach Elasticsearch (conceptually).** The background worker writes each audit to Postgres **first**. If **RabbitMQ** is enabled (`RabbitMq:Enabled`), it also publishes a message. A separate **indexer** (`BackgroundService`) consumes those messages and upserts documents into Elasticsearch using **`Elasticsearch:IndexName`** (default **`audit-logs`**). If the broker or Elasticsearch is unavailable, audits still land in SQL; indexing is best-effort.

**Reading audits through the API.** **`GET /api/auditlogs`** uses **`IAuditLogSearchReader`**. When **`Elasticsearch:Uri`** is set and the cluster responds, the handler queries Elasticsearch with filters (`take`, `userId`, `action`, `entityName`, `entityId`, `fromUtc`, `toUtc`). If search fails, returns nothing useful, or returns zero hits (empty index or indexing lag), the same filters are applied against **PostgreSQL** so you still get a coherent response.

**Using Kibana.** With Docker, Kibana is usually at **http://localhost:5601**. In **Stack Management → Index patterns**, create a pattern that matches your index (e.g. **`audit-logs*`**). Then open **Discover** to filter and visualize audit fields — useful for demos and operations, alongside the REST API.

**Configuration keys.** **`Elasticsearch:Uri`**, **`Elasticsearch:IndexName`**; **`RabbitMq:*`** for the optional publish pipeline. You can leave Elasticsearch empty and RabbitMQ disabled to run **SQL-only** with no loss of core audit behavior.

---

### Other additions (brief)

**Payments** — `Payment` entity, pay command, **`PayCourse`** audit; the **User** role cannot submit payment for another user’s id.

**More HTTP surface** — unenroll, **`GET /api/me/enrollments`**, user/course CRUD under the role matrix above.

**Docker all-in-one** — **`docker compose up --build`**: API **http://localhost:5002**, Postgres **5432**, Elasticsearch **9200**, Kibana **5601**, RabbitMQ management **15672** (`guest` / `guest`). Use **`docker compose down -v`** if Postgres has leftover schema from an older migration.


---

## HTTP surface (quick reference)

| Method | Route | Notes |
|--------|-------|--------|
| POST | `/api/auth/login` | Anonymous — returns JWT |
| CRUD | `/api/users` | Admin / Student Affairs (create includes password + role) |
| GET | `/api/users/{id}` | Admin / SA, or User viewing self |
| CRUD | `/api/courses` | Read: authenticated; write: Admin / SA |
| POST | `/api/payments` | Pay for course; User role limited to own `userId` |
| POST | `/api/enrollments` | Admin / SA |
| DELETE | `/api/enrollments/{userId}/{courseId}` | Admin / SA |
| GET | `/api/me/enrollments` | Current user |
| GET | `/api/auditlogs` | Admin — filters: `take`, `userId`, `action`, `entityName`, `entityId`, `fromUtc`, `toUtc` |

---