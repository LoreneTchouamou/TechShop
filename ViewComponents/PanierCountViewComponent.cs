using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechShop.Models;

namespace TechShop.ViewComponents;

public class PanierCountViewComponent : ViewComponent
{
    private readonly TechShopContext _context;

    public PanierCountViewComponent(TechShopContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (userId == null)
        {
            return View(0);
        }

        var count = await _context.Paniers
            .Where(p => p.UtilisateurId == userId.Value)
            .SelectMany(p => p.LignesPanier)
            .SumAsync(lp => lp.Quantite);

        return View(count);
    }
}
