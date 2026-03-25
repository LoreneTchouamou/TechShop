using System.ComponentModel.DataAnnotations;

namespace TechShop.Models;

public class RegisterViewModel
{
    [Required]
    public string Nom { get; set; } = null!;

    [Required, EmailAddress]
    public string Email { get; set; } = null!;

    [Required, DataType(DataType.Password)]
    public string MotDePasse { get; set; } = null!;

    [Required]
    public string Role { get; set; } = null!; // "Client" ou "Vendeur"
}

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = null!;

    [Required, DataType(DataType.Password)]
    public string MotDePasse { get; set; } = null!;
}

