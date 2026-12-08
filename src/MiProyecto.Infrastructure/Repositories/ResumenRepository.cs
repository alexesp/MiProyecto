// Importa EF Core
using Microsoft.EntityFrameworkCore;
// Importa los DTOs (TotalCategoria)
using MiProyecto.Application.DTOs;
// Importa los contratos
using MiProyecto.Application.Interfaces;
// Importa el DbContext
using MiProyecto.Infrastructure.Persistence;

// Espacio de nombres de los repositorios
namespace MiProyecto.Infrastructure.Repositories;

// Implementación del repositorio de resúmenes con EF Core
// Usa una fábrica de DbContext: crea uno nuevo por operación, lo recomendado en Blazor Server
public class ResumenRepository(IDbContextFactory<AppDbContext> fabrica) : IResumenRepository
{
    // Total gastado por categoría entre dos fechas (ambas incluidas)
    public async Task<IReadOnlyList<TotalCategoria>> TotalesPorCategoriaAsync(
        Guid usuarioId, DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        // Crea un DbContext y lo libera al terminar el método ("await using")
        await using var db = await fabrica.CreateDbContextAsync(ct);

        // Una sola consulta con GROUP BY: PostgreSQL suma y cuenta, sin traer cada gasto
        var grupos = await db.Gastos
            // Solo lectura, más rápido
            .AsNoTracking()
            // Solo los gastos de este usuario dentro del rango de fechas
            .Where(g => g.UsuarioId == usuarioId && g.Fecha >= desde && g.Fecha <= hasta)
            // Agrupa por categoría; los gastos sin categoría forman el grupo con clave null
            .GroupBy(g => g.CategoriaId)
            // Por cada grupo calcula la clave, el total y la cantidad de gastos
            .Select(x => new { CategoriaId = x.Key, Total = x.Sum(g => g.Importe), Cantidad = x.Count() })
            // Ejecuta la consulta
            .ToListAsync(ct);

        // Reúne los ids de las categorías que aparecen (descarta el grupo sin categoría)
        var ids = grupos
            .Where(x => x.CategoriaId != null)
            .Select(x => x.CategoriaId!.Value)
            .ToList();

        // Trae solo los datos de esas categorías (y solo si son del usuario) en un diccionario por id
        var categorias = await db.Categorias
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, ct);

        // Convierte cada grupo en un TotalCategoria con el nombre y el icono de su categoría
        var lista = grupos
            .Select(x => x.CategoriaId is { } id && categorias.TryGetValue(id, out var categoria)
                // Grupo con categoría conocida: usa su nombre e icono
                ? new TotalCategoria(id, categoria.Nombre, categoria.Icono, x.Total, x.Cantidad)
                // Grupo sin categoría: etiqueta fija y sin icono
                : new TotalCategoria(null, "Sin categoría", string.Empty, x.Total, x.Cantidad))
            // Mayor gasto primero; el nombre desempata para que el orden sea estable
            .OrderByDescending(t => t.Total)
            .ThenBy(t => t.Nombre)
            .ToList();

        // Devuelve la lista final
        return lista;
    }

    // Suma de todos los gastos del usuario entre dos fechas (ambas incluidas)
    public async Task<decimal> SumaAsync(Guid usuarioId, DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Suma los importes del rango; si no hay filas la suma es nula y se usa 0
        return await db.Gastos
            .AsNoTracking()
            .Where(g => g.UsuarioId == usuarioId && g.Fecha >= desde && g.Fecha <= hasta)
            .SumAsync(g => (decimal?)g.Importe, ct) ?? 0m;
    }
}
