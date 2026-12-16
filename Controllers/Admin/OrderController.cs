using FoodShoppingApp.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodShoppingApp.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/Order/[action]/{id?}")]
public class OrderController : Controller
{
    private static readonly string[] AllowedStatuses = { "Pending", "Processing", "Delivered", "Cancelled" };
    private readonly AppDbContext _context;

    public OrderController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var orders = await _context.Orders
            .Include(o => o.OrderItems).ThenInclude(item => item.Product)
            .Include(o => o.User)
            .AsNoTracking()
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        return View("~/Views/Admin/Order/Index.cshtml", orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _context.Orders
            .Include(o => o.User)
            .Include(o => o.OrderItems).ThenInclude(item => item.Product)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        return order is null ? NotFound() : View("~/Views/Admin/Order/Details.cshtml", order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        if (!AllowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            return BadRequest("Invalid order status.");

        var order = await _context.Orders.FindAsync(id);
        if (order is null)
            return NotFound();

        order.Status = AllowedStatuses.First(s => s.Equals(status, StringComparison.OrdinalIgnoreCase));
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }
}
