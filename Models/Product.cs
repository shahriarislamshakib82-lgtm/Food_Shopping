
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FoodShoppingApp.Models;

public class Product
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public int? CategoryId { get; set; }

    [ValidateNever]
    public Category Category { get; set; } = null!;

    [Required, Range(typeof(decimal), "0.01", "99999999")]
    public decimal Price { get; set; }

    public string ImageUrl { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}
