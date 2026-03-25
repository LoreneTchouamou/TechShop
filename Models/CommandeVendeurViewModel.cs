namespace TechShop.Models;

public class CommandeVendeurViewModel
{
    public Commande Commande { get; set; } = null!;
    /// <summary>Part du vendeur dans cette commande (somme des lignes de ses produits).</summary>
    public decimal MontantVendeur { get; set; }
}
