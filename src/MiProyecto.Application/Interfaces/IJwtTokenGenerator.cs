// Importa la entidad Usuario
using MiProyecto.Domain.Entities;

// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato para generar tokens JWT
public interface IJwtTokenGenerator
{
    // Genera un token para el usuario y devuelve también su fecha de expiración
    (string Token, DateTime ExpiraEn) Generar(Usuario usuario);
}