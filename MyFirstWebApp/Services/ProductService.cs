using Microsoft.Data.SqlClient;
using System.Data;

namespace MyFirstWebApp.Services;

public record Product(int Id, string Name, string? Category, string? Manufacturer,
                      string? Sku, decimal Price, int? Warranty);
public record ProductEdit(int Id, string Name, int CategoryId, int ManufacturerId,
                          string Sku, decimal Price, int Warranty);
public record Lookup(int Id, string Name);
public record CartItem(int ProductId, string Name, string? Sku, decimal Price, int Qty)
{
    public decimal Total => Price * Qty;
}
public record AuditRow(DateTime At, string Login, string Action, string? Details);

public class ProductService
{
    private readonly IConfiguration _cfg;
    private readonly IHttpContextAccessor _http;

    public ProductService(IConfiguration cfg, IHttpContextAccessor http)
    {
        _cfg = cfg;
        _http = http;
    }

    // подключение под учёткой текущего пользователя
    private async Task<SqlConnection> OpenAsync()
    {
        var ctx = _http.HttpContext!;
        var login = ctx.User.Identity?.Name;
        var pwd = ctx.Session.GetString("sqlpwd");
        if (login is null || pwd is null)
            throw new UnauthorizedAccessException("Нужно войти заново");

        var csb = new SqlConnectionStringBuilder(_cfg.GetConnectionString("Default"))
        {
            UserID = login,
            Password = pwd,
            IntegratedSecurity = false,
            Pooling = false
        };
        var conn = new SqlConnection(csb.ConnectionString);
        await conn.OpenAsync();
        return conn;
    }

    private static SqlCommand Proc(SqlConnection c, string name)
        => new(name, c) { CommandType = CommandType.StoredProcedure };

    // ---------- каталог ----------
    public async Task<List<Product>> SearchAsync(string? search, int? categoryId,
        int? manufacturerId, decimal? min, decimal? max)
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, "dbo.usp_SearchProducts");
        cmd.Parameters.AddWithValue("@Search", string.IsNullOrWhiteSpace(search) ? DBNull.Value : search);
        cmd.Parameters.AddWithValue("@CategoryId", (object?)categoryId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ManufacturerId", (object?)manufacturerId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@MinPrice", (object?)min ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@MaxPrice", (object?)max ?? DBNull.Value);

        var list = new List<Product>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new Product(
                r.GetInt32(0), r.GetString(1),
                r.IsDBNull(2) ? null : r.GetString(2),
                r.IsDBNull(3) ? null : r.GetString(3),
                r.IsDBNull(4) ? null : r.GetString(4),
                r.GetDecimal(5),
                r.IsDBNull(6) ? null : r.GetInt32(6)));
        return list;
    }

    private async Task<List<Lookup>> LookupAsync(string proc)
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, proc);
        var list = new List<Lookup>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(new Lookup(r.GetInt32(0), r.GetString(1)));
        return list;
    }

    public Task<List<Lookup>> CategoriesAsync() => LookupAsync("dbo.usp_GetCategoryList");
    public Task<List<Lookup>> ManufacturersAsync() => LookupAsync("dbo.usp_GetManufacturerList");

    public async Task AddAsync(string name, int categoryId, int manufacturerId,
        string sku, decimal price, int warranty)
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, "dbo.usp_AddProduct");
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@CategoryId", categoryId);
        cmd.Parameters.AddWithValue("@ManufacturerId", manufacturerId);
        cmd.Parameters.AddWithValue("@Sku", sku);
        cmd.Parameters.AddWithValue("@Price", price);
        cmd.Parameters.AddWithValue("@WarrantyMonths", warranty);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int id)
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, "dbo.usp_DeleteProduct");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<ProductEdit?> GetAsync(int id)
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, "dbo.usp_GetProduct");
        cmd.Parameters.AddWithValue("@Id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return new ProductEdit(
            r.GetInt32(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3),
            r.IsDBNull(4) ? "" : r.GetString(4),
            r.GetDecimal(5),
            r.IsDBNull(6) ? 0 : r.GetInt32(6));
    }

    public async Task UpdateAsync(int id, string name, int categoryId, int manufacturerId,
        string sku, decimal price, int warranty)
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, "dbo.usp_UpdateProduct");
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@CategoryId", categoryId);
        cmd.Parameters.AddWithValue("@ManufacturerId", manufacturerId);
        cmd.Parameters.AddWithValue("@Sku", sku);
        cmd.Parameters.AddWithValue("@Price", price);
        cmd.Parameters.AddWithValue("@WarrantyMonths", warranty);
        await cmd.ExecuteNonQueryAsync();
    }

    // ---------- корзина и журнал ----------
    private async Task ExecProcAsync(string proc, params (string Name, object Value)[] ps)
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, proc);
        foreach (var p in ps) cmd.Parameters.AddWithValue(p.Name, p.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    public Task CartAddAsync(int productId) => ExecProcAsync("dbo.usp_CartAdd", ("@ProductId", productId));
    public Task CartSetQtyAsync(int productId, int qty) =>
        ExecProcAsync("dbo.usp_CartSetQty", ("@ProductId", productId), ("@Qty", qty));
    public Task CartRemoveAsync(int productId) => ExecProcAsync("dbo.usp_CartRemove", ("@ProductId", productId));
    public Task CartClearAsync() => ExecProcAsync("dbo.usp_CartClear");
    public Task CartCheckoutAsync() => ExecProcAsync("dbo.usp_CartCheckout");

    public async Task<int> CartCountAsync()
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, "dbo.usp_CartCount");
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<List<CartItem>> CartAsync()
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, "dbo.usp_CartGet");
        var list = new List<CartItem>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new CartItem(r.GetInt32(0), r.GetString(1),
                                  r.IsDBNull(2) ? null : r.GetString(2),
                                  r.GetDecimal(3), r.GetInt32(4)));
        return list;
    }

    public async Task<List<AuditRow>> AuditAsync(string? login)
    {
        await using var conn = await OpenAsync();
        await using var cmd = Proc(conn, "dbo.usp_GetAudit");
        cmd.Parameters.AddWithValue("@Login",
            string.IsNullOrWhiteSpace(login) ? DBNull.Value : login);
        var list = new List<AuditRow>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new AuditRow(r.GetDateTime(0), r.GetString(1), r.GetString(2),
                                  r.IsDBNull(3) ? null : r.GetString(3)));
        return list;
    }
}