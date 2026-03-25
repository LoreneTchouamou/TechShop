using Microsoft.EntityFrameworkCore;
using TechShop.Models;

namespace TechShop.Data;

public static class SeedData
{
    public static async Task EnsureSeededAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TechShopContext>();

        await context.Database.MigrateAsync();

        if (!await context.Categories.AnyAsync())
        {
            context.Categories.AddRange(
                new Categorie { Nom = "Ordinateurs portables" },
                new Categorie { Nom = "Ordinateurs de bureau" },
                new Categorie { Nom = "Mini-PC" },
                new Categorie { Nom = "Tablettes" },
                new Categorie { Nom = "Smartphones" },
                new Categorie { Nom = "Divers" }
            );
            await context.SaveChangesAsync();
        }
        else
        {
            if (!await context.Categories.AnyAsync(c => c.Nom == "Smartphones"))
            {
                context.Categories.Add(new Categorie { Nom = "Smartphones" });
                await context.SaveChangesAsync();
            }
            if (!await context.Categories.AnyAsync(c => c.Nom == "Divers"))
            {
                context.Categories.Add(new Categorie { Nom = "Divers" });
                await context.SaveChangesAsync();
            }
        }

        if (!await context.Utilisateurs.AnyAsync())
        {
            // Utilisateurs de test (simplifié, mot de passe en clair)
            context.Utilisateurs.AddRange(
                new Utilisateur
                {
                    Nom = "Client Test",
                    Email = "client@techshop.test",
                    MotDePasse = "1234",
                    Role = "Client",
                    DateCreation = DateTime.UtcNow
                },
                new Utilisateur
                {
                    Nom = "Vendeur Test",
                    Email = "vendeur@techshop.test",
                    MotDePasse = "1234",
                    Role = "Vendeur",
                    DateCreation = DateTime.UtcNow
                }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Produits.AnyAsync())
        {
            var vendeurId = await context.Utilisateurs
                .Where(u => u.Role == "Vendeur")
                .Select(u => u.UtilisateurId)
                .FirstAsync();

            var categories = await context.Categories.ToListAsync();
            int catLaptop = categories.First(c => c.Nom == "Ordinateurs portables").CategorieId;
            int catDesktop = categories.First(c => c.Nom == "Ordinateurs de bureau").CategorieId;
            int catMiniPc = categories.First(c => c.Nom == "Mini-PC").CategorieId;
            int catTablet = categories.First(c => c.Nom == "Tablettes").CategorieId;

            context.Produits.AddRange(
                new Produit
                {
                    Titre = "Laptop Pro 14",
                    Description = "Ordinateur portable performant pour travail et études.",
                    Prix = 1299.99m,
                    ImageUrl = "https://via.placeholder.com/600x400?text=Laptop+Pro+14",
                    QuantiteStock = 15,
                    CategorieId = catLaptop,
                    VendeurId = vendeurId
                },
                new Produit
                {
                    Titre = "Laptop Air 13",
                    Description = "Léger, autonomie élevée, idéal mobilité.",
                    Prix = 999.99m,
                    ImageUrl = "https://via.placeholder.com/600x400?text=Laptop+Air+13",
                    QuantiteStock = 20,
                    CategorieId = catLaptop,
                    VendeurId = vendeurId
                },
                new Produit
                {
                    Titre = "PC Bureau Gamer",
                    Description = "Tour gaming avec GPU dédié.",
                    Prix = 1599.00m,
                    ImageUrl = "https://via.placeholder.com/600x400?text=PC+Bureau+Gamer",
                    QuantiteStock = 8,
                    CategorieId = catDesktop,
                    VendeurId = vendeurId
                },
                new Produit
                {
                    Titre = "PC Bureau Compact",
                    Description = "Bureau silencieux pour bureautique.",
                    Prix = 699.00m,
                    ImageUrl = "https://via.placeholder.com/600x400?text=PC+Bureau+Compact",
                    QuantiteStock = 12,
                    CategorieId = catDesktop,
                    VendeurId = vendeurId
                },
                new Produit
                {
                    Titre = "Mini-PC i5",
                    Description = "Format mini, parfait pour espace réduit.",
                    Prix = 549.99m,
                    ImageUrl = "https://via.placeholder.com/600x400?text=Mini-PC+i5",
                    QuantiteStock = 10,
                    CategorieId = catMiniPc,
                    VendeurId = vendeurId
                },
                new Produit
                {
                    Titre = "Tablette 11\"",
                    Description = "Tablette polyvalente pour médias et notes.",
                    Prix = 429.99m,
                    ImageUrl = "https://via.placeholder.com/600x400?text=Tablette+11",
                    QuantiteStock = 25,
                    CategorieId = catTablet,
                    VendeurId = vendeurId
                }
            );

            await context.SaveChangesAsync();
        }
    }
}

