using System.Collections.Generic;

namespace TechShop.Models;

public class CatalogueViewModel
{
    public List<Categorie> Categories { get; set; } = new();
    public List<Produit> Produits { get; set; } = new();

    public int? CategorieId { get; set; }
    public string? Search { get; set; }
}

