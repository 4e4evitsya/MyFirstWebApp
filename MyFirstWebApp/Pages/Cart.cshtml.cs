using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyFirstWebApp.Services;

namespace MyFirstWebApp.Pages;

public class CartModel : PageModel
{
    private readonly ProductService _svc;
    public CartModel(ProductService svc) => _svc = svc;

    public List<CartItem> Items { get; set; } = new();
    public decimal Total => Items.Sum(i => i.Total);
    public string? Message { get; set; }
    public string? Error { get; set; }

    public async Task OnGetAsync()
    {
        Message = TempData["Msg"] as string;
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostSetQtyAsync(int id, int qty)
    {
        await SafeAsync(() => _svc.CartSetQtyAsync(id, qty));
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync(int id)
    {
        await SafeAsync(() => _svc.CartRemoveAsync(id));
        TempData["Msg"] = "Позиция удалена из корзины";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostClearAsync()
    {
        await SafeAsync(() => _svc.CartClearAsync());
        TempData["Msg"] = "Корзина очищена";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCheckoutAsync()
    {
        await SafeAsync(() => _svc.CartCheckoutAsync());
        TempData["Msg"] = "Корзина оформлена, действие записано в журнал";
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        try { Items = await _svc.CartAsync(); }
        catch (Exception ex)
        {
            Items = new();
            Error = "Не удалось загрузить корзину: " + ex.Message;
        }
    }

    private static async Task SafeAsync(Func<Task> action)
    {
        try { await action(); }
        catch (Exception) { }
    }
}