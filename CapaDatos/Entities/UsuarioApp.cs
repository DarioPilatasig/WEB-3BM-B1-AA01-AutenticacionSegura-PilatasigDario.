using Microsoft.AspNetCore.Identity;

namespace CapaDatos.Entities;

public class UsuarioApp : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}