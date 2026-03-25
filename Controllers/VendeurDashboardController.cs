using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechShop.Models;

namespace TechShop.Controllers;

public class VendeurDashboardController : Controller
{
    private readonly TechShopContext _context;

    public VendeurDashboardController(TechShopContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        var role = HttpContext.Session.GetString(SessionKeys.UserRole);

        if (userId == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        if (!string.Equals(role, "Vendeur", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction("Index", "Catalogue");
        }

        var nbProduits = await _context.Produits.CountAsync(p => p.VendeurId == userId.Value);

        // Chiffre d'affaires : somme des ventes (Payé ou Livrée), excluant les commandes annulées
        var chiffreAffaires = await _context.LignesCommande
            .Include(lc => lc.Commande)
            .Include(lc => lc.Produit)
            .Where(lc => lc.Produit.VendeurId == userId.Value)
            .Where(lc => (lc.Commande.StatutAnnulation ?? "Aucune") != "Validée")
            .Where(lc => lc.Commande.StatutPaiement != "Annulée")
            .Where(lc => lc.Commande.StatutPaiement == "Payé" || lc.Commande.StatutPaiement == "Livrée")
            .SumAsync(lc => lc.PrixUnitaire * lc.Quantite);

        ViewBag.NbProduits = nbProduits;
        ViewBag.ChiffreAffaires = chiffreAffaires;
        return View();
    }
}

