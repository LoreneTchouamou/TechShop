using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TechShop.Models;

namespace TechShop.Controllers;

public class UtilisateursController : Controller
{
    private readonly TechShopContext _context;

    public UtilisateursController(TechShopContext context)
    {
        _context = context;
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

        var clientsAyantAchete = await _context.Commandes
            .Where(c => c.LignesCommande.Any(lc => lc.Produit.VendeurId == userId))
            .Select(c => c.UtilisateurId)
            .Distinct()
            .ToListAsync();

        var idsAutorises = new List<int> { userId };
        idsAutorises.AddRange(clientsAyantAchete.Where(id => id != userId));

        var utilisateurs = await _context.Utilisateurs
            .Where(u => idsAutorises.Contains(u.UtilisateurId))
            .OrderBy(u => u.Role == "Vendeur" ? 0 : 1)
            .ThenBy(u => u.Nom)
            .Select(u => new { u.UtilisateurId, u.Nom, u.Email, u.Role })
            .ToListAsync();

        var vm = utilisateurs.Select(u => new UtilisateurEditViewModel
        {
            UtilisateurId = u.UtilisateurId,
            Nom = u.Nom,
            Email = u.Email,
            Role = u.Role
        }).ToList();

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        if (id != userId)
        {
            var clientAcheteChezMoi = await _context.Commandes
                .AnyAsync(c => c.UtilisateurId == id && c.LignesCommande.Any(lc => lc.Produit.VendeurId == userId));
            if (!clientAcheteChezMoi)
            {
                return Forbid();
            }
        }

        var user = await _context.Utilisateurs.FindAsync(id);
        if (user == null) return NotFound();

        var vm = new UtilisateurDetailViewModel
        {
            UtilisateurId = user.UtilisateurId,
            Nom = user.Nom,
            Email = user.Email,
            Role = user.Role,
            DateCreation = user.DateCreation,
            NbProduits = await _context.Produits.CountAsync(p => p.VendeurId == id)
        };

        if (user.Role == "Client")
        {
            var panier = await _context.Paniers
                .Include(p => p.LignesPanier)
                .ThenInclude(lp => lp.Produit)
                .FirstOrDefaultAsync(p => p.UtilisateurId == id);
            vm.Panier = panier;
            vm.LignesPanier = panier?.LignesPanier.ToList() ?? new List<LignePanier>();

            vm.Commandes = await _context.Commandes
                .Include(c => c.LignesCommande)
                .Where(c => c.UtilisateurId == id)
                .OrderByDescending(c => c.DateCommande)
                .ToListAsync();
        }

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        if (id != userId)
        {
            var clientAcheteChezMoi = await _context.Commandes
                .AnyAsync(c => c.UtilisateurId == id && c.LignesCommande.Any(lc => lc.Produit.VendeurId == userId));
            if (!clientAcheteChezMoi)
            {
                return Forbid();
            }
        }

        var user = await _context.Utilisateurs.FindAsync(id);
        if (user == null) return NotFound();

        LoadRoles(user.Role);

        var vm = new UtilisateurEditViewModel
        {
            UtilisateurId = user.UtilisateurId,
            Nom = user.Nom,
            Email = user.Email,
            Role = user.Role
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UtilisateurEditViewModel model)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        if (id != model.UtilisateurId) return BadRequest();

        if (id != userId)
        {
            var clientAcheteChezMoi = await _context.Commandes
                .AnyAsync(c => c.UtilisateurId == id && c.LignesCommande.Any(lc => lc.Produit.VendeurId == userId));
            if (!clientAcheteChezMoi)
            {
                return Forbid();
            }
        }

        var user = await _context.Utilisateurs.FindAsync(id);
        if (user == null) return NotFound();

        var emailExiste = await _context.Utilisateurs
            .AnyAsync(u => u.Email == model.Email && u.UtilisateurId != id);
        if (emailExiste)
        {
            ModelState.AddModelError("Email", "Cet email est déjà utilisé par un autre utilisateur.");
        }

        if (!ModelState.IsValid)
        {
            LoadRoles(model.Role);
            return View(model);
        }

        user.Nom = model.Nom;
        user.Email = model.Email;
        user.Role = model.Role;

        await _context.SaveChangesAsync();

        TempData["Message"] = "Utilisateur mis à jour avec succès.";
        return RedirectToAction(nameof(Index));
    }

    private void LoadRoles(string? selectedRole = null)
    {
        ViewBag.Roles = new SelectList(
            new[] { new { Value = "Client", Text = "Client" }, new { Value = "Vendeur", Text = "Vendeur" } },
            "Value", "Text", selectedRole);
    }
}
