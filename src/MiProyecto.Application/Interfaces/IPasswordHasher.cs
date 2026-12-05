// Espacio de nombres de los contratos de la capa Application
namespace MiProyecto.Application.Interfaces;

// Contrato para hashear y verificar contraseñas
public interface IPasswordHasher
{
    // Convierte una contraseña en un hash seguro
    string Hashear(string password);

    // Comprueba si una contraseña coincide con un hash guardado
    bool Verificar(string password, string hash);
}