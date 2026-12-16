using FoodShoppingApp.Data;
using FoodShoppingApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FoodShoppingApp.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/Product/[action]/{id?}")]
public class ProductController : Controller
{
    private const long MaxImageSize = 5 * 1024 * 1024;
    private static readonly Dictionary<string, string> AllowedImageTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
        ["image/gif"] = ".gif"
    };

    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public ProductController(AppDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    private async Task LoadCategoriesAsync(int? selectedId = null)
    {
        ViewBag.Categories = new SelectList(
            await _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            "Id", "Name", selectedId);
    }

    private string? ValidateImageUpload(IFormFile? image)
    {
        if (image is null || image.Length == 0)
            return null;

        if (image.Length > MaxImageSize)
        {
            ModelState.AddModelError("ImageFile", "Image size must be 5 MB or less.");
            return null;
        }

        if (!AllowedImageTypes.TryGetValue(image.ContentType, out var extension))
        {
            ModelState.AddModelError("ImageFile", "Please upload a JPG, PNG, WEBP or GIF image.");
            return null;
        }

        return extension;
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile image, string extension)
    {
        var header = new byte[12];
        await using var stream = image.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length));

        return extension switch
        {
            ".jpg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".webp" => read >= 12 && header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F' && header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P',
            ".gif" => read >= 6 && header[0] == (byte)'G' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'8' && (header[4] == (byte)'7' || header[4] == (byte)'9') && header[5] == (byte)'a',
            _ => false
        };
    }

    private async Task<string> SaveImageAsync(IFormFile image, string extension)
    {
        var folder = Path.Combine(_environment.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(folder, fileName);
        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write);
        await image.CopyToAsync(stream);
        return $"/uploads/products/{fileName}";
    }

    private bool ValidateImageUrl(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            return true;

        var value = imageUrl.Trim();
        var isLocalPath = value.StartsWith('/') && !value.StartsWith("//");
        var isWebUrl = Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                       (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        if (!isLocalPath && !isWebUrl)
            ModelState.AddModelError(nameof(Product.ImageUrl), "Use an https/http image URL or a site-relative path.");

        return isLocalPath || isWebUrl;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var products = await _context.Products.Include(p => p.Category)
            .AsNoTracking().OrderBy(p => p.Name).ToListAsync();
        return View("~/Views/Product/Index.cshtml", products);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadCategoriesAsync();
        return View("~/Views/Product/Create.cshtml");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product product, IFormFile? imageFile)
    {
        var extension = ValidateImageUpload(imageFile);
        if (imageFile is { Length: > 0 } && extension is not null &&
            !await HasValidImageSignatureAsync(imageFile, extension))
        {
            ModelState.AddModelError("ImageFile", "The selected file does not appear to be a valid image.");
        }
        ValidateImageUrl(product.ImageUrl);

        if (product.CategoryId is null ||
            !await _context.Categories.AnyAsync(c => c.Id == product.CategoryId.Value))
        {
            ModelState.AddModelError(nameof(product.CategoryId), "Please select a valid category.");
        }

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(product.CategoryId);
            return View("~/Views/Product/Create.cshtml", product);
        }

        product.Name = product.Name.Trim();
        if (imageFile is { Length: > 0 } && extension is not null)
            product.ImageUrl = await SaveImageAsync(imageFile, extension);
        else
            product.ImageUrl = product.ImageUrl?.Trim() ?? string.Empty;

        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        TempData["ProductMessage"] = "Your menu item has been added successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is null)
            return NotFound();

        await LoadCategoriesAsync(product.CategoryId);
        return View("~/Views/Product/Edit.cshtml", product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product input, IFormFile? imageFile)
    {
        if (id != input.Id)
            return BadRequest();

        var extension = ValidateImageUpload(imageFile);
        if (imageFile is { Length: > 0 } && extension is not null &&
            !await HasValidImageSignatureAsync(imageFile, extension))
        {
            ModelState.AddModelError("ImageFile", "The selected file does not appear to be a valid image.");
        }
        ValidateImageUrl(input.ImageUrl);

        if (input.CategoryId is null ||
            !await _context.Categories.AnyAsync(c => c.Id == input.CategoryId.Value))
        {
            ModelState.AddModelError(nameof(input.CategoryId), "Please select a valid category.");
        }

        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync(input.CategoryId);
            return View("~/Views/Product/Edit.cshtml", input);
        }

        var product = await _context.Products.FindAsync(id);
        if (product is null)
            return NotFound();

        product.Name = input.Name.Trim();
        product.CategoryId = input.CategoryId;
        product.Price = input.Price;
        product.Description = input.Description?.Trim() ?? string.Empty;

        if (imageFile is { Length: > 0 } && extension is not null)
            product.ImageUrl = await SaveImageAsync(imageFile, extension);
        else if (!string.IsNullOrWhiteSpace(input.ImageUrl))
            product.ImageUrl = input.ImageUrl.Trim();

        await _context.SaveChangesAsync();
        TempData["ProductMessage"] = "Your menu item has been updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _context.Products.Include(p => p.Category)
            .AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

        return product is null
            ? NotFound()
            : View("~/Views/Product/Delete.cshtml", product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is null)
            return NotFound();

        var hasOrderHistory = await _context.OrderItems.AnyAsync(item => item.ProductId == id);
        if (hasOrderHistory)
        {
            TempData["ProductMessage"] = "This product is part of an order history and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
        TempData["ProductMessage"] = "The menu item has been deleted.";
        return RedirectToAction(nameof(Index));
    }
}
