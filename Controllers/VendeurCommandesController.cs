using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechShop.Models;

namespace TechShop.Controllers;

public class VendeurCommandesController : Controller
{
    private readonly TechShopContext _context;

    private static readonly string[] StatutsAutorises = ["Payé", "En cours de livraison", "Livrée"];

    public VendeurCommandesController(TechShopContext context)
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

        var commandes = await _context.Commandes
            .Include(c => c.Utilisateur)
            .Include(c => c.LignesCommande)
                .ThenInclude(lc => lc.Produit)
            .Where(c => c.LignesCommande.Any(lc => lc.Produit.VendeurId == userId))
            .OrderByDescending(c => c.DateCommande)
            .ToListAsync();

        var vm = commandes.Select(c => new CommandeVendeurViewModel
        {
            Commande = c,
            MontantVendeur = c.LignesCommande
                .Where(lc => lc.Produit.VendeurId == userId)
                .Sum(lc => lc.PrixUnitaire * lc.Quantite)
        }).ToList();

        ViewBag.StatutsAutorises = StatutsAutorises;
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatut(int commandeId, string statut)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        if (!StatutsAutorises.Contains(statut))
        {
            return BadRequest("Statut invalide.");
        }

        var commande = await _context.Commandes
            .Include(c => c.LignesCommande)
                .ThenInclude(lc => lc.Produit)
            .FirstOrDefaultAsync(c => c.CommandeId == commandeId);

        if (commande == null)
        {
            return NotFound();
        }

        var contientMesProduits = commande.LignesCommande.Any(lc => lc.Produit.VendeurId == userId);
        if (!contientMesProduits)
        {
            return Forbid();
        }

        if ((commande.StatutAnnulation ?? "Aucune") == "Validée")
        {
            return BadRequest("Commande déjà annulée.");
        }

        commande.StatutPaiement = statut;
        await _context.SaveChangesAsync();

        TempData["MessageStatut"] = "Statut mis à jour avec succès.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValiderAnnulation(int commandeId)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        var commande = await _context.Commandes
            .Include(c => c.LignesCommande)
                .ThenInclude(lc => lc.Produit)
            .FirstOrDefaultAsync(c => c.CommandeId == commandeId);

        if (commande == null) return NotFound();

        var contientMesProduits = commande.LignesCommande.Any(lc => lc.Produit.VendeurId == userId);
        if (!contientMesProduits) return Forbid();

        if ((commande.StatutAnnulation ?? "Aucune") != "Demandée")
        {
            TempData["Erreur"] = "Cette commande n'a pas de demande d'annulation en attente.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var ligne in commande.LignesCommande.Where(lc => lc.Produit.VendeurId == userId))
        {
            ligne.Produit.QuantiteStock += ligne.Quantite;
        }

        commande.StatutAnnulation = "Validée";
        commande.StatutPaiement = "Annulée";
        await _context.SaveChangesAsync();

        var montant = commande.MontantTotal.ToString("C");
        TempData["ToastAnnulation"] = $"Annulation validée. Le montant de {montant} a été restitué au client.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RefuserAnnulation(int commandeId)
    {
        var guard = EnsureVendeur(out var userId);
        if (guard != null) return guard;

        var commande = await _context.Commandes
            .Include(c => c.LignesCommande)
                .ThenInclude(lc => lc.Produit)
            .FirstOrDefaultAsync(c => c.CommandeId == commandeId);

        if (commande == null) return NotFound();

        var contientMesProduits = commande.LignesCommande.Any(lc => lc.Produit.VendeurId == userId);
        if (!contientMesProduits) return Forbid();

        if ((commande.StatutAnnulation ?? "Aucune") != "Demandée")
        {
            TempData["Erreur"] = "Cette commande n'a pas de demande d'annulation en attente.";
            return RedirectToAction(nameof(Index));
        }

        commande.StatutAnnulation = "Refusée";
        await _context.SaveChangesAsync();

        TempData["MessageStatut"] = "Demande d'annulation refusée.";
        return RedirectToAction(nameof(Index));
    }
}
