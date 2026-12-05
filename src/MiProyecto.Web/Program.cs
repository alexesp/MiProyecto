// Importa Encoding para convertir la clave secreta de texto a bytes
using System.Text;
// Importa el esquema de autenticación JWT Bearer
using Microsoft.AspNetCore.Authentication.JwtBearer;
// Importa las clases de validación de tokens
using Microsoft.IdentityModel.Tokens;
// Importa AddApplication (servicios de la capa Application)
using MiProyecto.Application;
// Importa AddInfrastructure (PostgreSQL, repositorio, JWT, BCrypt)
using MiProyecto.Infrastructure;
// Importa JwtOptions para leer la sección "Jwt" de la configuración
using MiProyecto.Infrastructure.Security;
// Importa los endpoints de autenticación (registro, login, password)
using MiProyecto.Web.Endpoints;
// Importa el componente raíz de Blazor (App.razor)
using MiProyecto.Web.Components;

// Crea el constructor de la aplicación web
var builder = WebApplication.CreateBuilder(args);

// ===== 1. REGISTRO DE SERVICIOS (todo esto va ANTES de builder.Build()) =====

// Registra Blazor con componentes interactivos en modo servidor
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// Registra los servicios de la capa Application (AuthService)
builder.Services.AddApplication();

// Registra los servicios de la capa Infrastructure (PostgreSQL, repositorio, JWT, BCrypt)
builder.Services.AddInfrastructure(builder.Configuration);

// Lee la sección "Jwt" de la configuración para configurar la validación de tokens
// Si falta la sección, la aplicación se detiene con un mensaje claro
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

// ===== 2. CONSTRUCCIÓN DE LA APP: a partir de aquí ya NO se pueden registrar servicios =====

// Construye la aplicación; la colección de servicios pasa a ser de solo lectura
var app = builder.Build();

// ===== 3. PIPELINE HTTP (el orden importa) =====

// En producción, usa una página de error y activa HSTS (obliga a usar HTTPS)
if (!app.Environment.IsDevelopment())
{
    // Muestra la página /Error cuando hay una excepción no controlada
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // Añade la cabecera HSTS para que el navegador use siempre HTTPS
    app.UseHsts();
}

// Redirige las peticiones HTTP a HTTPS
app.UseHttpsRedirection();

// Identifica al usuario a partir del token (debe ir antes de UseAuthorization)
app.UseAuthentication();

// Decide si el usuario identificado puede acceder a cada ruta
app.UseAuthorization();

// Protección antifalsificación de Blazor (debe ir DESPUÉS de autenticación y autorización)
app.UseAntiforgery();

// Sirve los archivos estáticos (CSS, JS, imágenes de wwwroot)
app.MapStaticAssets();

// Registra las rutas de la API: /api/auth/registro, /login, /password, /me
app.MapAuthEndpoints();

// Registra los componentes de Blazor con renderizado interactivo en servidor
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

// Inicia el servidor web
app.Run();