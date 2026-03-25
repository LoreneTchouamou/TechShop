using System.ComponentModel.DataAnnotations;

namespace TechShop.Models;

public class UtilisateurEditViewModel
{
    public int UtilisateurId { get; set; }

    [Required(ErrorMessage = "Le nom est requis")]
    [Display(Name = "Nom")]
    public string Nom { get; set; } = null!;

    [Required(ErrorMessage = "L'email est requis")]
    [EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Le rôle est requis")]
    [Display(Name = "Rôle")]
    public string Role { get; set; } = null!;
}
