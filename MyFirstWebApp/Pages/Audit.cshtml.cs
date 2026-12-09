using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyFirstWebApp.Services;

namespace MyFirstWebApp.Pages;

[Authorize(Policy = "AdminOnly")]
public class AuditModel : PageModel
{
    private readonly ProductService _svc;
    public AuditModel(ProductService svc) => _svc = svc;

    [BindProperty(SupportsGet = true)] public string? Login { get; set; }
    public List<AuditRow> Rows { get; set; } = new();

    public async Task OnGetAsync() => Rows = await _svc.AuditAsync(Login);
}