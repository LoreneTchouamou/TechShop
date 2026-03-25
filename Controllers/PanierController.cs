using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechShop.Models;

namespace TechShop.Controllers;

public class PanierController : Controller
{
    private readonly TechShopContext _context;

    public PanierController(TechShopContext context)
    {
        _context = context;
    }

    // Affichage du panier + total
    public async Task<IActionResult> Index()
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (userId == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        var panier = await GetOrCreatePanierAsync(userId.Value);

        await _context.Entry(panier)
            .Collection(p => p.LignesPanier)
            .Query()
            .Include(lp => lp.Produit)
            .LoadAsync();

        var vm = new PanierViewModel
        {
            Panier = panier,
            Lignes = panier.LignesPanier.ToList()
        };

        return View(vm);
    }

    // Ajouter un produit au panier
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ajouter(int produitId, int quantite = 1, string? returnUrl = null)
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (userId == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        var produit = await _context.Produits.FindAsync(produitId);
        if (produit == null)
        {
            return NotFound();
        }

        if (produit.QuantiteStock == 0)
        {
            TempData["ErreurStock"] = "Cet article n'est plus disponible pour le moment.";
            return RedirectToLocal(returnUrl) ?? RedirectToAction("Index", "Catalogue");
        }

        var panier = await GetOrCreatePanierAsync(userId.Value);

        var ligne = await _context.LignesPanier
            .FirstOrDefaultAsync(l => l.PanierId == panier.PanierId && l.ProduitId == produitId);

        var quantiteTotale = ligne == null ? quantite : ligne.Quantite + quantite;

        if (quantiteTotale > produit.QuantiteStock)
        {
            TempData["ErreurStock"] = $"Désolé, le stock est insuffisant. Il ne reste que {produit.QuantiteStock} article(s) disponible(s) pour « {produit.Titre} ».";
            return RedirectToLocal(returnUrl) ?? RedirectToAction(nameof(Index));
        }

        if (ligne == null)
        {
            ligne = new LignePanier
            {
                PanierId = panier.PanierId,
                ProduitId = produitId,
                Quantite = quantite
            };
            _context.LignesPanier.Add(ligne);
        }
        else
        {
            ligne.Quantite += quantite;
        }

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // Modifier la quantité d'une ligne
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Modifier(int lignePanierId, int quantite)
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (userId == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        var ligne = await _context.LignesPanier
            .Include(l => l.Panier)
            .Include(l => l.Produit)
            .FirstOrDefaultAsync(l => l.LignePanierId == lignePanierId);

        if (ligne == null || ligne.Panier.UtilisateurId != userId.Value)
        {
            return NotFound();
        }

        if (quantite <= 0)
        {
            _context.LignesPanier.Remove(ligne);
        }
        else
        {
            if (quantite > ligne.Produit.QuantiteStock)
            {
                TempData["ErreurStock"] = $"Désolé, le stock est insuffisant. Il ne reste que {ligne.Produit.QuantiteStock} article(s) disponible(s) pour « {ligne.Produit.Titre} ».";
                return RedirectToAction(nameof(Index));
            }
            ligne.Quantite = quantite;
        }

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // Supprimer une ligne du panier
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int lignePanierId)
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (userId == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        var ligne = await _context.LignesPanier
            .Include(l => l.Panier)
            .FirstOrDefaultAsync(l => l.LignePanierId == lignePanierId);

        if (ligne == null || ligne.Panier.UtilisateurId != userId.Value)
        {
            return NotFound();
        }

        _context.LignesPanier.Remove(ligne);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    private IActionResult? RedirectToLocal(string? url)
    {
        if (string.IsNullOrEmpty(url) || !Url.IsLocalUrl(url))
            return null;
        return Redirect(url);
    }

    // Méthode utilitaire : récupérer ou créer le panier de l'utilisateur
    private async Task<Panier> GetOrCreatePanierAsync(int userId)
    {
        var panier = await _context.Paniers
            .FirstOrDefaultAsync(p => p.UtilisateurId == userId);

        if (panier != null)
        {
            return panier;
        }

        panier = new Panier
        {
            UtilisateurId = userId
        };

        _context.Paniers.Add(panier);
        await _context.SaveChangesAsync();

        return panier;
    }
}

