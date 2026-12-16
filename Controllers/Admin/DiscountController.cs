using FoodShoppingApp.Data;
using FoodShoppingApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodShoppingApp.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/Discount/[action]/{id?}")]
public class DiscountController : Controller
{
    private readonly AppDbContext _context;

    public DiscountController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var discounts = await _context.Discounts.AsNoTracking()
            .OrderBy(d => d.Code).ToListAsync();
        return View("~/Views/Admin/Discount/Index.cshtml", discounts);
    }

    [HttpGet]
    public IActionResult Create() => View("~/Views/Admin/Discount/Create.cshtml");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Discount discount)
    {
        discount.Code = discount.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        if (await _context.Discounts.AnyAsync(d => d.Code == discount.Code))
            ModelState.AddModelError(nameof(discount.Code), "This discount code already exists.");

        if (!ModelState.IsValid)
            return View("~/Views/Admin/Discount/Create.cshtml", discount);

        _context.Discounts.Add(discount);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var discount = await _context.Discounts.FindAsync(id);
        return discount is null ? NotFound() : View("~/Views/Admin/Discount/Edit.cshtml", discount);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Discount input)
    {
        if (id != input.Id)
            return BadRequest();

        input.Code = input.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        if (await _context.Discounts.AnyAsync(d => d.Id != id && d.Code == input.Code))
            ModelState.AddModelError(nameof(input.Code), "This discount code already exists.");

        if (!ModelState.IsValid)
            return View("~/Views/Admin/Discount/Edit.cshtml", input);

        var discount = await _context.Discounts.FindAsync(id);
        if (discount is null)
            return NotFound();

        discount.Code = input.Code;
        discount.Percentage = input.Percentage;
        discount.IsActive = input.IsActive;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var discount = await _context.Discounts.FindAsync(id);
        if (discount is null)
            return NotFound();

        discount.IsActive = !discount.IsActive;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var discount = await _context.Discounts.FindAsync(id);
        if (discount is null)
            return NotFound();

        _context.Discounts.Remove(discount);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
