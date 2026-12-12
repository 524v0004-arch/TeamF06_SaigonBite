using Microsoft.AspNetCore.Mvc;

namespace OFDH.Controllers;

// Simulated sign-in (A-17): lets the demo switch the role, to show that reports are for the Manager only (FR20).
public class RoleController : Controller
{
    private static readonly string[] Roles = { "Customer", "KitchenStaff", "Admin", "Manager" };

    public IActionResult Set(string role, string? returnUrl)
    {
        if (Roles.Contains(role)) HttpContext.Session.SetString("Role", role);
        return LocalRedirect(string.IsNullOrEmpty(returnUrl) || !Url.IsLocalUrl(returnUrl) ? "/" : returnUrl);
    }
}
