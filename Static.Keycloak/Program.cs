using Static.Keycloak.Options;
using Static.Keycloak.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Static.Keycloak — Identity Management", Version = "v1" });
});

// ── Keycloak options ──────────────────────────────────────────────────────
builder.Services.Configure<KeycloakOptions>(
    builder.Configuration.GetSection(KeycloakOptions.Section));

// ── Services ──────────────────────────────────────────────────────────────
// OIDC proxy (login / logout / refresh / userinfo)
builder.Services.AddHttpClient<IKeycloakService, KeycloakService>();

// Admin API (create users, assign roles)
builder.Services.AddHttpClient<IKeycloakAdminService, KeycloakAdminService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Static.Keycloak v1"));

app.UseHttpsRedirection();
app.MapControllers();
app.Run();
