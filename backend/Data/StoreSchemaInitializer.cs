using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Api.Data;

public static class StoreSchemaInitializer
{
    public static async Task EnsureSellerSchemaAsync(StoreDbContext db)
    {
        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = db.Database.GetDbConnection();
            await EnsureColumnAsync(connection, "Users", "Name", "VARCHAR(120) NOT NULL DEFAULT ''");
            await EnsureColumnAsync(connection, "Products", "SellerId", "INT NULL");
            await EnsureColumnAsync(connection, "Products", "IsActive", "BOOLEAN NOT NULL DEFAULT TRUE");
            await EnsureColumnAsync(connection, "OrderItems", "Status", "VARCHAR(32) NOT NULL DEFAULT 'AwaitingPayment'");
            await EnsureIndexAsync(connection, "Products", "IX_Products_SellerId", "SellerId");
            await EnsureSellerForeignKeyAsync(connection);

            await using var backfill = connection.CreateCommand();
            backfill.CommandText = """
                UPDATE OrderItems AS orderItem
                INNER JOIN Orders AS storeOrder ON storeOrder.Id = orderItem.OrderId
                SET orderItem.Status = CASE
                    WHEN storeOrder.Status = 'Cancelled' THEN 'Cancelled'
                    WHEN storeOrder.Status = 'Delivered' THEN 'Delivered'
                    WHEN storeOrder.Status = 'Shipped' THEN 'OutForDelivery'
                    ELSE 'Packing'
                END
                WHERE orderItem.Status = 'AwaitingPayment'
                  AND storeOrder.Status <> 'AwaitingPayment'
                """;
            await backfill.ExecuteNonQueryAsync();

            await using var backfillNames = connection.CreateCommand();
            backfillNames.CommandText = """
                UPDATE Users
                SET Name = SUBSTRING_INDEX(Email, '@', 1)
                WHERE Name = ''
                """;
            await backfillNames.ExecuteNonQueryAsync();
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task EnsureColumnAsync(
        DbConnection connection,
        string table,
        string column,
        string definition)
    {
        await using var check = connection.CreateCommand();
        check.CommandText = """
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @table
              AND COLUMN_NAME = @column
            """;
        AddParameter(check, "@table", table);
        AddParameter(check, "@column", column);
        if (Convert.ToInt32(await check.ExecuteScalarAsync()) != 0)
        {
            return;
        }

        await using var alter = connection.CreateCommand();
        alter.CommandText = $"ALTER TABLE `{table}` ADD COLUMN `{column}` {definition}";
        await alter.ExecuteNonQueryAsync();
    }

    private static async Task EnsureIndexAsync(
        DbConnection connection,
        string table,
        string index,
        string column)
    {
        await using var check = connection.CreateCommand();
        check.CommandText = """
            SELECT COUNT(*)
            FROM information_schema.STATISTICS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @table
              AND INDEX_NAME = @index
            """;
        AddParameter(check, "@table", table);
        AddParameter(check, "@index", index);
        if (Convert.ToInt32(await check.ExecuteScalarAsync()) != 0)
        {
            return;
        }

        await using var create = connection.CreateCommand();
        create.CommandText = $"CREATE INDEX `{index}` ON `{table}` (`{column}`)";
        await create.ExecuteNonQueryAsync();
    }

    private static async Task EnsureSellerForeignKeyAsync(DbConnection connection)
    {
        const string constraintName = "FK_Products_Users_SellerId";
        await using var check = connection.CreateCommand();
        check.CommandText = """
            SELECT COUNT(*)
            FROM information_schema.TABLE_CONSTRAINTS
            WHERE CONSTRAINT_SCHEMA = DATABASE()
              AND TABLE_NAME = 'Products'
              AND CONSTRAINT_NAME = @constraint
            """;
        AddParameter(check, "@constraint", constraintName);
        if (Convert.ToInt32(await check.ExecuteScalarAsync()) != 0)
        {
            return;
        }

        await using var alter = connection.CreateCommand();
        alter.CommandText = $"""
            ALTER TABLE `Products`
            ADD CONSTRAINT `{constraintName}`
            FOREIGN KEY (`SellerId`) REFERENCES `Users` (`Id`) ON DELETE SET NULL
            """;
        await alter.ExecuteNonQueryAsync();
    }

    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
