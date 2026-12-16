using FoodShoppingApp.Data;
using FoodShoppingApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodShoppingApp.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/Category/[action]/{id?}")]
public class CategoryController : Controller
{
    private readonly AppDbContext _context;

    public CategoryController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = await _context.Categories
            .Include(c => c.Products)
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View("~/Views/Admin/Category/Index.cshtml", categories);
    }

    [HttpGet]
    public IActionResult Create() => View("~/Views/Admin/Category/Create.cshtml");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category category)
    {
        category.Name = category.Name?.Trim() ?? string.Empty;

        if (await _context.Categories.AnyAsync(c => c.Name == category.Name))
            ModelState.AddModelError(nameof(category.Name), "This category already exists.");

        if (!ModelState.IsValid)
            return View("~/Views/Admin/Category/Create.cshtml", category);

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        return category is null ? NotFound() : View("~/Views/Admin/Category/Edit.cshtml", category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category input)
    {
        if (id != input.Id)
            return BadRequest();

        input.Name = input.Name?.Trim() ?? string.Empty;

        if (await _context.Categories.AnyAsync(c => c.Id != id && c.Name == input.Name))
            ModelState.AddModelError(nameof(input.Name), "This category already exists.");

        if (!ModelState.IsValid)
            return View("~/Views/Admin/Category/Edit.cshtml", input);

        var category = await _context.Categories.FindAsync(id);
        if (category is null)
            return NotFound();

        category.Name = input.Name;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.Categories.Include(c => c.Products)
            .AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);

        return category is null ? NotFound() : View("~/Views/Admin/Category/Delete.cshtml", category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category is null)
            return NotFound();

        if (await _context.Products.AnyAsync(p => p.CategoryId == id))
        {
            TempData["CategoryMessage"] = "Move or delete this category's products before deleting the category.";
            return RedirectToAction(nameof(Index));
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
