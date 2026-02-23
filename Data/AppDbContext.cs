using System.IO;
using Microsoft.EntityFrameworkCore;

namespace ClipboardHistory.Data;

public class AppDbContext : DbContext
{
    public DbSet<ClipboardEntry> Entries { get; set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ClipboardHistory", "history.db");
        options.UseSqlite($"Data Source={dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClipboardEntry>()
            .HasIndex(e => e.CreatedAt);

        modelBuilder.Entity<ClipboardEntry>()
            .HasIndex(e => e.EntryType);

        modelBuilder.Entity<ClipboardEntry>()
            .Property(e => e.EntryType)
            .HasConversion<int>();
    }
}
