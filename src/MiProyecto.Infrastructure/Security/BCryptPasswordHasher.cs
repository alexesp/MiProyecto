// Importa el contrato
using MiProyecto.Application.Interfaces;

// Espacio de nombres de seguridad
namespace MiProyecto.Infrastructure.Security;

// Implementación del hasheo de contraseñas con BCrypt
public class BCryptPasswordHasher : IPasswordHasher
{
    // Genera el hash; workFactor 12 = 2^12 rondas (más alto = más seguro pero más lento)
    // BCrypt añade una sal aleatoria propia dentro del hash
    public string Hashear(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);

    // Compara la contraseña con el hash (extrae la sal del propio hash)
    public bool Verificar(string password, string hash) =>
        BCrypt.Net.BCrypt.Verify(password, hash);
}