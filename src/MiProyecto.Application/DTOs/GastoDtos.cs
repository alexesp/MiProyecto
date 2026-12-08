// Espacio de nombres de los objetos de transferencia de datos
namespace MiProyecto.Application.DTOs;

// Datos que envía el cliente para crear un gasto; descripción y categoría son opcionales
public record CrearGastoRequest(decimal Importe, DateOnly Fecha, string? Descripcion, Guid? CategoriaId);

// Datos de un gasto que se devuelven al cliente; no incluye el id del usuario
public record GastoResponse(Guid Id, decimal Importe, DateOnly Fecha, string Descripcion, Guid? CategoriaId, DateTime CreadoEn);

// Filtros opcionales del listado: rango de fechas (ambos incluidos) y categoría
public record FiltroGastos(DateOnly? Desde, DateOnly? Hasta, Guid? CategoriaId);

// Respuesta del listado: página actual, total de gastos que cumplen el filtro y su suma
public record ListaGastosResponse(int Pagina, int Tamano, int Total, decimal SumaImporte, IReadOnlyList<GastoResponse> Items);
