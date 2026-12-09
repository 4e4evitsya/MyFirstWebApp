using MyFirstWebApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<SqlAuthService>();
builder.Services.AddScoped<ProductService>();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(30);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});

builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", o =>
    {
        o.LoginPath = "/Login";
        o.AccessDeniedPath = "/AccessDenied";
        o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("AdminOnly", p => p.RequireRole("AppAdmin", "db_owner", "sysadmin"));
    o.AddPolicy("CanUpdate", p => p.RequireClaim("perm", "UPDATE"));
});

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/");                  // всё закрыто...
    o.Conventions.AllowAnonymousToPage("/Login");        // ...кроме входа
    o.Conventions.AllowAnonymousToPage("/AccessDenied");
    o.Conventions.AuthorizePage("/Admin", "AdminOnly");  // только для админов
});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();          // строго до UseAuthentication
app.UseAuthentication();   // строго перед UseAuthorization
app.UseAuthorization();
app.MapRazorPages();
app.Run();