using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechShop.Models;

namespace TechShop.Controllers;

public class AuthController : Controller
{
    private readonly TechShopContext _context;

    public AuthController(TechShopContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existing = await _context.Utilisateurs
            .FirstOrDefaultAsync(u => u.Email == model.Email);
        if (existing != null)
        {
            ModelState.AddModelError(string.Empty, "Cet email est déjà utilisé.");
            return View(model);
        }

        var user = new Utilisateur
        {
            Nom = model.Nom,
            Email = model.Email,
            MotDePasse = model.MotDePasse, 
            Role = model.Role,
            DateCreation = DateTime.UtcNow
        };

        _context.Utilisateurs.Add(user);
        await _context.SaveChangesAsync();

        HttpContext.Session.SetInt32(SessionKeys.UserId, user.UtilisateurId);
        HttpContext.Session.SetString(SessionKeys.UserRole, user.Role);
        HttpContext.Session.SetString(SessionKeys.UserName, user.Nom);

        return RedirectToAction(nameof(RedirectAfterLogin));
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _context.Utilisateurs
            .FirstOrDefaultAsync(u => u.Email == model.Email && u.MotDePasse == model.MotDePasse);

        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Email ou mot de passe incorrect.");
            return View(model);
        }

        HttpContext.Session.SetInt32(SessionKeys.UserId, user.UtilisateurId);
        HttpContext.Session.SetString(SessionKeys.UserRole, user.Role);
        HttpContext.Session.SetString(SessionKeys.UserName, user.Nom);

        return RedirectToAction(nameof(RedirectAfterLogin));
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult RedirectAfterLogin()
    {
        var role = HttpContext.Session.GetString(SessionKeys.UserRole);

        if (string.Equals(role, "Vendeur", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction("Index", "VendeurDashboard");
        }

        return RedirectToAction("Index", "Catalogue");
    }
}

