using System.Collections.Generic;
using System.Linq;

namespace TechShop.Models;

public class PanierViewModel
{
    public Panier Panier { get; set; } = null!;
    public List<LignePanier> Lignes { get; set; } = new();

    public decimal Total =>
        Lignes.Sum(l => l.Produit.Prix * l.Quantite);
}

