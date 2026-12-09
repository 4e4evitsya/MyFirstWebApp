using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MyFirstWebApp.Pages;

public class AccessDeniedModel : PageModel
{
    public async Task OnGetAsync()
    {
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync("Cookies");
    }
}