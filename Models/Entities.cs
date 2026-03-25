using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace TechShop.Models;

public class Utilisateur
{
    public int UtilisateurId { get; set; }
    public string Nom { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string MotDePasse { get; set; } = null!;
    public string Role { get; set; } = null!; // "Client" ou "Vendeur"
    public DateTime DateCreation { get; set; }

    public ICollection<Produit> Produits { get; set; } = new List<Produit>();
    public Panier? Panier { get; set; }
    public ICollection<Commande> Commandes { get; set; } = new List<Commande>();
}

public class Categorie
{
    public int CategorieId { get; set; }
    public string Nom { get; set; } = null!;

    public ICollection<Produit> Produits { get; set; } = new List<Produit>();
}

public class Produit
{
    public int ProduitId { get; set; }
    public string Titre { get; set; } = null!;
    public string Description { get; set; } = null!;
    /// <summary>Caractéristiques techniques (une par ligne, ex: Processeur, Autonomie, Dimensions).</summary>
    public string? Caracteristiques { get; set; }
    public decimal Prix { get; set; }
    public string ImageUrl { get; set; } = null!;
    public int QuantiteStock { get; set; }

    public int CategorieId { get; set; }
    public int VendeurId { get; set; }

    [ValidateNever]
    public Categorie Categorie { get; set; } = null!;
    [ValidateNever]
    public Utilisateur Vendeur { get; set; } = null!;
    public ICollection<LignePanier> LignesPanier { get; set; } = new List<LignePanier>();
    public ICollection<LigneCommande> LignesCommande { get; set; } = new List<LigneCommande>();
}

public class Panier
{
    public int PanierId { get; set; }
    public int UtilisateurId { get; set; }

    [ValidateNever]
    public Utilisateur Utilisateur { get; set; } = null!;
    public ICollection<LignePanier> LignesPanier { get; set; } = new List<LignePanier>();
}

public class LignePanier
{
    public int LignePanierId { get; set; }
    public int PanierId { get; set; }
    public int ProduitId { get; set; }
    public int Quantite { get; set; }

    [ValidateNever]
    public Panier Panier { get; set; } = null!;
    [ValidateNever]
    public Produit Produit { get; set; } = null!;
}

public class Commande
{
    public int CommandeId { get; set; }
    public int UtilisateurId { get; set; }
    public DateTime DateCommande { get; set; }
    public decimal MontantTotal { get; set; }
    public string StatutPaiement { get; set; } = null!;
    /// <summary>Null ou "Aucune" = pas de demande. "Demandée" = client a demandé. "Validée" = annulée + remboursé. "Refusée"</summary>
    public string? StatutAnnulation { get; set; }

    [ValidateNever]
    public Utilisateur Utilisateur { get; set; } = null!;
    public ICollection<LigneCommande> LignesCommande { get; set; } = new List<LigneCommande>();
    [ValidateNever]
    public Facture? Facture { get; set; }
}

public class LigneCommande
{
    public int LigneCommandeId { get; set; }
    public int CommandeId { get; set; }
    public int ProduitId { get; set; }
    public int Quantite { get; set; }
    public decimal PrixUnitaire { get; set; }

    [ValidateNever]
    public Commande Commande { get; set; } = null!;
    [ValidateNever]
    public Produit Produit { get; set; } = null!;
}

public class Facture
{
    public int FactureId { get; set; }
    public int CommandeId { get; set; }
    public DateTime DateFacture { get; set; }
    public decimal MontantTotal { get; set; }

    [ValidateNever]
    public Commande Commande { get; set; } = null!;
}

