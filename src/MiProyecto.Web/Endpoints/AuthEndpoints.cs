// Importa JwtRegisteredClaimNames para leer los claims "sub", "email" y "name" del token
using System.IdentityModel.Tokens.Jwt;
// Importa ClaimsPrincipal y FindFirstValue para leer los datos del usuario autenticado
using System.Security.Claims;
// Importa Resultado y TipoError, usados para elegir el código HTTP de cada respuesta
using MiProyecto.Application.Common;
// Importa los DTOs de entrada y salida (RegistroRequest, LoginRequest, CambiarPasswordRequest)
using MiProyecto.Application.DTOs;
// Importa el contrato del servicio de autenticación
using MiProyecto.Application.Interfaces;

// Espacio de nombres de los endpoints de la API
namespace MiProyecto.Web.Endpoints;

// Clase estática que define las rutas de autenticación
public static class AuthEndpoints
{
    // Método de extensión: permite escribir app.MapAuthEndpoints() en Program.cs
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // Agrupa todas las rutas bajo el prefijo /api/auth
        var grupo = app.MapGroup("/api/auth");

        // POST /api/auth/registro: crea una cuenta (pública), con el límite "registro"
        grupo.MapPost("/registro", async (RegistroRequest request, IAuthService auth, CancellationToken ct) =>
                // Devuelve 201 Created si todo va bien, o el error que corresponda
                Convertir(await auth.RegistrarAsync(request, ct), r => Results.Created("/api/auth/me", r)))
            // Aplica la política "registro" definida en Program.cs
            .RequireRateLimiting("registro");

        // POST /api/auth/login: inicia sesión (pública), con el límite "login"
        grupo.MapPost("/login", async (LoginRequest request, IAuthService auth, CancellationToken ct) =>
                // Devuelve 200 OK con el token si las credenciales son correctas
                Convertir(await auth.LoginAsync(request, ct), r => Results.Ok(r)))
            // Aplica la política "login" definida en Program.cs
            .RequireRateLimiting("login");

        // PUT /api/auth/password: cambia la contraseña (requiere token válido), con el límite "password"
        grupo.MapPut("/password", async (CambiarPasswordRequest request, ClaimsPrincipal usuario,
                IAuthService auth, CancellationToken ct) =>
        {
            // Lee el id del usuario desde el claim "sub" del token
            // Si no existe o no es un Guid válido, devuelve 401
            if (!Guid.TryParse(usuario.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
                return Results.Unauthorized();

            // Ejecuta el cambio y devuelve 204 No Content si funciona
            return Convertir(await auth.CambiarPasswordAsync(id, request, ct), _ => Results.NoContent());
        })
            // Exige el header Authorization: Bearer <token>
            .RequireAuthorization()
            // Aplica la política "password" definida en Program.cs
            .RequireRateLimiting("password");

        // GET /api/auth/me: devuelve los datos del usuario del token (requiere token válido)
        grupo.MapGet("/me", (ClaimsPrincipal usuario) => Results.Ok(new
        {
            // Id del usuario, leído del token
            Id = usuario.FindFirstValue(JwtRegisteredClaimNames.Sub),
            // Email, leído del token
            Email = usuario.FindFirstValue(JwtRegisteredClaimNames.Email),
            // Nombre, leído del token
            Nombre = usuario.FindFirstValue(JwtRegisteredClaimNames.Name)
        }))
            // Exige el header Authorization: Bearer <token>
            .RequireAuthorization();

        // Devuelve el builder para permitir encadenar llamadas
        return app;
    }

    // Traduce un Resultado a la respuesta HTTP correspondiente
    private static IResult Convertir<T>(Resultado<T> resultado, Func<T, IResult> exito) =>
        // Si hubo éxito, usa la función recibida para construir la respuesta
        resultado.Exito ? exito(resultado.Valor!) :
        // Si falló, elige el código HTTP según el tipo de error
        resultado.Tipo switch
        {
            // 409 Conflict: el recurso ya existe
            TipoError.Conflicto => Results.Conflict(new { error = resultado.Error }),
            // 401 Unauthorized con mensaje en el cuerpo
            TipoError.NoAutorizado => Results.Json(new { error = resultado.Error }, statusCode: 401),
            // 404 Not Found
            TipoError.NoEncontrado => Results.NotFound(new { error = resultado.Error }),
            // 400 Bad Request para validaciones y cualquier otro caso
            _ => Results.BadRequest(new { error = resultado.Error })
        };
}