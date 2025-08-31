using System.ComponentModel.DataAnnotations;

namespace Models;

public class User
{
    public int Id { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
}

public class UserMetadata
{
    public decimal AllIncome { get; set; }
    public decimal AllExpense { get; set; }
    public decimal MonthIncome { get; set; }
    public decimal MonthExpense { get; set; }
    public decimal WeekIncome { get; set; }
    public decimal WeekExpense { get; set; }
    public required string StartDate { get; set; }
}

public class Login
{
    [Required]
    [EmailAddress]
    [MaxLength(100)]
    public required string Email { get; set; }

    [Required]
    [MinLength(6), MaxLength(100)]
    public required string Password { get; set; }
}