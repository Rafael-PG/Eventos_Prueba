using System.Security.Claims;
using Eventos.Application.DTOs;
using Eventos.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Eventos.Web.Pages.Account;

public class LoginModel : PageModel
{
    private readonly EventosApiClient _apiClient;

    public LoginModel(EventosApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [BindProperty]
    public LoginRequest Entrada { get; set; } = new();

    public string? MensajeError { get; private set; }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("/Eventos");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Page();

        var (sesion, mensajeError) = await _apiClient.LoginAsync(Entrada, cancellationToken);

        if (sesion is null)
        {
            MensajeError = mensajeError ?? "No se pudo iniciar sesión.";
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, sesion.Usuario.Id.ToString()),
            new(ClaimTypes.Name, sesion.Usuario.Nombre),
            new(ClaimTypes.Email, sesion.Usuario.Email),
            new(ClaimTypes.Role, sesion.Usuario.Rol.ToString()),
            new("access_token", sesion.Token)
        };

        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad),
            new AuthenticationProperties { ExpiresUtc = sesion.ExpiraEnUtc });

        return RedirectToPage("/Eventos");
    }
}
