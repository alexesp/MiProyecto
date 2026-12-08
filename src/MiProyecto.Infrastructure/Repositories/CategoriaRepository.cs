// Importa EF Core
using Microsoft.EntityFrameworkCore;
// Importa los contratos
using MiProyecto.Application.Interfaces;
// Importa la entidad Categoria
using MiProyecto.Domain.Entities;
// Importa el DbContext
using MiProyecto.Infrastructure.Persistence;

// Espacio de nombres de los repositorios
namespace MiProyecto.Infrastructure.Repositories;

// Implementación del repositorio con EF Core
// Usa una fábrica de DbContext: crea uno nuevo por operación, lo recomendado en Blazor Server
public class CategoriaRepository(IDbContextFactory<AppDbContext> fabrica) : ICategoriaRepository
{
    // Lista las categorías de un usuario, ordenadas por nombre
    public async Task<IReadOnlyList<Categoria>> ListarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
    {
        // Crea un DbContext y lo libera al terminar el método ("await using")
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // AsNoTracking: solo lectura, más rápido; filtra por usuario y ordena por nombre
        return await db.Categorias
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId)
            .OrderBy(c => c.Nombre)
            .ToListAsync(ct);
    }

    // Cuenta las categorías de un usuario
    public async Task<int> ContarPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Genera un SELECT COUNT(*) filtrado por usuario
        return await db.Categorias.CountAsync(c => c.UsuarioId == usuarioId, ct);
    }

    // Comprueba si el usuario ya tiene una categoría con ese nombre, sin distinguir mayúsculas
    public async Task<bool> ExisteNombreAsync(Guid usuarioId, string nombre, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Pasa el nombre a minúsculas una sola vez, fuera de la consulta
        var minuscula = nombre.ToLower();
        // Compara en minúsculas ambos lados; AnyAsync genera un SELECT EXISTS
        return await db.Categorias.AnyAsync(
            c => c.UsuarioId == usuarioId && c.Nombre.ToLower() == minuscula, ct);
    }

    // Inserta una categoría nueva
    public async Task AgregarAsync(Categoria categoria, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Marca la categoría para insertarla
        db.Categorias.Add(categoria);
        // Ejecuta el INSERT en PostgreSQL
        await db.SaveChangesAsync(ct);
    }

    // Elimina una categoría solo si es del usuario indicado
    public async Task<bool> EliminarAsync(Guid id, Guid usuarioId, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Un único DELETE con doble filtro (id y dueño); devuelve cuántas filas borró
        var filas = await db.Categorias
            .Where(c => c.Id == id && c.UsuarioId == usuarioId)
            .ExecuteDeleteAsync(ct);
        // Si borró alguna fila, la categoría existía y era del usuario
        return filas > 0;
    }
}
