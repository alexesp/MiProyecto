// Importa los DTOs (TotalCategoria)
using MiProyecto.Application.DTOs;

// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato del repositorio de resúmenes: la capa Application lo usa sin saber que detrás hay PostgreSQL
public interface IResumenRepository
{
    // Devuelve el total gastado por categoría entre dos fechas (ambas incluidas), de mayor a menor
    Task<IReadOnlyList<TotalCategoria>> TotalesPorCategoriaAsync(
        Guid usuarioId, DateOnly desde, DateOnly hasta, CancellationToken ct = default);

    // Devuelve la suma de todos los gastos del usuario entre dos fechas (ambas incluidas)
    Task<decimal> SumaAsync(Guid usuarioId, DateOnly desde, DateOnly hasta, CancellationToken ct = default);
}
