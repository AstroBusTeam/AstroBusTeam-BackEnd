using AstroBusTeamBackEnd.Alerts.Application.Internal.CommandServices;
using AstroBusTeamBackEnd.Alerts.Application.Internal.QueryServices;
using AstroBusTeamBackEnd.Alerts.Application.Services;
using AstroBusTeamBackEnd.Alerts.Domain.Repositories;
using AstroBusTeamBackEnd.Alerts.Infrastructure.Persistence.EFC.Repositories;
using AstroBusTeamBackEnd.Fleet.Application.Internal.CommandServices;
using AstroBusTeamBackEnd.Fleet.Application.Internal.QueryServices;
using AstroBusTeamBackEnd.Fleet.Application.Services;
using AstroBusTeamBackEnd.Fleet.Domain.Repositories;
using AstroBusTeamBackEnd.Fleet.Infrastructure.Persistence.EFC.Repositories;
using AstroBusTeamBackEnd.Fleet.Interfaces.ACL.Services;
using AstroBusTeamBackEnd.Fleet.Interfaces.ACL;
using AstroBusTeamBackEnd.Iam.Application.Internal.CommandServices;
using AstroBusTeamBackEnd.Iam.Application.Internal.OutboundServices;
using AstroBusTeamBackEnd.Iam.Application.Internal.QueryServices;
using AstroBusTeamBackEnd.Iam.Application.Services;
using AstroBusTeamBackEnd.Iam.Domain.Model.Aggregates;
using AstroBusTeamBackEnd.Iam.Domain.Model.Commands;
using AstroBusTeamBackEnd.Iam.Domain.Repositories;
using AstroBusTeamBackEnd.Iam.Infrastructure.Hashing.BCrypt.Services;
using AstroBusTeamBackEnd.Iam.Infrastructure.Persistence.EFC.Repositories;
using AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Attributes;
using AstroBusTeamBackEnd.Iam.Infrastructure.Pipeline.Middleware.Extensions;
using AstroBusTeamBackEnd.Iam.Infrastructure.Tokens.Jwt.Configuration;
using AstroBusTeamBackEnd.Iam.Infrastructure.Tokens.Jwt.Services;
using AstroBusTeamBackEnd.Operations.Application.Internal.CommandServices;
using AstroBusTeamBackEnd.Operations.Application.Internal.QueryServices;
using AstroBusTeamBackEnd.Operations.Application.Services;
using AstroBusTeamBackEnd.Operations.Domain.Repositories;
using AstroBusTeamBackEnd.Operations.Infrastructure.Persistence.EFC.Repositories;
using AstroBusTeamBackEnd.Resources;
using AstroBusTeamBackEnd.Shared.Domain.Repositories;
using AstroBusTeamBackEnd.Shared.Infrastructure.Interfaces.ASP.Configuration;
using AstroBusTeamBackEnd.Shared.Infrastructure.Interfaces.ASP.OpenApi;
using AstroBusTeamBackEnd.Shared.Infrastructure.Persistence.EFC.Configuration;
using AstroBusTeamBackEnd.Shared.Infrastructure.Persistence.EFC.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Configure Lower Case URLs
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// Localization Configuration
builder.Services.AddLocalization();

// JWT settings. The secret comes from the environment (TokenSettings__Secret) in production.
builder.Services.Configure<TokenSettings>(builder.Configuration.GetSection(TokenSettings.SectionName));
var tokenSecret = builder.Configuration[$"{TokenSettings.SectionName}:Secret"];
// Prevents application startup when the JWT signing secret is missing or does not meet the minimum length requirement.
if (string.IsNullOrWhiteSpace(tokenSecret) || tokenSecret.Length < TokenSettings.MinimumSecretLength)
    throw new InvalidOperationException(
        $"{TokenSettings.SectionName}:Secret is not configured or is shorter than {TokenSettings.MinimumSecretLength} characters. " +
        "Set the environment variable TokenSettings__Secret.");

// Configure Kebab Case Route Naming Convention
// Every endpoint requires a bearer token unless it is marked with [AllowAnonymous].
builder.Services.AddControllers(options =>
    {
        options.Conventions.Add(new KebabCaseRouteNamingConvention());
        options.Filters.Add(new AuthorizeAttribute());
    })
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)))
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var localizer = context.HttpContext.RequestServices
                .GetRequiredService<IStringLocalizer<SharedResource>>();
            var problemDetailsFactory = context.HttpContext.RequestServices
                .GetRequiredService<ProblemDetailsFactory>();
            var problemDetails = problemDetailsFactory.CreateValidationProblemDetails(
                context.HttpContext,
                context.ModelState,
                statusCode: StatusCodes.Status400BadRequest,
                title: localizer["InvalidModelStateTitle"].Value);
            // Returns validation failures using the standardized Problem Details response format.
            var result = new BadRequestObjectResult(problemDetails);
            result.ContentTypes.Add("application/problem+json");
            return result;
        };
    });

// Register RFC 7807 ProblemDetails payloads for centralized exception handling.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        if (context.ProblemDetails.Status is null or >= 500)
        {
            var localizer = context.HttpContext.RequestServices.GetRequiredService<IStringLocalizer<SharedResource>>();
            context.ProblemDetails.Title ??= localizer["UnexpectedServerError"].Value;
            context.ProblemDetails.Detail ??= localizer["UnexpectedErrorProcessingRequest"].Value;
        }
    };
});

// CORS: the web application (Vue) is served from a different origin than this API.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
{
    // In Development any origin is allowed, so the frontend works whatever port Vite picks.
    if (builder.Environment.IsDevelopment() || allowedOrigins.Length == 0)
        policy.AllowAnyOrigin();
    else
        policy.WithOrigins(allowedOrigins);

    policy.AllowAnyHeader().AllowAnyMethod();
}));

// Generate the OpenAPI document with ASP.NET Core's built-in support.
builder.Services.AddOpenApi(options =>
{
    options.AddOperationTransformer(LocalizedOpenApiAssembler.TransformOperationAsync);
    options.AddSchemaTransformer(LocalizedOpenApiAssembler.TransformSchemaAsync);
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

// Add Database Connection

// Configure Database Context and route EF logs through the app logger pipeline.
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    var connectionStringTemplate = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionStringTemplate))
        throw new InvalidOperationException("Database connection string is not set in the configuration.");
    // Resolves environment variable placeholders in the database connection string at runtime.
    var connectionString = Environment.ExpandEnvironmentVariables(connectionStringTemplate);
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("Database connection string is not set in the configuration.");

    options.UseMySQL(connectionString)
        .UseLoggerFactory(serviceProvider.GetRequiredService<ILoggerFactory>())
        .EnableDetailedErrors();
    // Restricts sensitive database logging to development environments to avoid exposing data in production logs.
    if (builder.Environment.IsDevelopment())
        options.EnableSensitiveDataLogging();
});

// Configure Dependency Injection

// Shared Bounded Context Injection Configuration
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Fleet Bounded Context Injection Configuration
builder.Services.AddScoped<IDriverRepository, DriverRepository>();
builder.Services.AddScoped<IDriverCommandService, DriverCommandService>();
builder.Services.AddScoped<IDriverQueryService, DriverQueryService>();
builder.Services.AddScoped<IVehicleRepository, VehicleRepository>();
builder.Services.AddScoped<IVehicleCommandService, VehicleCommandService>();
builder.Services.AddScoped<IVehicleQueryService, VehicleQueryService>();
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();
builder.Services.AddScoped<IAssignmentCommandService, AssignmentCommandService>();
builder.Services.AddScoped<IAssignmentQueryService, AssignmentQueryService>();
builder.Services.AddScoped<IBusRouteRepository, BusRouteRepository>();
builder.Services.AddScoped<IBusRouteCommandService, BusRouteCommandService>();
builder.Services.AddScoped<IBusRouteQueryService, BusRouteQueryService>();
builder.Services.AddScoped<IFleetContextFacade, FleetContextFacade>();

// Operations Bounded Context Injection Configuration
builder.Services.AddScoped<IShiftRepository, ShiftRepository>();
builder.Services.AddScoped<IShiftCommandService, ShiftCommandService>();
builder.Services.AddScoped<IShiftQueryService, ShiftQueryService>();

builder.Services.AddScoped<IVehiclePositionRepository, VehiclePositionRepository>();
builder.Services.AddScoped<IVehiclePositionCommandService, VehiclePositionCommandService>();
builder.Services.AddScoped<IVehiclePositionQueryService, VehiclePositionQueryService>();

// Alerts Bounded Context Injection Configuration
builder.Services.AddScoped<IAlertRepository, AlertRepository>();
builder.Services.AddScoped<IAlertCommandService, AlertCommandService>();
builder.Services.AddScoped<IAlertQueryService, AlertQueryService>();
builder.Services.AddScoped<IRecipientRepository, RecipientRepository>();
builder.Services.AddScoped<IRecipientCommandService, RecipientCommandService>();
builder.Services.AddScoped<IRecipientQueryService, RecipientQueryService>();
builder.Services.AddScoped<IDeliveryRepository, DeliveryRepository>();
builder.Services.AddScoped<IDeliveryCommandService, DeliveryCommandService>();
builder.Services.AddScoped<IDeliveryQueryService, DeliveryQueryService>();

builder.Services.AddScoped<IAlertTypeRepository, AlertTypeRepository>();
builder.Services.AddScoped<IAlertTypeCommandService, AlertTypeCommandService>();
builder.Services.AddScoped<IAlertTypeQueryService, AlertTypeQueryService>();
builder.Services.AddScoped<IAlertAttemptRepository, AlertAttemptRepository>();
builder.Services.AddScoped<IAlertAttemptCommandService, AlertAttemptCommandService>();
builder.Services.AddScoped<IAlertAttemptQueryService, AlertAttemptQueryService>();
builder.Services.AddScoped<INotificationChannelRepository, NotificationChannelRepository>();
builder.Services.AddScoped<INotificationChannelCommandService, NotificationChannelCommandService>();
builder.Services.AddScoped<INotificationChannelQueryService, NotificationChannelQueryService>();
builder.Services.AddScoped<IControlCenterRepository, ControlCenterRepository>();
builder.Services.AddScoped<IControlCenterCommandService, ControlCenterCommandService>();
builder.Services.AddScoped<IControlCenterQueryService, ControlCenterQueryService>();

// IAM Bounded Context Injection Configuration
builder.Services.AddScoped<IHashingService, HashingService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<ISignInCommandService, SignInCommandService>();
builder.Services.AddScoped<IDriverVerificationCommandService, DriverVerificationCommandService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserCommandService, UserCommandService>();
builder.Services.AddScoped<IUserQueryService, UserQueryService>();
var app = builder.Build();

// Create the schema when it does not exist yet and, optionally, load the sample data of the Fake API.
// To work with EF Core migrations instead, run `dotnet ef migrations add InitialCreate` and replace
// EnsureCreated() with Migrate().
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();
    await DatabaseViews.CreateAsync(context, app.Logger);
    // Seeds sample data only when explicitly enabled in the application configuration.
    if (builder.Configuration.GetValue<bool>("Database:SeedSampleData"))
        await DatabaseSeeder.SeedAsync(context, services.GetRequiredService<IHashingService>());

    // First start of an empty database: create the initial administrator from the environment so someone can sign in.
    // Set Bootstrap__AdminUsername and Bootstrap__AdminPassword (minimum 8 characters) and remove them afterwards.
    var bootstrapUsername = builder.Configuration["Bootstrap:AdminUsername"];
    var bootstrapPassword = builder.Configuration["Bootstrap:AdminPassword"];
    if (!string.IsNullOrWhiteSpace(bootstrapUsername) && !string.IsNullOrWhiteSpace(bootstrapPassword) &&
        !await context.Set<User>().AnyAsync())
    {
        context.Set<User>().Add(new User(new CreateUserCommand(bootstrapUsername,
            services.GetRequiredService<IHashingService>().HashPassword(bootstrapPassword), "admin", null, true)));
        await context.SaveChangesAsync();
        app.Logger.LogInformation("Initial administrator {Username} created", bootstrapUsername);
    }
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

// Localization must run before Swagger so generated documentation follows the request culture.
string[] supportedCultures = ["en", "en-US", "es", "es-PE"];
var localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture(supportedCultures[0])
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures);
localizationOptions.ApplyCurrentCultureToResponseHeaders = true;
app.UseRequestLocalization(localizationOptions);

// In Development the frontend calls the API over plain http; redirecting to https would break CORS preflight requests.
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();

app.UseCors("Frontend");

// Reads the bearer token and stores the caller identity; the [Authorize] filter enforces it.
app.UseRequestAuthorization();

app.UseAuthorization();

// OpenAPI and Scalar are kept available in all environments to preserve the existing API explorer behavior.
app.MapOpenApi();
app.MapScalarApiReference();
app.MapControllers();

app.Run();
