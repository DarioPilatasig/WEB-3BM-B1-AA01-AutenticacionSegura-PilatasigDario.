using CapaDatos.Entities;
using CapaPresentacion.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CapaPresentacion.Controllers;

[Authorize]
public class PerfilController : Controller
{
    private readonly UserManager<UsuarioApp> _userManager;
    private readonly SignInManager<UsuarioApp> _signInManager;

    public PerfilController(
        UserManager<UsuarioApp> userManager,
        SignInManager<UsuarioApp> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var usuario = await _userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return RedirectToAction("Login", "Cuenta");
        }

        var roles = await _userManager.GetRolesAsync(usuario);
        var vm = new PerfilViewModel
        {
            NombreCompleto = usuario.NombreCompleto,
            Email = usuario.Email ?? string.Empty,
            Rol = roles.FirstOrDefault() ?? "Cliente",
            Activo = usuario.Activo
        };

        return View(vm);
    }

    [HttpGet]
    public IActionResult CambiarPassword() => View(new CambiarPasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarPassword(CambiarPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var usuario = await _userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return RedirectToAction("Login", "Cuenta");
        }

        var cambio = await _userManager.ChangePasswordAsync(usuario, model.PasswordActual, model.NuevaPassword);
        if (!cambio.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "No se pudo cambiar la contraseña. Verifique su contraseña actual y los requisitos de seguridad.");
            return View(model);
        }

        await _signInManager.RefreshSignInAsync(usuario);
        TempData["MensajeExito"] = "Contraseña cambiada correctamente.";
        return RedirectToAction(nameof(Index));
    }
}