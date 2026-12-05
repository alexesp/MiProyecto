// Espacio de nombres para clases compartidas de la capa Application
namespace MiProyecto.Application.Common;

// Tipos de error, para que la API sepa qué código HTTP devolver
public enum TipoError
{
    Ninguno,       // No hubo error
    Validacion,    // Datos inválidos (HTTP 400)
    Conflicto,     // Ya existe, por ejemplo el email (HTTP 409)
    NoAutorizado,  // Credenciales incorrectas (HTTP 401)
    NoEncontrado   // El recurso no existe (HTTP 404)
}

// Resultado de una operación: éxito con un valor, o fallo con un mensaje
// "record" genera automáticamente constructor, propiedades e igualdad
public record Resultado<T>(bool Exito, T? Valor, string? Error, TipoError Tipo)
{
    // Crea un resultado exitoso con su valor
    public static Resultado<T> Ok(T valor) => new(true, valor, null, TipoError.Ninguno);

    // Crea un resultado fallido con su tipo y mensaje
    public static Resultado<T> Falla(TipoError tipo, string error) => new(false, default, error, tipo);
}