using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using MyFirstWebApp.Services;

namespace MyFirstWebApp.Pages;

public class ProductsModel : PageModel
{
    private readonly ProductService _svc;
    private readonly IAuthorizationService _authz;

    public ProductsModel(ProductService svc, IAuthorizationService authz)
    {
        _svc = svc;
        _authz = authz;
    }

    // фильтры
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int? CategoryId { get; set; }
    [BindProperty(SupportsGet = true)] public int? ManufacturerId { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MinPrice { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MaxPrice { get; set; }

    // сортировка и страницы
    [BindProperty(SupportsGet = true)] public string? Sort { get; set; }
    [BindProperty(SupportsGet = true)] public bool Desc { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNo { get; set; } = 1;
    public const int PageSize = 10;
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

    // форма добавления
    [BindProperty] public string NewName { get; set; } = "";
    [BindProperty] public int NewCategoryId { get; set; }
    [BindProperty] public int NewManufacturerId { get; set; }
    [BindProperty] public string NewSku { get; set; } = "";
    [BindProperty] public decimal NewPrice { get; set; }
    [BindProperty] public int NewWarranty { get; set; }

    public List<Product> Items { get; set; } = new();
    public List<Lookup> Categories { get; set; } = new();
    public List<Lookup> Manufacturers { get; set; } = new();
    public string? Message { get; set; }
    public bool IsError { get; set; }

    public async Task OnGetAsync()
    {
        Message = TempData["Msg"] as string;
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostCartAsync(int id)
{
    await _svc.CartAddAsync(id);
    TempData["Msg"] = "Товар добавлен в корзину";
    return RedirectToPage();
}

    public async Task<IActionResult> OnPostAddAsync()
    {
        if (!await IsAdminAsync()) return RedirectToPage("/AccessDenied");

        await Run(() => _svc.AddAsync(NewName, NewCategoryId, NewManufacturerId,
                                      NewSku, NewPrice, NewWarranty), "Товар добавлен");
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (!await IsAdminAsync()) return RedirectToPage("/AccessDenied");

        await Run(() => _svc.DeleteAsync(id), "Товар удалён");
        await LoadAsync();
        return Page();
    }

    private async Task<bool> IsAdminAsync()
        => (await _authz.AuthorizeAsync(User, "AdminOnly")).Succeeded;

    private async Task Run(Func<Task> action, string okMessage)
    {
        try
        {
            await action();
            Message = okMessage;
        }
        catch (SqlException ex) when (ex.Number == 229)
        {
            Message = "У вашей учётной записи нет права на это действие";
            IsError = true;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            Message = "Нельзя: на запись есть ссылки в других таблицах (заказы, поставщики и т.д.)";
            IsError = true;
        }
        catch (SqlException ex)
        {
            Message = "Ошибка SQL: " + ex.Message;
            IsError = true;
        }
    }

    private async Task LoadAsync()
    {
        var all = await _svc.SearchAsync(Search, CategoryId, ManufacturerId, MinPrice, MaxPrice);

        IEnumerable<Product> q = Sort switch
        {
            "name"  => Desc ? all.OrderByDescending(p => p.Name)  : all.OrderBy(p => p.Name),
            "price" => Desc ? all.OrderByDescending(p => p.Price) : all.OrderBy(p => p.Price),
            _ => all
        };

        var sorted = q.ToList();
        TotalCount = sorted.Count;
        if (PageNo < 1) PageNo = 1;
        Items = sorted.Skip((PageNo - 1) * PageSize).Take(PageSize).ToList();

        Categories = await _svc.CategoriesAsync();
        Manufacturers = await _svc.ManufacturersAsync();
    }
}