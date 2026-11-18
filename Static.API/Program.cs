using Static.API.Configurations;
using Static.API.Middleware.ExceptionHandler;
using Static.API.Serializers;
using Static.Application;
using Static.Infrastructure.Common.LocalizationExtensions;
using Static.Infrastructure.Configurations;
using Static.Infrastructure.Persistence;
using Static.Infrastructure.Persistence.Configurations;
using Static.OpenTelemetry.Enums;
using Static.OpenTelemetry.Extensions;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text.Json.Serialization;
using RouteDataRequestCultureProvider =
    Static.Infrastructure.Common.LocalizationExtensions.RouteDataRequestCultureProvider;
using Static.API.Hubs;
using Static.API.Services;
using Static.Application.Common.Notifications.Delivery;

// Before anything else: child processes (the code playground) must not be able to read
// this process's settings out of /proc.
ProcessHardening.HideProcessState();

var builder = WebApplication.CreateBuilder(args);
var isProduction = builder.Environment.IsProduction();

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
AppContext.SetSwitch("Npgsql.DisableDateTimeInfinityConversions", true);

builder.WebHost.ConfigureEnvironmentVariablesFromDotEnvFile()
       .ConfigureAppConfiguration((_, configurationBuilder) =>
       {
           configurationBuilder.AddEnvironmentVariables();
       });


builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddHttpContextAccessor();

builder.Services.AddLocalization();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new List<CultureInfo> { new("en-US"), new("fr-FR"), new("id-ID") };

    options.DefaultRequestCulture = new(culture: "en-US", uiCulture: "en-US");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.RequestCultureProviders =
    [
        new RouteDataRequestCultureProvider { IndexOfCulture = 1, IndexofUiCulture = 1 }
    ];
});

builder.Services.Configure<RouteOptions>(options =>
{
    options.ConstraintMap.Add("culture", typeof(LanguageRouteConstraint));
});


builder.Services.AddControllers(opt =>
       {
           opt.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
           // opt.Conventions.Add(new KebabCaseRouteConvention());
       })
       .AddJsonOptions(options =>
       {
           // Serialize/Deserialize enum as string or integer (Backward compatibility)
           // TODO: Use the generic JsonStringEnumConverter<TEnum> for compile-time performance
           options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
           options.JsonSerializerOptions.Converters.Add(new ZuluDateTimeConverter());
           options.JsonSerializerOptions.Converters.Add(new ZuluDateTimeOffsetConverter());
       });

builder.Services.AddSwaggerService();

// The database is the one dependency the API cannot serve anything without. (This used
// to include a check on a gRPC service from the project template, which does not exist
// here, so /health always reported unhealthy.)
builder.Services.AddHealthChecks()
       .AddDbContextCheck<StaticDbContext>("database");

builder.Services.AddOrionRateLimiting();

builder.Services.AddApplicationServices();

builder.Services.AddInfrastructureServices(builder.Configuration, isProduction);

builder.Services.AddWebUiServices(builder.Configuration);

// Realtime notifications. SignalR's server side is part of the shared framework, so
// this adds no package. The hub itself is authenticated; see NotificationHub.
builder.Services.AddSignalR();
builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddCorsServices(builder.Configuration);


builder.Services.AddRouting(options =>
{
    options.LowercaseQueryStrings = true;
    options.LowercaseUrls = true;
    options.AppendTrailingSlash = false;
});

builder.Services.AddExceptionHandler<ValidationExceptionHandler>()
       .AddExceptionHandler<RpcExceptionHandler>()
       .AddExceptionHandler<ExceptionHandler>();

builder.Services.AddStaticOpenTelemetry(
    hostEnvironment: builder.Environment,
    configuration: builder.Configuration,
    instrumentations: InstrumentationType.AspNetCore
                      | InstrumentationType.HttpClient
                      | InstrumentationType.GrpcCore
                      | InstrumentationType.GrpcClient
                      | InstrumentationType.EntityFrameworkCore
                      | InstrumentationType.Redis
                      | InstrumentationType.Npgsql
                      | InstrumentationType.Hangfire
                      | InstrumentationType.Aws);

var app = builder.Build();
app.UseExceptionHandler(_ => { });

await app.UseInfrastructureServices();
app.UseStaticSerilogRequestLogging(builder.Configuration);

app.UseStaticFiles();

// Applies pending migrations on an unauthenticated POST. A development convenience only;
// deployments apply migrations at startup.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}

app.UseCorsService();

app.UseAuthService();

// After authentication, so the per-user limits can see who is asking.
app.UseRateLimiter();

// The API reference lists every endpoint and lets anyone try them. It is off in
// production unless Swagger:Enabled is set (as an environment variable: Swagger__Enabled=true).
if (!isProduction || builder.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwaggerService(builder.Configuration);
}

if (!isProduction)
{
    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = async (context, report) =>
        {
            var result = System.Text.Json.JsonSerializer.Serialize(
                new
                {
                    status = report.Status.ToString(),
                    checks = report.Entries.Select(e => new { name = e.Key, status = e.Value.Status.ToString() })
                });
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(result);
        }
    });
}
else
{
    app.MapHealthChecks("/health");
}


app.UseHttpsRedirection();

var localizeOptions = ((IApplicationBuilder)app).ApplicationServices.GetService<IOptions<RequestLocalizationOptions>>();
app.UseRequestLocalization(localizeOptions.Value);

app.MapControllers();

// Must sit behind the same authentication as the controllers — the hub carries a user's
// notifications and is addressed per user.
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();