// Importa JwtRegisteredClaimNames para leer el claim "sub" del token
using System.IdentityModel.Tokens.Jwt;
// Importa ClaimsPrincipal y FindFirstValue para leer los datos del usuario autenticado
using System.Security.Claims;
// Importa Resultado y TipoError, usados para elegir el código HTTP de cada respuesta
using MiProyecto.Application.Common;
// Importa los DTOs de entrada y salida
using MiProyecto.Application.DTOs;
// Importa el contrato del servicio de gastos
using MiProyecto.Application.Interfaces;

// Espacio de nombres de los endpoints de la API
namespace MiProyecto.Web.Endpoints;

// Clase estática que define las rutas de gastos
public static class GastoEndpoints
{
    // Método de extensión: permite escribir app.MapGastoEndpoints() en Program.cs
    public static IEndpointRouteBuilder MapGastoEndpoints(this IEndpointRouteBuilder app)
    {
        // Agrupa las rutas bajo /api/gastos y exige token válido en TODAS ellas
        var grupo = app.MapGroup("/api/gastos").RequireAuthorization();

        // POST /api/gastos: crea un gasto para el usuario del token
        grupo.MapPost("", async (CrearGastoRequest request, ClaimsPrincipal usuario,
            IGastoService servicio, CancellationToken ct) =>
        {
            // Lee el id del usuario desde el token; si no es válido, devuelve 401
            if (!TryObtenerUsuarioId(usuario, out var usuarioId))
                return Results.Unauthorized();

            // Crea el gasto y devuelve 201 Created con sus datos
            return Convertir(await servicio.CrearAsync(usuarioId, request, ct),
                r => Results.Created($"/api/gastos/{r.Id}", r));
        });

        // GET /api/gastos?desde=2026-12-01&hasta=2026-12-31&categoriaId=...&pagina=1&tamano=20
        // Todos los parámetros de la URL son opcionales
        grupo.MapGet("", async (DateOnly? desde, DateOnly? hasta, Guid? categoriaId, int? pagina, int? tamano,
            ClaimsPrincipal usuario, IGastoService servicio, CancellationToken ct) =>
        {
            // Lee el id del usuario desde el token; si no es válido, devuelve 401
            if (!TryObtenerUsuarioId(usuario, out var usuarioId))
                return Results.Unauthorized();

            // Agrupa los filtros recibidos en un solo objeto
            var filtro = new FiltroGastos(desde, hasta, categoriaId);

            // Devuelve 200 OK con la página de gastos, el total y la suma
            return Convertir(await servicio.ObtenerDelUsuarioAsync(usuarioId, filtro, pagina, tamano, ct),
                r => Results.Ok(r));
        });

        // DELETE /api/gastos/{id}: elimina un gasto del usuario del token
        // ":guid" hace que un id con formato inválido dé 404 antes de llegar al servicio
        grupo.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal usuario,
            IGastoService servicio, CancellationToken ct) =>
        {
            // Lee el id del usuario desde el token; si no es válido, devuelve 401
            if (!TryObtenerUsuarioId(usuario, out var usuarioId))
                return Results.Unauthorized();

            // Elimina el gasto y devuelve 204 No Content si funciona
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
