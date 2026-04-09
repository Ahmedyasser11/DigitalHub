using DigitalHub.Application.Abstractions;
using DigitalHub.Application.Auditing;
using DigitalHub.Application.Audits;
using DigitalHub.Domain.Entities;
using DigitalHub.Infrastructure.Authentication;
using DigitalHub.Infrastructure.Auditing;
using DigitalHub.Infrastructure.Persistence;
using Elastic.Clients.Elasticsearch;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace DigitalHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IIdentityAuthenticationService, IdentityAuthenticationService>();
        services.AddSingleton<IJwtTokenIssuer, JwtTokenIssuer>();

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.Configure<ElasticsearchOptions>(configuration.GetSection(ElasticsearchOptions.SectionName));
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));

        var elasticsearchUri = configuration.GetSection(ElasticsearchOptions.SectionName).Get<ElasticsearchOptions>()?.Uri;
        if (!string.IsNullOrWhiteSpace(elasticsearchUri))
        {
            services.AddSingleton(new ElasticsearchClient(new Uri(elasticsearchUri)));
            services.AddSingleton<IAuditLogSearchReader, ElasticsearchAuditLogSearchReader>();
        }
        else
        {
            services.AddSingleton<IAuditLogSearchReader, NullAuditLogSearchReader>();
        }

        var rabbitMq = configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>() ?? new RabbitMqOptions();
        if (rabbitMq.Enabled)
        {
            services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();
            services.AddSingleton<IRabbitMqAuditPublisher, RabbitMqAuditLogPublisher>();

            if (!string.IsNullOrWhiteSpace(elasticsearchUri))
                services.AddHostedService<ElasticsearchAuditIndexerConsumer>();
        }
        else
        {
            services.AddSingleton<IRabbitMqAuditPublisher, NoOpRabbitMqAuditPublisher>();
        }

        services.AddSingleton<AuditEventChannel>();
        services.AddSingleton<IAuditEventPublisher>(sp => sp.GetRequiredService<AuditEventChannel>());
        services.AddHostedService<AuditPersistenceWorker>();

        return services;
    }
}
