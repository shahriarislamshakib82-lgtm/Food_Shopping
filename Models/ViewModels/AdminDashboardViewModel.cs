using FoodShoppingApp.Models;

namespace FoodShoppingApp.Models.ViewModels;

public class AdminDashboardViewModel
{
    public int ProductCount { get; set; }
    public int CategoryCount { get; set; }
    public int OrderCount { get; set; }
    public int PendingOrderCount { get; set; }
    public decimal SalesTotal { get; set; }
    public List<Order> RecentOrders { get; set; } = new();
}
