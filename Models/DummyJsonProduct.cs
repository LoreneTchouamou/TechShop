using System.Text.Json.Serialization;

namespace TechShop.Models;

/// <summary>DTO pour la réponse de l'API Dummy JSON (https://dummyjson.com/products).</summary>
public class DummyJsonResponse
{
    [JsonPropertyName("products")]
    public List<DummyJsonProduct> Products { get; set; } = new();

    [JsonPropertyName("total")]
    public int Total { get; set; }
}

public class DummyJsonProduct
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = null!;

    [JsonPropertyName("description")]
    public string Description { get; set; } = null!;

    [JsonPropertyName("category")]
    public string Category { get; set; } = null!;

    [JsonPropertyName("price")]
    public decimal Price { get; set; }

    [JsonPropertyName("stock")]
    public int Stock { get; set; }

    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; set; }

    [JsonPropertyName("images")]
    public List<string>? Images { get; set; }
}
