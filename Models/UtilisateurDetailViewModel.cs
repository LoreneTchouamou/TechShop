namespace TechShop.Models;

public class UtilisateurDetailViewModel
{
    public int UtilisateurId { get; set; }
    public string Nom { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Role { get; set; } = null!;
    public DateTime DateCreation { get; set; }

    public Panier? Panier { get; set; }
    public List<LignePanier> LignesPanier { get; set; } = new();
    public List<Commande> Commandes { get; set; } = new();
    public int NbProduits { get; set; }
}
