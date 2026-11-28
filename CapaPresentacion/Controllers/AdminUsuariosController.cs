using CapaNegocio.Services;
using CapaPresentacion.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CapaPresentacion.Controllers;

[Authorize(Roles = "Administrador")]
public class AdminUsuariosController : Controller
{
    private readonly UsuarioAdminService _adminService;

    public AdminUsuariosController(UsuarioAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var dtos = await _adminService.ListarUsuariosAsync();
        var modelo = dtos.Select(d => new AdminUsuarioItemViewModel
        {
            Id = d.Id,
            NombreCompleto = d.NombreCompleto,
            Email = d.Email,
            RolActual = d.RolActual,
            NuevoRol = d.RolActual,
            Activo = d.Activo
        }).ToList();

        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarRol(string usuarioId, string nuevoRol)
    {
        var res = await _adminService.CambiarRolAsync(usuarioId, nuevoRol);
        TempData[res.Exito ? "MensajeExito" : "MensajeError"] = res.Mensaje;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(string usuarioId, bool activo)
    {
        var res = await _adminService.CambiarEstadoAsync(usuarioId, activo);
        TempData[res.Exito ? "MensajeExito" : "MensajeError"] = res.Mensaje;
        return RedirectToAction(nameof(Index));
    }
}