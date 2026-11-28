using System.Web;
using CapaDatos.Entities;
using CapaNegocio.Interfaces;
using CapaPresentacion.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CapaPresentacion.Controllers;

public class CuentaController : Controller
{
    private readonly UserManager<UsuarioApp> _userManager;
    private readonly SignInManager<UsuarioApp> _signInManager;
    private readonly IEmailService _emailService;

    public CuentaController(
        UserManager<UsuarioApp> userManager,
        SignInManager<UsuarioApp> signInManager,
        IEmailService emailService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailService = emailService;
    }

    [HttpGet]
    public IActionResult Registro() => View(new RegistroViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(RegistroViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existente = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (existente is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "Ya existe una cuenta registrada con este correo.");
            return View(model);
        }

        var usuario = new UsuarioApp
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            NombreCompleto = model.NombreCompleto.Trim(),
            Activo = true
        };

        var creacion = await _userManager.CreateAsync(usuario, model.Password);
        if (!creacion.Succeeded)
        {
            foreach (var error in creacion.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await _userManager.AddToRoleAsync(usuario, "Cliente");
        await _signInManager.SignInAsync(usuario, isPersistent: false);

        return RedirectToAction("Index", "Perfil");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var usuario = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (usuario is null)
        {
            ModelState.AddModelError(string.Empty, "Credenciales inválidas.");
            return View(model);
        }

        if (!usuario.Activo)
        {
            ModelState.AddModelError(string.Empty, "Credenciales inválidas o cuenta no disponible.");
            return View(model);
        }

        var resultado = await _signInManager.PasswordSignInAsync(
            usuario.UserName!,
            model.Password,
            isPersistent: model.Recordarme,
            lockoutOnFailure: true);

        if (resultado.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }
            return RedirectToAction("Index", "Perfil");
        }

        if (resultado.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "La cuenta está bloqueada temporalmente por intentos fallidos.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Credenciales inválidas.");
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult OlvidePassword() => View(new OlvidePasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OlvidePassword(OlvidePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var usuario = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (usuario is not null && usuario.Activo)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
            var tokenEncoded = HttpUtility.UrlEncode(token);
            var enlace = Url.Action(
                action: nameof(RestablecerPassword),
                controller: "Cuenta",
                values: new { userId = usuario.Id, token = tokenEncoded },
                protocol: Request.Scheme);

            if (!string.IsNullOrEmpty(enlace))
            {
                var html = $@"
                    <p>Hola {usuario.NombreCompleto},</p>
                    <p>Recibimos una solicitud para restablecer tu contraseña en Mantenimiento Automotriz.</p>
                    <p><a href=""{enlace}"">Haz clic aquí para crear una nueva contraseña</a></p>
                    <p>Este enlace tiene vigencia limitada y se invalida al usarse.</p>";

                await _emailService.EnviarCorreoAsync(
                    usuario.Email!,
                    "Recuperación de contraseña - Mantenimiento Automotriz",
                    html);
            }
        }

        ViewBag.MensajeEnviado = "Si el correo está registrado y activo, hemos enviado un enlace de recuperación.";
        return View(new OlvidePasswordViewModel());
    }

    [HttpGet]
    public IActionResult RestablecerPassword(string? userId, string? token)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
        {
            return BadRequest("Enlace de restablecimiento incompleto.");
        }

        return View(new RestablecerPasswordViewModel
        {
            UserId = userId,
            Token = token
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestablecerPassword(RestablecerPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var usuario = await _userManager.FindByIdAsync(model.UserId);
        if (usuario is null || !usuario.Activo)
        {
            ModelState.AddModelError(string.Empty, "El enlace no es válido o ha expirado.");
            return View(model);
        }

        var tokenDecodificado = HttpUtility.UrlDecode(model.Token);
        var resultado = await _userManager.ResetPasswordAsync(usuario, tokenDecodificado, model.NuevaPassword);
        if (resultado.Succeeded)
        {
            TempData["MensajeExito"] = "Contraseña actualizada. Ya puedes iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }

        ModelState.AddModelError(string.Empty, "El token es inválido, venció o ya fue utilizado.");
        return View(model);
    }

    [HttpGet]
    public IActionResult AccesoDenegado() => View();
}