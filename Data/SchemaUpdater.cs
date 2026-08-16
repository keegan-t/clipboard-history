using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClipboardHistory.Data;

/// <summary>Adds columns that EnsureCreated() misses on databases made before they existed.</summary>
internal static class SchemaUpdater
{
    // Written out in full rather than built from column names, so nothing is ever
    // interpolated into a SQL string.
    private static readonly string[] ColumnsAddedAfterInitialSchema =
    [
        "ALTER TABLE Entries ADD COLUMN ImageWidth INTEGER NOT NULL DEFAULT 0",
        "ALTER TABLE Entries ADD COLUMN ImageHeight INTEGER NOT NULL DEFAULT 0",
        "ALTER TABLE Entries ADD COLUMN IsPinned INTEGER NOT NULL DEFAULT 0",
        "ALTER TABLE Entries ADD COLUMN ImageHash TEXT"
    ];

    public static void Apply()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        foreach (var statement in ColumnsAddedAfterInitialSchema)
        {
            try
            {
                db.Database.ExecuteSqlRaw(statement);
            }
            catch (SqliteException)
            {
                // Already there. ALTER TABLE throws rather than doing nothing.
            }
        }
    }
}
