// Espacio de nombres de los objetos de transferencia de datos
namespace MiProyecto.Application.DTOs;

// Total gastado en una categoría durante el periodo consultado
// CategoriaId es null para el grupo "Sin categoría"
public record TotalCategoria(Guid? CategoriaId, string Nombre, string Icono, decimal Total, int Cantidad);

// Resumen de un mes: total, cantidad de gastos, total del mes anterior y reparto por categoría
public record ResumenMesResponse(
    int Anio,
    int Mes,
    decimal Total,
    int Cantidad,
    decimal TotalMesAnterior,
    IReadOnlyList<TotalCategoria> PorCategoria);
