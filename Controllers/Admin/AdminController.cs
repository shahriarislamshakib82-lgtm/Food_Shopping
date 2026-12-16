using FoodShoppingApp.Data;
using FoodShoppingApp.Models;
using FoodShoppingApp.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodShoppingApp.Controllers.Admin;

[Route("Admin")]
public class AdminController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly AppDbContext _context;

    public AdminController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        RoleManager<IdentityRole> roleManager,
        AppDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _roleManager = roleManager;
        _context = context;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("Register")]
    public IActionResult Register() => View();

    // Only an already-authorized Admin can create another Admin.
    [Authorize(Roles = "Admin")]
    [HttpPost("Register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(AdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim();
        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await _userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            if (!await _roleManager.RoleExistsAsync("Admin"))
                await _roleManager.CreateAsync(new IdentityRole("Admin"));

            var roleResult = await _userManager.AddToRoleAsync(user, "Admin");
            if (roleResult.Succeeded)
            {
                return RedirectToAction(nameof(Dashboard));
            }

            await _userManager.DeleteAsync(user);
            foreach (var error in roleResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
        }
        else
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    [AllowAnonymous]
    [HttpGet("Login")]
    public IActionResult Login() => View();

    [AllowAnonymous]
    [HttpPost("Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null || !await _userManager.IsInRoleAsync(user, "Admin"))
        {
            ModelState.AddModelError(string.Empty, "Invalid admin credentials.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName!, model.Password, isPersistent: false, lockoutOnFailure: true);

        if (result.Succeeded)
            return RedirectToAction(nameof(Dashboard));

        ModelState.AddModelError(string.Empty,
            result.IsLockedOut ? "Admin account temporarily locked." : "Invalid admin credentials.");
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("Dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var model = new AdminDashboardViewModel
        {
            ProductCount = await _context.Products.CountAsync(),
            CategoryCount = await _context.Categories.CountAsync(),
            OrderCount = await _context.Orders.CountAsync(),
            PendingOrderCount = await _context.Orders.CountAsync(o => o.Status == "Pending"),
            SalesTotal = await _context.Orders.Where(o => o.Status != "Cancelled")
                .Select(o => (decimal?)o.TotalAmount).SumAsync() ?? 0m,
            RecentOrders = await _context.Orders.Include(o => o.User)
                .AsNoTracking().OrderByDescending(o => o.OrderDate).Take(6).ToListAsync()
        };

        return View(model);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("Logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}
