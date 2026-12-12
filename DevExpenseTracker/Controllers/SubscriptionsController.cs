using DevExpenseTracker.Data;
using DevExpenseTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;


namespace DevExpenseTracker.Controllers;

public class SubscriptionsController : Controller
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;

    public SubscriptionsController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public async Task<IActionResult> Index(string? category)
    {
        var allItems = await _context.Subscriptions
            .OrderBy(s => s.NextBillingDate)
            .ToListAsync();

        var filteredItems = string.IsNullOrWhiteSpace(category) || category == "All"
            ? allItems
            : allItems.Where(s => string.Equals(s.Category, category, StringComparison.OrdinalIgnoreCase)).ToList();

        var activeMonthlyTotal = allItems
            .Where(s => s.IsActive)
            .Sum(s => s.MonthlyCost);

        var budgetLimit = _configuration.GetValue<decimal>("BudgetSettings:MonthlyBudgetLimit", 150m);
        var thresholdPercent = _configuration.GetValue<decimal>("BudgetSettings:AlertThresholdPercent", 80m);
        var alertThresholdAmount = budgetLimit * (thresholdPercent / 100m);

        ViewBag.Categories = allItems
            .Select(s => s.Category)
            .Append("Hosting")
            .Append("AI/APIs")
            .Append("Domains")
            .Append("Tools")
            .Distinct()
            .OrderBy(c => c)
            .ToList();

        ViewBag.SelectedCategory = string.IsNullOrWhiteSpace(category) ? "All" : category;
        ViewBag.MonthlyTotal = activeMonthlyTotal;
        ViewBag.BudgetLimit = budgetLimit;
        ViewBag.ThresholdPercent = thresholdPercent;
        ViewBag.IsNearOrOverBudget = budgetLimit > 0 && activeMonthlyTotal >= alertThresholdAmount;
        ViewBag.IsOverBudget = budgetLimit > 0 && activeMonthlyTotal > budgetLimit;

        return View(filteredItems);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Subscription subscription)
    {
        if (!ModelState.IsValid)
        {
            return RedirectToAction(nameof(Index));
        }

        _context.Subscriptions.Add(subscription);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await _context.Subscriptions.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Subscription updated)
    {
        if (id != updated.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(updated);
        }

        var existing = await _context.Subscriptions.FindAsync(id);
        if (existing is null)
        {
            return NotFound();
        }

        existing.ServiceName = updated.ServiceName;
        existing.Category = updated.Category;
        existing.MonthlyCost = updated.MonthlyCost;
        existing.NextBillingDate = updated.NextBillingDate;
        existing.IsActive = updated.IsActive;

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.Subscriptions.FindAsync(id);
        if (item is not null)
        {
            _context.Subscriptions.Remove(item);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(string? category)
    {
        var query = _context.Subscriptions.AsQueryable();

        if (!string.IsNullOrWhiteSpace(category) && category != "All")
        {
            query = query.Where(s => s.Category == category);
        }

        var items = await query
            .OrderBy(s => s.NextBillingDate)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Id,ServiceName,Category,MonthlyCost,NextBillingDate,IsActive");

        foreach (var item in items)
        {
            sb.AppendLine(string.Join(",",
                item.Id,
                EscapeCsv(item.ServiceName),
                EscapeCsv(item.Category),
                item.MonthlyCost.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                item.NextBillingDate.ToString("yyyy-MM-dd"),
                item.IsActive ? "true" : "false"));
        }


        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", "subscriptions.csv");
    }

    private static string EscapeCsv(string value)
    {
        var safe = value.Replace("\"", "\"\"");
        return $"\"{safe}\"";
    }

}

