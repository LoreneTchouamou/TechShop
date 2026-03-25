namespace TechShop.Models;

public class PaymentViewModel
{
    public decimal MontantTotal { get; set; }
    public string Currency { get; set; } = "cad";
    public string PublishableKey { get; set; } = string.Empty;
}

