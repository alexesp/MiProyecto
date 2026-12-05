// Espacio de nombres de los objetos de transferencia de datos
namespace MiProyecto.Application.DTOs;

// Datos que envía el cliente para registrarse
public record RegistroRequest(string Nombre, string Email, string Password);

// Datos que envía el cliente para iniciar sesión
public record LoginRequest(string Email, string Password);

// Datos para cambiar la contraseña estando autenticado
public record CambiarPasswordRequest(string PasswordActual, string PasswordNueva);

// Respuesta de registro y login; nunca incluye el hash de la contraseña
public record AuthResponse(Guid UsuarioId, string Nombre, string Email, string Token, DateTime ExpiraEn);