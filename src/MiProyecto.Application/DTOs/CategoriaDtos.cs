// Espacio de nombres de los objetos de transferencia de datos
namespace MiProyecto.Application.DTOs;

// Datos que envía el cliente para crear una categoría; el icono es opcional
public record CrearCategoriaRequest(string Nombre, string? Icono);

// Datos de una categoría que se devuelven al cliente; no incluye el id del usuario
public record CategoriaResponse(Guid Id, string Nombre, string Icono, DateTime CreadoEn);
