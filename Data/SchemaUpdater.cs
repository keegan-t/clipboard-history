using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClipboardHistory.Data;

/// <summary>Adds columns that EnsureCreated() misses on databases made before they existed.</summary>
internal static class SchemaUpdater
{
    private static readonly string[] ColumnsAddedAfterInitialSchema =
    [
        "ImageWidth INTEGER NOT NULL DEFAULT 0",
        "ImageHeight INTEGER NOT NULL DEFAULT 0",
        "IsPinned INTEGER NOT NULL DEFAULT 0",
        "ImageHash TEXT"
    ];

    public static void Apply()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        foreach (var column in ColumnsAddedAfterInitialSchema)
        {
            try
            {
                db.Database.ExecuteSqlRaw($"ALTER TABLE Entries ADD COLUMN {column}");
            }
            catch (SqliteException)
            {
                // Already there. ALTER TABLE throws rather than doing nothing.
            }
        }
    }
}
