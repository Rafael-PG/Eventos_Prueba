using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Eventos.Web.Pages;

public class IndexModel : PageModel
{
    public string? NombreUsuario { get; private set; }
    public string? RolUsuario { get; private set; }

    public void OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            NombreUsuario = User.Identity.Name;
            RolUsuario = User.FindFirst(ClaimTypes.Role)?.Value;
        }
    }
}
