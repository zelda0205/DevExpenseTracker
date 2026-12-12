using DevExpenseTracker.Models;
using Microsoft.EntityFrameworkCore;

namespace DevExpenseTracker.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Subscription> Subscriptions => Set<Subscription>();
}
