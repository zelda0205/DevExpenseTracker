using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DevExpenseTracker.Models;

public class Subscription
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string ServiceName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Category { get; set; } = "Hosting";

    [Range(0, 100000)]
    [Column(TypeName = "decimal(10,2)")]
    public decimal MonthlyCost { get; set; }

    public DateOnly NextBillingDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(1));

    public bool IsActive { get; set; } = true;
}
