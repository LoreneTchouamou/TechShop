using Microsoft.EntityFrameworkCore;

namespace TechShop.Models;

public class TechShopContext : DbContext
{
    public TechShopContext(DbContextOptions<TechShopContext> options)
        : base(options)
    {
    }

    public DbSet<Utilisateur> Utilisateurs { get; set; } = null!;
    public DbSet<Categorie> Categories { get; set; } = null!;
    public DbSet<Produit> Produits { get; set; } = null!;
    public DbSet<Panier> Paniers { get; set; } = null!;
    public DbSet<LignePanier> LignesPanier { get; set; } = null!;
    public DbSet<Commande> Commandes { get; set; } = null!;
    public DbSet<LigneCommande> LignesCommande { get; set; } = null!;
    public DbSet<Facture> Factures { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Précision des montants (évite les warnings EF Core)
        modelBuilder.Entity<Produit>()
            .Property(p => p.Prix)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Commande>()
            .Property(c => c.MontantTotal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Facture>()
            .Property(f => f.MontantTotal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<LigneCommande>()
            .Property(lc => lc.PrixUnitaire)
            .HasPrecision(18, 2);

        // Empêcher les chemins de cascade multiples pour SQL Server
        modelBuilder.Entity<LigneCommande>()
            .HasOne(lc => lc.Produit)
            .WithMany(p => p.LignesCommande)
            .HasForeignKey(lc => lc.ProduitId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<LignePanier>()
            .HasOne(lp => lp.Produit)
            .WithMany(p => p.LignesPanier)
            .HasForeignKey(lp => lp.ProduitId)
            .OnDelete(DeleteBehavior.Restrict);

       
    }
}

