using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TechShop.Helpers;
using TechShop.Models;

namespace TechShop.Controllers;

public class ProduitsController : Controller
{
    private readonly TechShopContext _context;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IWebHostEnvironment _env;

    public ProduitsController(TechShopContext context, IHttpClientFactory httpClientFactory, IWebHostEnvironment env)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
        _env = env;
    }

    private IActionResult? EnsureVendeur(out int userId)
    {
        userId = HttpContext.Session.GetInt32(SessionKeys.UserId) ?? 0;
        var role = HttpContext.Session.GetString(SessionKeys.UserRole);

        if (userId == 0)
        {
            return RedirectToAction("Login", "Auth");
        }

        if (!string.Equals(role, "Vendeur", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction("Index", "Catalogue");
        }

        return null;
    }

    public async Task<IActionResult> Index()
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        var produits = await _context.Produits
            .Include(p => p.Categorie)
            .Where(p => p.VendeurId == userId)
            .OrderBy(p => p.Titre)
            .ToListAsync();

        return View(produits);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var guard = EnsureVendeur(out _);
        if (guard != null) return guard;

        await LoadCategoriesAsync();
        return View(new Produit());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Produit produit, IFormFile? imageFile)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        produit.VendeurId = userId;
        produit.ImageUrl = await SaveProductImageAsync(imageFile) ?? ImageHelper.DefaultProductImage;

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(produit.CategorieId);
            return View(produit);
        }

        _context.Produits.Add(produit);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        var produit = await _context.Produits.FirstOrDefaultAsync(p => p.ProduitId == id && p.VendeurId == userId);
        if (produit == null) return NotFound();

        await LoadCategoriesAsync(produit.CategorieId);
        return View(produit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Produit produit, IFormFile? imageFile)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        if (id != produit.ProduitId) return BadRequest();

        var existing = await _context.Produits.FirstOrDefaultAsync(p => p.ProduitId == id && p.VendeurId == userId);
        if (existing == null) return NotFound();

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(produit.CategorieId);
            return View(produit);
        }

        existing.Titre = produit.Titre;
        existing.Description = produit.Description;
        existing.Caracteristiques = produit.Caracteristiques;
        existing.Prix = produit.Prix;
        existing.QuantiteStock = produit.QuantiteStock;
        existing.CategorieId = produit.CategorieId;

        if (imageFile != null)
        {
            existing.ImageUrl = await SaveProductImageAsync(imageFile) ?? existing.ImageUrl;
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        var produit = await _context.Produits
            .Include(p => p.Categorie)
            .FirstOrDefaultAsync(p => p.ProduitId == id && p.VendeurId == userId);
        if (produit == null) return NotFound();

        return View(produit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        var produit = await _context.Produits.FirstOrDefaultAsync(p => p.ProduitId == id && p.VendeurId == userId);
        if (produit == null) return NotFound();

        _context.Produits.Remove(produit);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ImportDummy()
    {
        var guard = EnsureVendeur(out _);
        if (guard != null) return guard;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportDummy(int? limit, bool remplacerCatalogue = false)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        var nbImportes = 0;
        try
        {
            var client = _httpClientFactory.CreateClient();
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            // Récupération des catégories Tech uniquement : laptops + smartphones
            var urls = new[]
            {
                $"https://dummyjson.com/products/category/laptops?limit={limit ?? 30}",
                $"https://dummyjson.com/products/category/smartphones?limit={limit ?? 30}"
            };

            var tousLesProduits = new List<DummyJsonProduct>();
            foreach (var url in urls)
            {
                var response = await client.GetAsync(url);
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<DummyJsonResponse>(json, options);
                if (data?.Products != null)
                {
                    tousLesProduits.AddRange(data.Products);
                }
            }

            // Dédupliquer par ID API
            var produitsUniques = tousLesProduits
                .GroupBy(p => p.Id)
                .Select(g => g.First())
                .ToList();

            if (!produitsUniques.Any())
            {
                TempData["ImportMessage"] = "Aucun produit trouvé dans les catégories laptops et smartphones.";
                return RedirectToAction(nameof(ImportDummy));
            }

            var categories = await _context.Categories.ToListAsync();
            var catDivers = categories.FirstOrDefault(c => c.Nom == "Divers") ?? categories.First();

            if (remplacerCatalogue)
            {
                var aSupprimer = await _context.Produits
                    .Where(p => p.VendeurId == userId)
                    .ToListAsync();
                _context.Produits.RemoveRange(aSupprimer);
                await _context.SaveChangesAsync();
            }

            foreach (var p in produitsUniques)
            {
                var categorieId = MapDummyCategoryToCategorieId(p.Category, categories, catDivers.CategorieId);
                var imageUrl = !string.IsNullOrEmpty(p.Thumbnail)
                    ? p.Thumbnail
                    : (p.Images?.FirstOrDefault() ?? "https://via.placeholder.com/300x200?text=Produit");

                var produit = new Produit
                {
                    Titre = p.Title.Length > 200 ? p.Title[..200] : p.Title,
                    Description = p.Description.Length > 2000 ? p.Description[..2000] : p.Description,
                    Prix = p.Price,
                    ImageUrl = imageUrl,
                    QuantiteStock = Math.Max(0, p.Stock),
                    CategorieId = categorieId,
                    VendeurId = userId
                };

                _context.Produits.Add(produit);
                nbImportes++;
            }

            await _context.SaveChangesAsync();
            var msg = remplacerCatalogue
                ? $"{nbImportes} produit(s) importé(s). Le catalogue a été remplacé par des articles informatiques uniquement."
                : $"{nbImportes} produit(s) importé(s) avec succès. Ils apparaissent dans « Mes produits ».";
            TempData["ImportMessage"] = msg;
        }
        catch (Exception ex)
        {
            TempData["ImportErreur"] = $"Erreur lors de l'import : {ex.Message}";
            return RedirectToAction(nameof(ImportDummy));
        }

        return RedirectToAction(nameof(Index));
    }

    private static int MapDummyCategoryToCategorieId(string dummyCategory, List<Categorie> categories, int defaultId)
    {
        var nom = dummyCategory?.Trim().ToLowerInvariant() ?? "";
        return nom switch
        {
            "laptops" => categories.FirstOrDefault(c => c.Nom == "Ordinateurs portables")?.CategorieId ?? defaultId,
            "desktop" or "desktops" => categories.FirstOrDefault(c => c.Nom == "Ordinateurs de bureau")?.CategorieId ?? defaultId,
            "tablets" or "tablet" => categories.FirstOrDefault(c => c.Nom == "Tablettes")?.CategorieId ?? defaultId,
            "smartphones" or "mobile" => categories.FirstOrDefault(c => c.Nom == "Smartphones")?.CategorieId ?? defaultId,
            _ => defaultId
        };
    }

    private async Task<string?> SaveProductImageAsync(IFormFile? file)
    {
        if (file == null || file.Length == 0) return null;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || ext is not (".jpg" or ".jpeg" or ".png" or ".gif" or ".webp"))
        {
            ext = ".jpg";
        }

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var uploadsDir = Path.Combine(_env.WebRootPath, "images", "products");
        Directory.CreateDirectory(uploadsDir);

        var filePath = Path.Combine(uploadsDir, fileName);
        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return $"/images/products/{fileName}";
    }

    private async Task LoadCategoriesAsync(int? selectedId = null)
    {
        var categories = await _context.Categories
            .OrderBy(c => c.Nom)
            .ToListAsync();

        ViewBag.Categories = new SelectList(categories, "CategorieId", "Nom", selectedId);
    }
}

