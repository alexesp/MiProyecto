// Importa Resultado
using MiProyecto.Application.Common;
// Importa los DTOs
using MiProyecto.Application.DTOs;

// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato del servicio de autenticación
public interface IAuthService
{
    // Crea una cuenta nueva y devuelve el token
    Task<Resultado<AuthResponse>> RegistrarAsync(RegistroRequest request, CancellationToken ct = default);

    // Valida credenciales y devuelve el token
    Task<Resultado<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);

    // Cambia la contraseña del usuario identificado por usuarioId
    Task<Resultado<bool>> CambiarPasswordAsync(Guid usuarioId, CambiarPasswordRequest request, CancellationToken ct = default);
}