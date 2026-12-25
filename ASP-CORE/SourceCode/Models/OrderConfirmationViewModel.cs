namespace _89244020117_DaoNgocHoangYen.Models;

public class OrderConfirmationViewModel
{
    public string CustomerName { get; set; }

    public int OrderId { get; set; }

    public decimal Total { get; set; }

    public string Email { get; set; }

    public bool EmailSent { get; set; }
}
