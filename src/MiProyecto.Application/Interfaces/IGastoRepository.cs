// Importa los DTOs (FiltroGastos)
using MiProyecto.Application.DTOs;
// Importa la entidad Gasto
using MiProyecto.Domain.Entities;

// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato del repositorio: la capa Application lo usa sin saber que detrás hay PostgreSQL
public interface IGastoRepository
{
    // Indica si la categoría existe Y es de ese usuario
    Task<bool> ExisteCategoriaDelUsuarioAsync(Guid usuarioId, Guid categoriaId, CancellationToken ct = default);

    // Guarda un gasto nuevo
    Task AgregarAsync(Gasto gasto, CancellationToken ct = default);

    // Devuelve una página de gastos del usuario, el total y la suma de importes que cumplen el filtro
    Task<(IReadOnlyList<Gasto> Items, int Total, decimal Suma)> ListarAsync(
        Guid usuarioId, FiltroGastos filtro, int pagina, int tamano, CancellationToken ct = default);

    // Elimina el gasto solo si pertenece a ese usuario; devuelve true si se borró alguna fila
    Task<bool> EliminarAsync(Guid id, Guid usuarioId, CancellationToken ct = default);
}
