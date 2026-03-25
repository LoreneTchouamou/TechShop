using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechShop.Models;

namespace TechShop.Controllers;

public class CommandesController : Controller
{
    private readonly TechShopContext _context;

    public CommandesController(TechShopContext context)
    {
        _context = context;
    }

    private IActionResult? EnsureClient(out int userId)
    {
        userId = HttpContext.Session.GetInt32(SessionKeys.UserId) ?? 0;
        var role = HttpContext.Session.GetString(SessionKeys.UserRole);

        if (userId == 0)
        {
            return RedirectToAction("Login", "Auth");
        }

        if (!string.Equals(role, "Client", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction("Index", "Catalogue");
        }

        return null;
    }

    public async Task<IActionResult> Index()
    {
        var guard = EnsureClient(out var userId);
        if (guard != null) return guard;

        var commandes = await _context.Commandes
            .Where(c => c.UtilisateurId == userId)
            .OrderByDescending(c => c.DateCommande)
            .ToListAsync();

        return View(commandes);
    }

    public async Task<IActionResult> Details(int id)
    {
        var guard = EnsureClient(out var userId);
        if (guard != null) return guard;

        var commande = await _context.Commandes
            .Include(c => c.Facture)
            .Include(c => c.LignesCommande)
                .ThenInclude(lc => lc.Produit)
            .FirstOrDefaultAsync(c => c.CommandeId == id && c.UtilisateurId == userId);

        if (commande == null) return NotFound();

        return View(commande);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DemanderAnnulation(int id)
    {
        var guard = EnsureClient(out var userId);
        if (guard != null) return guard;

        var commande = await _context.Commandes.FindAsync(id);
        if (commande == null || commande.UtilisateurId != userId) return NotFound();

        if (commande.StatutPaiement == "Livrée")
        {
            TempData["Erreur"] = "Une commande livrée ne peut pas être annulée.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var statutAnnul = commande.StatutAnnulation ?? "Aucune";
        if (statutAnnul == "Demandée" || statutAnnul == "Validée" || statutAnnul == "Refusée")
        {
            TempData["Erreur"] = "Une demande d'annulation a déjà été traitée.";
            return RedirectToAction(nameof(Details), new { id });
        }

        commande.StatutAnnulation = "Demandée";
        await _context.SaveChangesAsync();

        TempData["Message"] = "Demande d'annulation envoyée au vendeur.";
        return RedirectToAction(nameof(Details), new { id });
    }
}

