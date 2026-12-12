
using System.Globalization;
using DevExpenseTracker.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DevExpenseTracker.Controllers.Api;

[ApiController]
[Route("api/subscriptions")]
public class SubscriptionsApiController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;

    public SubscriptionsApiController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var items = await _context.Subscriptions.ToListAsync();
        var activeItems = items.Where(s => s.IsActive).ToList();

        var activeMonthlyTotal = activeItems.Sum(s => s.MonthlyCost);
        var budgetLimit = _configuration.GetValue<decimal>("BudgetSettings:MonthlyBudgetLimit", 150m);
        var thresholdPercent = _configuration.GetValue<decimal>("BudgetSettings:AlertThresholdPercent", 80m);
        var alertThresholdAmount = budgetLimit * (thresholdPercent / 100m);

        var byCategory = activeItems
            .GroupBy(s => s.Category)
            .Select(g => new
            {
                Category = g.Key,
                Count = g.Count(),
                MonthlyCost = g.Sum(s => s.MonthlyCost)
            })
            .OrderByDescending(x => x.MonthlyCost)
            .ToList();

        var status = budgetLimit > 0 && activeMonthlyTotal > budgetLimit
            ? "OverBudget"
            : budgetLimit > 0 && activeMonthlyTotal >= alertThresholdAmount
                ? "NearBudget"
                : "WithinBudget";

        return Ok(new
        {
            Currency = "USD",
            TotalSubscriptions = items.Count,
            ActiveSubscriptions = activeItems.Count,
            ActiveMonthlyTotal = activeMonthlyTotal,
            AnnualizedActiveSpend = activeMonthlyTotal * 12m,
            BudgetLimit = budgetLimit,
            RemainingBudget = budgetLimit - activeMonthlyTotal,
            AlertThresholdPercent = thresholdPercent,
            BudgetStatus = status,
            ByCategory = byCategory,
            GeneratedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        });
    }
}
