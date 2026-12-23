using SaasStorage.API.Graphql;
using SaasStorage.API.HealthChecks;
using SaasStorage.Application;
using SaasStorage.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
builder.AddGraphQL()
    .AddQueryType<graphql>()
    .AddMutationType<Mutation>()
    .DisableIntrospection(!builder.Environment.IsDevelopment());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapHealthChecks("/health/db");
}

app.UseHttpsRedirection();

app.MapControllers();
app.MapGraphQL();

app.Run();
