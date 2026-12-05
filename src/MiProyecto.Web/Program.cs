using MiProyecto.Web.Components;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MiProyecto.Application;
using MiProyecto.Infrastructure;
using MiProyecto.Infrastructure.Security;
using MiProyecto.Web.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// --- Después de "var builder = WebApplication.CreateBuilder(args);" ---

// Registra los servicios de la capa Application (AuthService)
builder.Services.AddApplication();
// Registra los servicios de la capa Infrastructure (PostgreSQL, repositorio, JWT, BCrypt)
builder.Services.AddInfrastructure(builder.Configuration);

// Lee la sección "Jwt" para configurar la validación de tokens
// Si falta la configuración, la aplicación se detiene con un mensaje claro
var jwt = builder.Configuration.GetSection(JwtOptions.Seccion).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Falta la sección 'Jwt' en la configuración.");
// Exige una clave de al menos 32 caracteres (256 bits) para HMAC-SHA256
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("Jwt:Key debe tener al menos 32 caracteres. Configúrala con user-secrets.");

// Activa la autenticación y usa JWT Bearer como esquema por defecto
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        // Mantiene los nombres originales de los claims ("sub", "email") sin renombrarlos
        opciones.MapInboundClaims = false;
        // Reglas para aceptar un token
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,                 // Comprueba quién emitió el token
            ValidIssuer = jwt.Issuer,              // Emisor esperado
            ValidateAudience = true,               // Comprueba para quién es el token
            ValidAudience = jwt.Audience,          // Audiencia esperada
            ValidateLifetime = true,               // Rechaza tokens expirados
            ValidateIssuerSigningKey = true,       // Comprueba la firma
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), // Clave de firma
            ClockSkew = TimeSpan.FromMinutes(1)    // Tolerancia de 1 minuto por diferencias de reloj
        };
    });

// Activa el sistema de autorización (necesario para RequireAuthorization)
builder.Services.AddAuthorization();

// --- Después de "var app = builder.Build();", ANTES de app.UseAntiforgery() ---

// Identifica al usuario a partir del token
app.UseAuthentication();
// Decide si el usuario identificado puede acceder a cada ruta
app.UseAuthorization();

// --- Antes de app.Run(), junto a MapRazorComponents ---

// Registra las rutas /api/auth/...
app.MapAuthEndpoints();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
