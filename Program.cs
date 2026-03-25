using Microsoft.EntityFrameworkCore;
using TechShop.Data;
using TechShop.Models;
using Stripe;

var builder = WebApplication.CreateBuilder(args);

// EF Core avec SQL Server (ajoute la chaîne dans appsettings.json)
builder.Services.AddDbContext<TechShopContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// MVC
builder.Services.AddControllersWithViews();

// HTTP Client pour les appels API externes (ex: Dummy JSON)
builder.Services.AddHttpClient();

// Sessions
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".TechShop.Session";
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
});

// Stripe
StripeConfiguration.ApiKey = builder.Configuration["Stripe:SecretKey"];

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

await SeedData.EnsureSeededAsync(app.Services);

app.Run();
