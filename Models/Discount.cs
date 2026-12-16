using System.ComponentModel.DataAnnotations;

namespace FoodShoppingApp.Models;

public class Discount
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Range(1, 100)]
    public int Percentage { get; set; }

    public bool IsActive { get; set; }
}
