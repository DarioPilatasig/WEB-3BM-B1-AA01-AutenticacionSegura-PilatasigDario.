using CapaDatos.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CapaNegocio.Services;

public record UsuarioResumenDto(
    string Id,
    string NombreCompleto,
    string Email,
    string RolActual,
    bool Activo
);

public record ResultadoOperacion(bool Exito, string Mensaje);

public class UsuarioAdminService
{
    private readonly UserManager<UsuarioApp> _userManager;

    public UsuarioAdminService(UserManager<UsuarioApp> userManager)
    {
        _userManager = userManager;
    }

    public async Task<List<UsuarioResumenDto>> ListarUsuariosAsync()
    {
        var usuarios = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var lista = new List<UsuarioResumenDto>();
        foreach (var u in usuarios)
        {
            var roles = await _userManager.GetRolesAsync(u);
            var rolPrincipal = roles.FirstOrDefault() ?? "Cliente";
            lista.Add(new UsuarioResumenDto(
                u.Id,
                u.NombreCompleto,
                u.Email ?? string.Empty,
                rolPrincipal,
                u.Activo
            ));
        }

        return lista;
    }

    public async Task<ResultadoOperacion> CambiarRolAsync(string usuarioId, string nuevoRol)
    {
        if (nuevoRol is not ("Cliente" or "Administrador"))
        {
            return new ResultadoOperacion(false, "Rol no válido.");
        }

        var usuario = await _userManager.FindByIdAsync(usuarioId);
        if (usuario is null)
        {
            return new ResultadoOperacion(false, "Usuario no encontrado.");
        }

        var rolesActuales = await _userManager.GetRolesAsync(usuario);
        if (rolesActuales.Contains("Administrador") && nuevoRol != "Administrador" && usuario.Activo)
        {
            var adminsActivos = await ContarAdministradoresActivosAsync();
            if (adminsActivos <= 1)
            {
                return new ResultadoOperacion(false, "No se puede quitar el rol Administrador al último administrador activo.");
            }
        }

        if (rolesActuales.Count > 0)
        {
            var rem = await _userManager.RemoveFromRolesAsync(usuario, rolesActuales);
            if (!rem.Succeeded)
            {
                return new ResultadoOperacion(false, "No se pudieron actualizar los roles anteriores.");
            }
        }

        var add = await _userManager.AddToRoleAsync(usuario, nuevoRol);
        if (!add.Succeeded)
        {
            return new ResultadoOperacion(false, "No se pudo asignar el nuevo rol.");
        }

        return new ResultadoOperacion(true, "Rol actualizado correctamente.");
    }

    public async Task<ResultadoOperacion> CambiarEstadoAsync(string usuarioId, bool activo)
    {
        var usuario = await _userManager.FindByIdAsync(usuarioId);
        if (usuario is null)
        {
            return new ResultadoOperacion(false, "Usuario no encontrado.");
        }

        if (!activo && usuario.Activo)
        {
            var esAdmin = await _userManager.IsInRoleAsync(usuario, "Administrador");
            if (esAdmin)
            {
                var adminsActivos = await ContarAdministradoresActivosAsync();
                if (adminsActivos <= 1)
                {
                    return new ResultadoOperacion(false, "No se puede deshabilitar al último administrador activo.");
                }
            }
        }

        usuario.Activo = activo;
        var res = await _userManager.UpdateAsync(usuario);
        if (!res.Succeeded)
        {
            return new ResultadoOperacion(false, "No se pudo actualizar el estado de la cuenta.");
        }

        return new ResultadoOperacion(true, activo ? "Cuenta habilitada." : "Cuenta deshabilitada.");
    }

    private async Task<int> ContarAdministradoresActivosAsync()
    {
        var admins = await _userManager.GetUsersInRoleAsync("Administrador");
        return admins.Count(a => a.Activo);
    }
}