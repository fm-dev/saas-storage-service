using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaasStorage.Domain.Entitty;
using SaasStorage.Application;
using SaasStorage.Infrastructure;
using SaasStorage.Infrastructure.Persistence.Context;
using SaasStorage.Application.Service.Query.Document.List;

await BaseHandlerChecks.RunAsync();
await GetDocumentsChecks.RunAsync();

var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
    ?? "Development";
var configuration = new ConfigurationBuilder()
    .SetBasePath(Path.GetFullPath("API"))
    .AddJsonFile("appsettings.json")
    .AddJsonFile($"appsettings.{environment}.json", optional: true)
    .AddEnvironmentVariables()
    .Build();
var services = new ServiceCollection();
services.AddLogging();
services.AddApplication();
services.AddInfrastructure(configuration);
await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateScopes = true,
    ValidateOnBuild = true
});
using var scope = provider.CreateScope();
var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
scope.ServiceProvider.GetRequiredService<IMediator>();
scope.ServiceProvider.GetRequiredService<ISender>();
scope.ServiceProvider.GetRequiredService<IPublisher>();
if (!ReferenceEquals(context, scope.ServiceProvider.GetRequiredService<AppDbContext>()))
    throw new Exception("AppDbContext must be reused within a scope.");
using (var otherScope = provider.CreateScope())
{
    if (ReferenceEquals(context, otherScope.ServiceProvider.GetRequiredService<AppDbContext>()))
        throw new Exception("AppDbContext must be different across scopes.");
}

var entity = context.Model.FindEntityType(typeof(Document))!;
var table = StoreObjectIdentifier.Table("documents", null);
var properties = entity.GetProperties().ToDictionary(property => property.GetColumnName(table)!);
await context.Database.OpenConnectionAsync();
await using (var command = context.Database.GetDbConnection().CreateCommand())
{
    command.CommandText = """
        SELECT COLUMN_NAME, COLUMN_TYPE, IS_NULLABLE, CHARACTER_MAXIMUM_LENGTH, EXTRA
        FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'documents'
        """;
    await using var reader = await command.ExecuteReaderAsync();
    var columnCount = 0;
    while (await reader.ReadAsync())
    {
        var name = reader.GetString(0);
        if (!properties.TryGetValue(name, out var property))
            throw new Exception($"Unmapped database column: {name}.");
        if (!string.Equals(property.GetColumnType(), reader.GetString(1), StringComparison.OrdinalIgnoreCase))
            throw new Exception($"Column type mismatch: {name}.");
        if (property.IsNullable != (reader.GetString(2) == "YES"))
            throw new Exception($"Nullability mismatch: {name}.");
        if (!reader.IsDBNull(3) && property.GetMaxLength() is int maxLength
            && maxLength != Convert.ToInt64(reader.GetValue(3)))
            throw new Exception($"Maximum length mismatch: {name}.");
        if (reader.GetString(4).Contains("on update", StringComparison.OrdinalIgnoreCase)
            && property.ValueGenerated != ValueGenerated.OnAddOrUpdate)
            throw new Exception($"Database-generated update is not mapped: {name}.");
        columnCount++;
    }
    if (columnCount == 0 || columnCount != properties.Count)
        throw new Exception("The entity and database column counts differ.");
}

await using (var command = context.Database.GetDbConnection().CreateCommand())
{
    command.CommandText = """
        SELECT INDEX_NAME, NON_UNIQUE, GROUP_CONCAT(COLUMN_NAME ORDER BY SEQ_IN_INDEX)
        FROM INFORMATION_SCHEMA.STATISTICS
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'documents' AND INDEX_NAME <> 'PRIMARY'
        GROUP BY INDEX_NAME, NON_UNIQUE
        """;
    await using var reader = await command.ExecuteReaderAsync();
    var indexes = entity.GetIndexes().ToDictionary(index => index.GetDatabaseName()!);
    var indexCount = 0;
    while (await reader.ReadAsync())
    {
        var name = reader.GetString(0);
        if (!indexes.TryGetValue(name, out var index)
            || index.IsUnique != (Convert.ToInt64(reader.GetValue(1)) == 0)
            || string.Join(",", index.Properties.Select(property => property.GetColumnName(table))) != reader.GetString(2))
            throw new Exception($"Index mapping mismatch: {name}.");
        indexCount++;
    }
    if (indexCount != indexes.Count) throw new Exception("Index counts differ.");
}

await context.Documents.AsNoTracking().Take(1).ToListAsync();
var ownerId = await context.Documents.AsNoTracking()
    .Where(document => document.DeletedAt == null && document.UserId != 0)
    .Select(document => document.UserId).FirstOrDefaultAsync();
if (ownerId == 0) ownerId = 1;
var sender = scope.ServiceProvider.GetRequiredService<ISender>();
var documentResponse = await sender.Send(new Query(ownerId, 1, 1));
if (!documentResponse.Status || documentResponse.ResponseMessage != "Success")
    throw new Exception("The live documents query did not return a successful base response.");
var documents = documentResponse.Data ?? throw new Exception("The live success response must contain data.");
if (documents.Count > 1 || documents.Any(document => document.UserId != ownerId))
    throw new Exception("The live MediatR documents query violated its owner or page limit.");
Console.WriteLine("Passed: MediatR registration, scoped DI, live column types, lengths, nullability, indexes, and documents materialization.");
Console.WriteLine("Passed: live Document.List.Handler through MediatR and the registered repository.");
Console.WriteLine("Checks are read-only; document values are not printed.");
