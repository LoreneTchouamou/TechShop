using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechShop.Models;

namespace TechShop.Controllers;

public class CatalogueController : Controller
{
    private readonly TechShopContext _context;

    public CatalogueController(TechShopContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(int? categorieId, string? search)
    {
        var categories = await _context.Categories
            .OrderBy(c => c.Nom)
            .ToListAsync();

        var query = _context.Produits
            .Include(p => p.Categorie)
            .AsQueryable();

        if (categorieId.HasValue)
        {
            query = query.Where(p => p.CategorieId == categorieId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(p => p.Titre.Contains(s) || p.Description.Contains(s));
        }

        var produits = await query
            .OrderBy(p => p.Titre)
            .ToListAsync();

        var vm = new CatalogueViewModel
        {
            Categories = categories,
            Produits = produits,
            CategorieId = categorieId,
            Search = search
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var produit = await _context.Produits
            .Include(p => p.Categorie)
            .FirstOrDefaultAsync(p => p.ProduitId == id);

        if (produit == null)
        {
            return NotFound();
        }

        return View(produit);
    }
}

