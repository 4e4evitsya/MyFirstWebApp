using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using MyFirstWebApp.Services;

namespace MyFirstWebApp.Pages;

[Authorize(Policy = "AdminOnly")]
public class EditProductModel : PageModel
{
    private readonly ProductService _svc;
    public EditProductModel(ProductService svc) => _svc = svc;

    [BindProperty] public int ProductId { get; set; }

    [BindProperty, Required(ErrorMessage = "Укажите название"), StringLength(200, ErrorMessage = "Название не длиннее 200 символов")]
    public string Name { get; set; } = "";

    [BindProperty] public int CategoryId { get; set; }
    [BindProperty] public int ManufacturerId { get; set; }

    [BindProperty, Required(ErrorMessage = "Укажите SKU"), StringLength(50, ErrorMessage = "SKU не длиннее 50 символов")]
    public string Sku { get; set; } = "";

    [BindProperty, Range(0.01, 10000000, ErrorMessage = "Цена должна быть больше нуля")]
    public decimal Price { get; set; }

    [BindProperty, Range(0, 120, ErrorMessage = "Гарантия от 0 до 120 месяцев")]
    public int Warranty { get; set; }

    public List<Lookup> Categories { get; set; } = new();
    public List<Lookup> Manufacturers { get; set; } = new();
    public string? Error { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var p = await _svc.GetAsync(id);
        if (p is null) return RedirectToPage("/Products");

        ProductId = p.Id; Name = p.Name; CategoryId = p.CategoryId;
        ManufacturerId = p.ManufacturerId; Sku = p.Sku;
        Price = p.Price; Warranty = p.Warranty;

        await LoadLookups();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadLookups();
            return Page();
        }

        try
        {
            await _svc.UpdateAsync(ProductId, Name, CategoryId, ManufacturerId, Sku, Price, Warranty);
            TempData["Msg"] = "Товар обновлён";
            return RedirectToPage("/Products");
        }
        catch (SqlException ex) when (ex.Number == 229)
        {
            Error = "У вашей учётной записи нет права на это действие";
        }
        catch (SqlException ex)
        {
            Error = "Ошибка SQL: " + ex.Message;
        }

        await LoadLookups();
        return Page();
    }

    private async Task LoadLookups()
    {
        Categories = await _svc.CategoriesAsync();
        Manufacturers = await _svc.ManufacturersAsync();
    }
}