using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.API.Data;

internal static class LocalDatabase
{
    // Only the local development database is eligible for this one-time rename.
    public static async Task PrepareAsync(MarketplaceContext db, bool importLegacy)
    {
        var settings = new SqlConnectionStringBuilder(db.Database.GetConnectionString())
        {
            InitialCatalog = "master", Pooling = false
        };
        if (settings.DataSource != @"localhost\SQLEXPRESS" ||
            db.Database.GetDbConnection().Database != "WONGG") return;

        await using var master = new SqlConnection(settings.ConnectionString);
        await master.OpenAsync();
        await using var command = master.CreateCommand();
        command.CommandText = """
            SELECT CASE WHEN DB_ID(N'ZZZDB') IS NULL THEN 0 ELSE 1 END +
                   CASE WHEN DB_ID(N'WONGG') IS NULL THEN 0 ELSE 2 END
            """;
        int state = (int)(await command.ExecuteScalarAsync())!;
        if (!importLegacy) state &= 2;
        if (state == 0) return;
        if (state == 3)
            throw new InvalidOperationException("Найдены обе базы ZZZDB и WONGG. Автоматическая замена отключена.");
        settings.InitialCatalog = state == 1 ? "ZZZDB" : "WONGG";
        await VerifyAsync(settings.ConnectionString, db);
        if (state != 1) return;

        // A busy database stays intact. Never force other sessions to disconnect.
        command.CommandText = """
            SET LOCK_TIMEOUT 5000;
            ALTER DATABASE [ZZZDB] MODIFY NAME = [WONGG];
            """;
        await command.ExecuteNonQueryAsync();
        Console.WriteLine("База ZZZDB переименована в WONGG.");
    }

    private static async Task VerifyAsync(string connectionString, MarketplaceContext db)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT CASE WHEN i.is_primary_key = 1 THEN 'PK:' ELSE 'U:' END +
                   t.name + ':' + STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal)
            FROM sys.tables t
            JOIN sys.indexes i ON i.object_id=t.object_id
            JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
            JOIN sys.columns c ON c.object_id=t.object_id AND c.column_id=ic.column_id
            WHERE t.schema_id=SCHEMA_ID('dbo') AND i.is_unique=1 AND i.is_disabled=0
              AND ic.key_ordinal>0 AND i.has_filter=0
            GROUP BY t.name, i.index_id, i.is_primary_key
            UNION ALL
            SELECT 'FK:' + OBJECT_NAME(k.parent_object_id) + ':' +
                   COL_NAME(k.parent_object_id,k.parent_column_id) + '>' +
                   OBJECT_NAME(k.referenced_object_id) + ':' +
                   COL_NAME(k.referenced_object_id,k.referenced_column_id)
            FROM sys.foreign_key_columns k
            JOIN sys.foreign_keys f ON f.object_id=k.constraint_object_id
            WHERE f.is_disabled=0 AND f.is_not_trusted=0 AND f.schema_id=SCHEMA_ID('dbo')
            """;
        var actual = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) actual.Add(reader.GetString(0));

        void Require(string key)
        {
            if (!actual.Contains(key))
                throw new InvalidOperationException($"Структура базы {connection.Database} отличается от модели WONGG. Не найден ключ {key}.");
        }
        foreach (var table in db.Model.GetEntityTypes())
        {
            var name = table.GetTableName();
            Require($"PK:{name}:" + string.Join(",", table.FindPrimaryKey()!.Properties.Select(p => p.Name)));
            foreach (var index in table.GetIndexes().Where(i => i.IsUnique))
                Require($"U:{name}:" + string.Join(",", index.Properties.Select(p => p.Name)));
            foreach (var fk in table.GetForeignKeys())
                Require($"FK:{name}:{fk.Properties.Single().Name}>{fk.PrincipalEntityType.GetTableName()}:{fk.PrincipalKey.Properties.Single().Name}");
        }
        Console.WriteLine($"Проверены ключи и связи базы {connection.Database}.");
    }
}
