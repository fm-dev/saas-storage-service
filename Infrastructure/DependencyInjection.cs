using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySql.Data.MySqlClient;
using SaasStorage.Application.Common.Erros;
using SaasStorage.Application.Interface;
using SaasStorage.Infrastructure.Persistence.Context;
using SaasStorage.Infrastructure.Persistence.Repository;

namespace SaasStorage.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TiDb")
            ?? throw new InvalidOperationException(Errors.Configuration.TiDbConnectionNotConfigured);

        var connection = new MySqlConnectionStringBuilder(connectionString)
        {
            SslMode = MySqlSslMode.VerifyFull,
            PersistSecurityInfo = false,
            ConnectionTimeout = 15,
            DefaultCommandTimeout = 15
        };

        if (string.IsNullOrWhiteSpace(connection.Server)
            || string.IsNullOrWhiteSpace(connection.Database)
            || string.IsNullOrWhiteSpace(connection.UserID)
            || string.IsNullOrWhiteSpace(connection.Password))
        {
            throw new InvalidOperationException(Errors.Configuration.TiDbConnectionIncomplete);
        }

        services.AddDbContext<AppDbContext>(options => options.UseMySQL(connection.ConnectionString));
        services.AddScoped<IDocumentRepository, DocumentRepository>();

        return services;
    }
}
