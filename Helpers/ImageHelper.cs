namespace TechShop.Helpers;

public static class ImageHelper
{
    /// <summary>URL par défaut si aucun fichier n'est fourni (placeholder ou Dummy JSON).</summary>
    public const string DefaultProductImage = "https://via.placeholder.com/400x300?text=TechShop";

    public static string GetProductImageUrl(string? imageUrl)
    {
        return string.IsNullOrWhiteSpace(imageUrl) ? DefaultProductImage : imageUrl;
    }
}
