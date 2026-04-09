FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/DigitalHub.Api/DigitalHub.Api.csproj", "DigitalHub.Api/"]
COPY ["src/DigitalHub.Application/DigitalHub.Application.csproj", "DigitalHub.Application/"]
COPY ["src/DigitalHub.Infrastructure/DigitalHub.Infrastructure.csproj", "DigitalHub.Infrastructure/"]
COPY ["src/DigitalHub.Domain/DigitalHub.Domain.csproj", "DigitalHub.Domain/"]
RUN dotnet restore "DigitalHub.Api/DigitalHub.Api.csproj"

COPY src/ .
RUN dotnet publish "DigitalHub.Api/DigitalHub.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "DigitalHub.Api.dll"]
