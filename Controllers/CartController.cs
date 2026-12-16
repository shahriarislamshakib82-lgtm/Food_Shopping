using FoodShoppingApp.Data;
using FoodShoppingApp.Helpers;
using FoodShoppingApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodShoppingApp.Controllers;

public class CartController : Controller
{
    private const int MaxQuantityPerProduct = 99;
    private readonly AppDbContext _context;

    public CartController(AppDbContext context) => _context = context;

    private List<CartItem> GetCart() =>
        HttpContext.Session.GetObject<List<CartItem>>("Cart") ?? new List<CartItem>();

    private void SaveCart(List<CartItem> cart) =>
        HttpContext.Session.SetObject("Cart", cart);

    public IActionResult Index() => View(GetCart());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
    {
        if (quantity < 1 || quantity > MaxQuantityPerProduct)
        {
            TempData["CartMessage"] = "Quantity must be between 1 and 99.";
            return RedirectToAction("Index", "Shop");
        }

        var product = await _context.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
            return NotFound();

        var cart = GetCart();
        var item = cart.FirstOrDefault(c => c.Product.Id == productId);

        if (item is null)
        {
            cart.Add(new CartItem { Product = product, Quantity = quantity });
        }
        else
        {
            if (item.Quantity + quantity > MaxQuantityPerProduct)
            {
                TempData["CartMessage"] = "Maximum quantity per product is 99.";
                return RedirectToAction(nameof(Index));
            }

            item.Product = product;
            item.Quantity += quantity;
        }

        SaveCart(cart);
        TempData["CartMessage"] = "Product added to your cart.";
        return RedirectToAction(nameof(Index));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
    {
        if (quantity < 1 || quantity > MaxQuantityPerProduct)
        {
            TempData["CartMessage"] = "Quantity must be between 1 and 99.";
            return RedirectToAction(nameof(Index));
        }

        var product = await _context.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null)
            return NotFound();

        var cart = GetCart();
        var item = cart.FirstOrDefault(c => c.Product.Id == productId);
        if (item is null)
            return RedirectToAction(nameof(Index));

        item.Product = product;
        item.Quantity = quantity;
        SaveCart(cart);
        TempData["CartMessage"] = "Cart updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        var cart = GetCart();
        cart.RemoveAll(c => c.Product.Id == id);
        SaveCart(cart);
        return RedirectToAction(nameof(Index));
    }
}
