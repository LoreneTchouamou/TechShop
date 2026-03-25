using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stripe;
using TechShop.Models;

namespace TechShop.Controllers;

public class PaymentController : Controller
{
    private readonly TechShopContext _context;
    private readonly IConfiguration _configuration;

    public PaymentController(TechShopContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    // Afficher la page de paiement pour le panier courant
    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (userId == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        var panier = await _context.Paniers
            .Include(p => p.LignesPanier)
            .ThenInclude(lp => lp.Produit)
            .FirstOrDefaultAsync(p => p.UtilisateurId == userId.Value);

        if (panier == null || !panier.LignesPanier.Any())
        {
            return RedirectToAction("Index", "Panier");
        }

        var ligneRupture = panier.LignesPanier.FirstOrDefault(l => l.Produit.QuantiteStock == 0);
        if (ligneRupture != null)
        {
            TempData["ErreurStock"] = "Cet article n'est plus disponible pour le moment.";
            return RedirectToAction("Index", "Panier");
        }

        var ligneStockInsuffisant = panier.LignesPanier.FirstOrDefault(l => l.Quantite > l.Produit.QuantiteStock);
        if (ligneStockInsuffisant != null)
        {
            TempData["ErreurStock"] = $"Désolé, le stock est insuffisant. Il ne reste que {ligneStockInsuffisant.Produit.QuantiteStock} article(s) disponible(s) pour « {ligneStockInsuffisant.Produit.Titre} ».";
            return RedirectToAction("Index", "Panier");
        }

        var total = panier.LignesPanier.Sum(l => l.Produit.Prix * l.Quantite);

        var vm = new PaymentViewModel
        {
            MontantTotal = total,
            Currency = _configuration["Stripe:Currency"] ?? "cad",
            PublishableKey = _configuration["Stripe:PublishableKey"] ?? string.Empty
        };

        return View(vm);
    }

    // Traitement du paiement après génération du token Stripe côté client
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessPayment(string stripeToken)
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (userId == null)
        {
            return RedirectToAction("Login", "Auth");
        }

        var panier = await _context.Paniers
            .Include(p => p.LignesPanier)
            .ThenInclude(lp => lp.Produit)
            .FirstOrDefaultAsync(p => p.UtilisateurId == userId.Value);

        if (panier == null || !panier.LignesPanier.Any())
        {
            return RedirectToAction("Index", "Panier");
        }

        var ligneRupture = panier.LignesPanier.FirstOrDefault(l => l.Produit.QuantiteStock == 0);
        if (ligneRupture != null)
        {
            TempData["ErreurStock"] = "Cet article n'est plus disponible pour le moment.";
            return RedirectToAction("Index", "Panier");
        }

        var ligneStockInsuffisant = panier.LignesPanier.FirstOrDefault(l => l.Quantite > l.Produit.QuantiteStock);
        if (ligneStockInsuffisant != null)
        {
            TempData["ErreurStock"] = $"Désolé, le stock est insuffisant. Il ne reste que {ligneStockInsuffisant.Produit.QuantiteStock} article(s) disponible(s) pour « {ligneStockInsuffisant.Produit.Titre} ».";
            return RedirectToAction("Index", "Panier");
        }

        var currency = _configuration["Stripe:Currency"] ?? "cad";
        var total = panier.LignesPanier.Sum(l => l.Produit.Prix * l.Quantite);
        var amountInCents = (long)(total * 100);

        try
        {
            var options = new ChargeCreateOptions
            {
                Amount = amountInCents,
                Currency = currency,
                Description = $"Commande TechShop utilisateur {userId.Value}",
                Source = stripeToken
            };

            var service = new ChargeService();
            var charge = await service.CreateAsync(options);

            if (charge.Status == "succeeded")
            {
                // Créer la commande
                var commande = new Commande
                {
                    UtilisateurId = userId.Value,
                    DateCommande = DateTime.UtcNow,
                    MontantTotal = total,
                    StatutPaiement = "Payé"
                };

                _context.Commandes.Add(commande);
                await _context.SaveChangesAsync();

                foreach (var lignePanier in panier.LignesPanier)
                {
                    // Créer la ligne de commande
                    var lc = new LigneCommande
                    {
                        CommandeId = commande.CommandeId,
                        ProduitId = lignePanier.ProduitId,
                        Quantite = lignePanier.Quantite,
                        PrixUnitaire = lignePanier.Produit.Prix
                    };
                    _context.LignesCommande.Add(lc);

                    // Mettre à jour le stock du produit
                    var produit = lignePanier.Produit;
                    if (produit != null)
                    {
                        var nouvelleQuantite = produit.QuantiteStock - lignePanier.Quantite;
                        produit.QuantiteStock = nouvelleQuantite < 0 ? 0 : nouvelleQuantite;
                    }
                }

                // Créer la facture
                var facture = new Facture
                {
                    CommandeId = commande.CommandeId,
                    DateFacture = DateTime.UtcNow,
                    MontantTotal = total
                };
                _context.Factures.Add(facture);

                // Vider le panier
                _context.LignesPanier.RemoveRange(panier.LignesPanier);

                await _context.SaveChangesAsync();

                return RedirectToAction("Success", new { id = commande.CommandeId });
            }

            return RedirectToAction("Failure");
        }
        catch
        {
            return RedirectToAction("Failure");
        }
    }

    public IActionResult Success(int id)
    {
        ViewBag.CommandeId = id;
        return View();
    }

    public IActionResult Failure()
    {
        return View();
    }
}

