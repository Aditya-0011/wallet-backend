using System.ComponentModel.DataAnnotations;

namespace Models;

public enum CategoryType : short
{
    Income = 0,
    Expense = 1,
}

public class CategoryBase
{
    [Required]
    [MinLength(3), MaxLength(100)]
    public string? Name { get; set; }

    [Required]
    [MaxLength(10, ErrorMessage = "Icon must be 10 characters or less")]
    public string? Icon { get; set; }

    [Required]
    [EnumDataType(typeof(CategoryType), ErrorMessage = "Invalid category type")]
    public CategoryType Type { get; set; }
}

public class Category
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Icon { get; set; }
    public CategoryType Type { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CategoryCreate : CategoryBase
{ }

public class CategoryUpdate : CategoryBase
{
    [Required]
    public int Id { get; set; }
}

public class CategoryDelete
{
    [Required]
    public int Id { get; set; }
}