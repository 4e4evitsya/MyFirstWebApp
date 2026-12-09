using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyFirstWebApp.Services;

namespace MyFirstWebApp.Pages;

public class LoginModel : PageModel
{
    private readonly SqlAuthService _auth;
    private readonly ILogger<LoginModel> _log;

    public LoginModel(SqlAuthService auth, ILogger<LoginModel> log)
    {
        _auth = auth;
        _log = log;
    }

    [BindProperty] public string Login { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    public string? Error { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _auth.LoginAsync(Login, Password);
        if (user is null)
        {
            _log.LogWarning("Неудачный вход: {Login}", Login);
            Error = "Неверный логин или пароль";
            return Page();
        }

        var claims = new List<Claim> { new(ClaimTypes.Name, user.Login) };
        claims.AddRange(user.Roles.Select(r => new Claim(ClaimTypes.Role, r)));
        claims.AddRange(user.Permissions.Select(p => new Claim("perm", p)));

        var identity = new ClaimsIdentity(claims, "Cookies");

        // пароль хранится в сессии на сервере, чтобы вызывать процедуры под учёткой пользователя
        HttpContext.Session.SetString("sqlpwd", Password);

        await HttpContext.SignInAsync("Cookies", new ClaimsPrincipal(identity));

        _log.LogInformation("Вход: {Login}, роли: {Roles}", user.Login, string.Join(",", user.Roles));
        return RedirectToPage("/Index");
    }
}