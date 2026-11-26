using System.Text.Json.Serialization;
using AutoWorkshop.Api.Data;
using AutoWorkshop.Api.Middleware;
using AutoWorkshop.Api.Repositories;
using AutoWorkshop.Api.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

const string CorsPolicyName = "WorkshopWebClient";

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<WorkshopExceptionHandler>();
builder.Services.AddOpenApi();

string connectionString =
    builder.Configuration.GetConnectionString("WorkshopDb")
    ?? "Data Source=autoworkshop.db";

builder.Services.AddDbContext<WorkshopDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IRepairJobRepository, RepairJobRepository>();
builder.Services.AddScoped<IWorkHourEstimator, WorkHourEstimator>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IRepairJobService, RepairJobService>();

string[] allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:5250", "https://localhost:7250"];

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

WebApplication app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    WorkshopDbContext dbContext = scope.ServiceProvider.GetRequiredService<WorkshopDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "AutoWorkshop API v1");
    });
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors(CorsPolicyName);
app.UseAuthorization();
app.MapControllers();

app.Run();
