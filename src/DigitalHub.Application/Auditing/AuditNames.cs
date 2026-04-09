namespace DigitalHub.Application.Auditing;

public static class AuditActions
{
    public const string EnrollCourse = "EnrollCourse";
    public const string UnenrollCourse = "UnenrollCourse";
    public const string PayCourse = "PayCourse";
    public const string CreateUser = "CreateUser";
    public const string UpdateUser = "UpdateUser";
    public const string DeleteUser = "DeleteUser";
    public const string CreateCourse = "CreateCourse";
    public const string UpdateCourse = "UpdateCourse";
    public const string DeleteCourse = "DeleteCourse";
}

// Catalog mutations: audit UserId stays empty — interpret via Metadata / EntityName.
public static class AuditActor
{
    public static readonly Guid Catalog = Guid.Empty;
}
