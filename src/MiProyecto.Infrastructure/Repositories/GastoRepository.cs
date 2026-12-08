// Importa EF Core
using Microsoft.EntityFrameworkCore;
// Importa los DTOs (FiltroGastos)
using MiProyecto.Application.DTOs;
// Importa los contratos
using MiProyecto.Application.Interfaces;
// Importa la entidad Gasto
using MiProyecto.Domain.Entities;
// Importa el DbContext
using MiProyecto.Infrastructure.Persistence;

// Espacio de nombres de los repositorios
namespace MiProyecto.Infrastructure.Repositories;

// Implementación del repositorio con EF Core
// Usa una fábrica de DbContext: crea uno nuevo por operación, lo recomendado en Blazor Server
public class GastoRepository(IDbContextFactory<AppDbContext> fabrica) : IGastoRepository
{
    // Comprueba que la categoría exista y pertenezca al usuario
    public async Task<bool> ExisteCategoriaDelUsuarioAsync(Guid usuarioId, Guid categoriaId, CancellationToken ct = default)
    {
        // Crea un DbContext y lo libera al terminar el método ("await using")
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // AnyAsync genera un SELECT EXISTS, sin traer datos
        return await db.Categorias.AnyAsync(c => c.Id == categoriaId && c.UsuarioId == usuarioId, ct);
    }

    // Inserta un gasto nuevo
    public async Task AgregarAsync(Gasto gasto, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Marca el gasto para insertarlo
        db.Gastos.Add(gasto);
        // Ejecuta el INSERT en PostgreSQL
        await db.SaveChangesAsync(ct);
    }

    // Lista una página de gastos del usuario, con el total y la suma del filtro
    public async Task<(IReadOnlyList<Gasto> Items, int Total, decimal Suma)> ListarAsync(
        Guid usuarioId, FiltroGastos filtro, int pagina, int tamano, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);

        // Consulta base: solo lectura y solo los gastos de este usuario
        var consulta = db.Gastos.AsNoTracking().Where(g => g.UsuarioId == usuarioId);

        // Aplica cada filtro solo si el cliente lo envió
        if (filtro.Desde is { } desde) consulta = consulta.Where(g => g.Fecha >= desde);
        if (filtro.Hasta is { } hasta) consulta = consulta.Where(g => g.Fecha <= hasta);
        if (filtro.CategoriaId is { } categoriaId) consulta = consulta.Where(g => g.CategoriaId == categoriaId);

        // Cuenta cuántos gastos cumplen el filtro (sin paginar)
        var total = await consulta.CountAsync(ct);
        // Suma los importes del filtro; si no hay filas, la suma es nula y se usa 0
        var suma = await consulta.SumAsync(g => (decimal?)g.Importe, ct) ?? 0m;

        // Trae solo la página pedida: más recientes primero, y por fecha de creación como desempate
        var items = await consulta
            .OrderByDescending(g => g.Fecha)
            .ThenByDescending(g => g.CreadoEn)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync(ct);

        // Devuelve la página, el total y la suma
        return (items, total, suma);
    }

    // Elimina un gasto solo si es del usuario indicado
    public async Task<bool> EliminarAsync(Guid id, Guid usuarioId, CancellationToken ct = default)
    {
        // Crea un DbContext para esta operación
        await using var db = await fabrica.CreateDbContextAsync(ct);
        // Un único DELETE con doble filtro (id y dueño); devuelve cuántas filas borró
        var filas = await db.Gastos
            .Where(g => g.Id == id && g.UsuarioId == usuarioId)
            .ExecuteDeleteAsync(ct);
        // Si borró alguna fila, el gasto existía y era del usuario
        return filas > 0;
    }
}
