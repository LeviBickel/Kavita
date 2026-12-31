using System;
using System.Threading.Tasks;
using Kavita.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kavita.Server.ManualMigrations.v0._9._2;

/// <summary>
/// The ManagedImageStore EF migration was ported from upstream with a model snapshot that predated the fork's
/// AppUserCollection.SmartFilterId column. Because that migration adds a FK on AppUserCollection, SQLite rebuilt
/// the table using that stale snapshot and silently dropped SmartFilterId (and its index/FK) on any install that
/// already had Smart Collections. This restores the column so Search and Smart Collections work again.
/// </summary>
public class ManualMigrateAppUserCollectionSmartFilterIdBackfill : ManualMigration
{
    protected override string MigrationName => nameof(ManualMigrateAppUserCollectionSmartFilterIdBackfill);

    protected override async Task ExecuteAsync(DataContext context, ILogger logger)
    {
        if (await ColumnExistsAsync(context))
        {
            logger.LogDebug("AppUserCollection.SmartFilterId already exists, skipping backfill");
            return;
        }

        logger.LogInformation("AppUserCollection is missing SmartFilterId, re-adding it");
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE \"AppUserCollection\" ADD COLUMN \"SmartFilterId\" INTEGER NULL");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS \"IX_AppUserCollection_SmartFilterId\" ON \"AppUserCollection\" (\"SmartFilterId\")");
    }

    private static async Task<bool> ColumnExistsAsync(DataContext context)
    {
        var connection = context.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM pragma_table_info('AppUserCollection') WHERE name = 'SmartFilterId'";

        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result) > 0;
    }
}
