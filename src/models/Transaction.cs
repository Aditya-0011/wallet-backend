using System.ComponentModel.DataAnnotations;

namespace Models;

public class TransactionBase
{
    [Required]
    public int CategoryId { get; set; }

    [Required]
    [MinLength(3), MaxLength(255)]
    public string? Description { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero.")]
    public decimal Amount { get; set; }

    [DataType(DataType.DateTime, ErrorMessage = "Invalid date format.")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class Transaction
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? CategoryIcon { get; set; }
    public CategoryType Type { get; set; }
    public string? Description { get; set; }
    public decimal Amount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class TransactionCreate : TransactionBase
{ }

public class TransactionUpdate : TransactionBase
{
    [Required]
    public int Id { get; set; }
}

public class TransactionDelete
{
    [Required]
    public int Id { get; set; }
}

public class GetTransaction
{
    [Range(1, int.MaxValue, ErrorMessage = "Limit must be greater than 0")]
    public int Limit { get; set; } = 15;

    [Range(1, int.MaxValue, ErrorMessage = "Page must be greater than 0")]
    public int Page { get; set; } = 1;
    public CategoryType? Type { get; set; }
    public int? CategoryId { get; set; }

    [DataType(DataType.DateTime, ErrorMessage = "Invalid date format.")]
    public DateTime? StartDate { get; set; } = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

    [DataType(DataType.DateTime, ErrorMessage = "Invalid date format.")]
    public DateTime? EndDate { get; set; } = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
}

public class ExportTransactions
{
    [Required]
    [DataType(DataType.DateTime, ErrorMessage = "Invalid date format.")]
    public DateTime StartDate { get; set; } = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

    [Required]
    [DataType(DataType.DateTime, ErrorMessage = "Invalid date format.")]
    public DateTime EndDate { get; set; } = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
}