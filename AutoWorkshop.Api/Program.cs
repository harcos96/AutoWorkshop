using System.Text.Json.Serialization;
using AutoWorkshop.Api.Data;
using AutoWorkshop.Api.Middleware;
using AutoWorkshop.Api.Repositories;
using AutoWorkshop.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

const string CorsPolicyName = "WorkshopWebClient";

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddControllers(options =>
        {
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        })
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                ValidationProblemDetails problemDetails = new(context.ModelState)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Érvénytelen adatok",
                    Detail = "A megadott adatok nem érvényesek.",
                    Instance = context.HttpContext.Request.Path
                };

                return new BadRequestObjectResult(problemDetails)
                {
                    ContentTypes = { "application/problem+json" }
                };
            };
        })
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
        if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync();
        }
    }

    app.UseSerilogRequestLogging();
    app.UseExceptionHandler();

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
    app.MapControllers();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "AutoWorkshop API terminated unexpectedly.");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
