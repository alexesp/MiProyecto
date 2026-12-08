// Importa JwtRegisteredClaimNames para leer el claim "sub" del token
using System.IdentityModel.Tokens.Jwt;
// Importa ClaimsPrincipal y FindFirstValue para leer los datos del usuario autenticado
using System.Security.Claims;
// Importa Resultado y TipoError, usados para elegir el código HTTP de cada respuesta
using MiProyecto.Application.Common;
// Importa los DTOs de entrada y salida
using MiProyecto.Application.DTOs;
// Importa el contrato del servicio de categorías
using MiProyecto.Application.Interfaces;

// Espacio de nombres de los endpoints de la API
namespace MiProyecto.Web.Endpoints;

// Clase estática que define las rutas de categorías
public static class CategoriaEndpoints
{
    // Método de extensión: permite escribir app.MapCategoriaEndpoints() en Program.cs
    public static IEndpointRouteBuilder MapCategoriaEndpoints(this IEndpointRouteBuilder app)
    {
        // Agrupa las rutas bajo /api/categorias y exige token válido en TODAS ellas
        // Sin el header "Authorization: Bearer <token>", cualquier ruta del grupo devuelve 401
        var grupo = app.MapGroup("/api/categorias").RequireAuthorization();

        // POST /api/categorias: crea una categoría para el usuario del token
        grupo.MapPost("", async (CrearCategoriaRequest request, ClaimsPrincipal usuario,
            ICategoriaService servicio, CancellationToken ct) =>
        {
            // Lee el id del usuario desde el token; si no es válido, devuelve 401
            if (!TryObtenerUsuarioId(usuario, out var usuarioId))
                return Results.Unauthorized();

            // Crea la categoría y devuelve 201 Created con sus datos
            return Convertir(await servicio.CrearAsync(usuarioId, request, ct),
                r => Results.Created("/api/categorias", r));
        });

        // GET /api/categorias: devuelve todas las categorías del usuario del token
        grupo.MapGet("", async (ClaimsPrincipal usuario, ICategoriaService servicio, CancellationToken ct) =>
        {
            // Lee el id del usuario desde el token; si no es válido, devuelve 401
            if (!TryObtenerUsuarioId(usuario, out var usuarioId))
                return Results.Unauthorized();

            // Devuelve 200 OK con la lista (vacía si todavía no tiene categorías)
            return Convertir(await servicio.ObtenerDelUsuarioAsync(usuarioId, ct), r => Results.Ok(r));
        });

        // DELETE /api/categorias/{id}: elimina una categoría del usuario del token
        // ":guid" hace que un id con formato inválido dé 404 antes de llegar al servicio
        grupo.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal usuario,
            ICategoriaService servicio, CancellationToken ct) =>
        {
            // Lee el id del usuario desde el token; si no es válido, devuelve 401
            if (!TryObtenerUsuarioId(usuario, out var usuarioId))
                return Results.Unauthorized();

            // Elimina la categoría y devuelve 204 No Content si funciona
            return Convertir(await servicio.EliminarAsync(usuarioId, id, ct), _ => Results.NoContent());
        });

        // Devuelve el builder para permitir encadenar llamadas
        return app;
    }

    // Lee el id del usuario desde el claim "sub" del token; devuelve false si falta o no es un Guid
    private static bool TryObtenerUsuarioId(ClaimsPrincipal usuario, out Guid usuarioId) =>
        Guid.TryParse(usuario.FindFirstValue(JwtRegisteredClaimNames.Sub), out usuarioId);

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
