using FoodShoppingApp.Data;
using FoodShoppingApp.Helpers;
using FoodShoppingApp.Models;
using FoodShoppingApp.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodShoppingApp.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public CheckoutController(AppDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private async Task<List<CartItem>?> GetCurrentCartAsync()
    {
        var savedCart = HttpContext.Session.GetObject<List<CartItem>>("Cart");
        if (savedCart is null || savedCart.Count == 0)
            return new List<CartItem>();

        if (savedCart.Any(x => x.Quantity < 1 || x.Quantity > 99 || x.Product is null))
            return null;

        var ids = savedCart.Select(x => x.Product.Id).Distinct().ToList();
        var products = await _context.Products
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        if (products.Count != ids.Count)
            return null;

        return savedCart.Select(item => new CartItem
        {
            Product = products[item.Product.Id],
            Quantity = item.Quantity
        }).ToList();
    }

    private async Task<CheckoutViewModel?> BuildCheckoutModelAsync(string? discountCode)
    {
        var cart = await GetCurrentCartAsync();
        if (cart is null || cart.Count == 0)
            return null;

        var subtotal = cart.Sum(item => item.Product.Price * item.Quantity);
        var normalizedCode = discountCode?.Trim().ToUpperInvariant();
        Discount? discount = null;

        if (!string.IsNullOrWhiteSpace(normalizedCode))
        {
            discount = await _context.Discounts.AsNoTracking()
                .FirstOrDefaultAsync(d => d.IsActive && d.Code == normalizedCode);
        }

        var discountAmount = discount is null
            ? 0m
            : Math.Round(subtotal * discount.Percentage / 100m, 2, MidpointRounding.AwayFromZero);

        return new CheckoutViewModel
        {
            CartItems = cart,
            SubTotal = subtotal,
            DiscountCode = discount is null ? null : normalizedCode,
            DiscountAmount = discountAmount,
            FinalTotal = Math.Max(0m, subtotal - discountAmount),
            PaymentMethod = "Cash On Delivery"
        };
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await BuildCheckoutModelAsync(null);
        return model is null ? RedirectToAction("Index", "Cart") : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyDiscount(CheckoutViewModel input)
    {
        var model = await BuildCheckoutModelAsync(input.DiscountCode);
        if (model is null)
            return RedirectToAction("Index", "Cart");

        if (!string.IsNullOrWhiteSpace(input.DiscountCode) && model.DiscountAmount == 0)
            ViewBag.DiscountMessage = "This discount code is invalid or inactive.";

        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel input)
    {
        // Recalculate prices and discount on the server; never trust totals posted by the browser.
        var model = await BuildCheckoutModelAsync(input.DiscountCode);
        if (model is null)
            return RedirectToAction("Index", "Cart");

        if (!string.IsNullOrWhiteSpace(input.DiscountCode) && model.DiscountAmount == 0)
        {
            ViewBag.DiscountMessage = "This discount code is invalid or inactive.";
            return View("Index", model);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var order = new Order
        {
            UserId = user.Id,
            OrderDate = DateTime.UtcNow,
            Status = "Pending",
            PaymentMethod = "Cash On Delivery",
            DiscountCode = model.DiscountCode ?? string.Empty,
            DiscountAmount = model.DiscountAmount,
            TotalAmount = model.FinalTotal,
            OrderItems = model.CartItems.Select(item => new OrderItem
            {
                ProductId = item.Product.Id,
                Quantity = item.Quantity,
                Price = item.Product.Price
            }).ToList()
        };

        await using var transaction = await _context.Database.BeginTransactionAsync();
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        HttpContext.Session.Remove("Cart");
        return RedirectToAction(nameof(Invoice), new { id = order.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Invoice(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var order = await _context.Orders
            .Include(o => o.OrderItems)
            .ThenInclude(item => item.Product)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == user.Id);

        return order is null ? NotFound() : View(order);
    }

    [HttpGet]
    public async Task<IActionResult> MyOrders()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var orders = await _context.Orders
            .Where(o => o.UserId == user.Id)
            .OrderByDescending(o => o.OrderDate)
            .AsNoTracking()
            .ToListAsync();

        return View(orders);
    }
}
