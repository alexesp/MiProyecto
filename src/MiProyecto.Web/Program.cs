using Microsoft.AspNetCore.Components.Authorization;
using MiProyecto.Web.Auth;
// Importa CultureInfo para convertir números a texto sin depender del idioma del sistema (NUEVO)
using System.Globalization;
// Importa Encoding para convertir la clave secreta de texto a bytes
using System.Text;
// Importa los tipos base del limitador de peticiones: RateLimitPartition, MetadataName (NUEVO)
using System.Threading.RateLimiting;
// Importa el esquema de autenticación JWT Bearer
using Microsoft.AspNetCore.Authentication.JwtBearer;
// Importa AddRateLimiter y UseRateLimiter (NUEVO)
using Microsoft.AspNetCore.RateLimiting;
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

// Hace que el estado de autenticación llegue a todos los componentes (necesario para AuthorizeView)
builder.Services.AddCascadingAuthenticationState();
// Registra el proveedor de sesión: una instancia por circuito de Blazor (por usuario conectado)
builder.Services.AddScoped<SesionAuthStateProvider>();
// Cuando Blazor pida un AuthenticationStateProvider, entrega esa misma instancia
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<SesionAuthStateProvider>());

// ===== NUEVO: LÍMITE DE INTENTOS =====
builder.Services.AddRateLimiter(opciones =>
{
    // Código HTTP que se devuelve al superar el límite: 429 Too Many Requests
    opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Se ejecuta cada vez que una petición es rechazada por el límite
    opciones.OnRejected = async (contexto, ct) =>
    {
        // Si el limitador sabe cuánto falta para el próximo intento permitido...
        if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
        {
            // ...lo envía en la cabecera Retry-After, en segundos (InvariantCulture evita comas decimales)
            contexto.HttpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(espera.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }
        // Responde con 429 y un mensaje en JSON, con el mismo formato de error que el resto de la API
        contexto.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await contexto.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Demasiados intentos. Espera un momento antes de volver a intentarlo." }, ct);
    };

    // Política "login": máximo 5 peticiones por minuto, contadas por dirección IP
    opciones.AddPolicy("login", contexto => RateLimitPartition.GetFixedWindowLimiter(
        // Clave de partición: cada IP tiene su propio contador (si no se conoce la IP, comparten uno)
        partitionKey: contexto.Connection.RemoteIpAddress?.ToString() ?? "ip-desconocida",
        // Fábrica de opciones: se ejecuta una vez por cada IP nueva
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,                         // Peticiones permitidas por ventana
            Window = TimeSpan.FromMinutes(1),        // Duración de la ventana
            QueueLimit = 0,                          // Sin cola: lo que excede se rechaza al instante
            AutoReplenishment = true                 // El contador se reinicia solo al acabar la ventana
        }));

    // Política "registro": máximo 3 peticiones por hora por IP, contra la creación masiva de cuentas
    opciones.AddPolicy("registro", contexto => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: contexto.Connection.RemoteIpAddress?.ToString() ?? "ip-desconocida",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 3,
            Window = TimeSpan.FromHours(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    // Política "password": máximo 5 cambios por minuto por IP
    opciones.AddPolicy("password", contexto => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: contexto.Connection.RemoteIpAddress?.ToString() ?? "ip-desconocida",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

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

// NUEVO: aplica los límites; va ANTES de autenticar, para frenar los intentos antes de gastar CPU en BCrypt
app.UseRateLimiter();

// Identifica al usuario a partir del token
app.UseAuthentication();

// Decide si el usuario identificado puede acceder a cada ruta
app.UseAuthorization();

// Protección antifalsificación de Blazor (debe ir DESPUÉS de autenticación y autorización)
app.UseAntiforgery();

// Sirve los archivos estáticos (CSS, JS, imágenes de wwwroot)
app.MapStaticAssets();

// Registra las rutas de la API: /api/auth/registro, /login, /password, /me
app.MapAuthEndpoints();

// Registra las rutas de categorías: GET, POST y DELETE en /api/categorias
app.MapCategoriaEndpoints();

// Registra las rutas de gastos: GET, POST y DELETE en /api/gastos
app.MapGastoEndpoints();

// Registra los componentes de Blazor con renderizado interactivo en servidor
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

// Inicia el servidor web
app.Run();