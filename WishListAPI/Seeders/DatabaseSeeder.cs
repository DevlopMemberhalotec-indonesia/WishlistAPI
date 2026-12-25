using System.Data;
using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using WishListAPI.Model;

namespace WishListAPI.Seeders
{
    public static class DatabaseSeeder
    {
        public static async Task InitializeAsync(
            IDbConnection db,
            ILogger logger,
            IPasswordHasher<User> passwordHasher)
        {
            var defaultUserId = await UserSeeder.InitializeAsync(db, logger, passwordHasher);
            await CatatanBarangSeeder.InitializeAsync(db, logger, defaultUserId);
        }

        internal static async Task EnsureTableAsync(
            IDbConnection db,
            ILogger logger,
            string tableName,
            string ddl)
        {
            var count = await db.ExecuteScalarAsync<int>(
                """
                SELECT COUNT(1)
                FROM all_tables
                WHERE owner = 'TEAM_DEV' AND table_name = :TableName
                """,
                new { TableName = tableName });

            if (count > 0)
            {
                logger.LogInformation("Tabel {TableName} sudah ada.", tableName);
                return;
            }

            try
            {
                await db.ExecuteAsync(ddl);
                logger.LogInformation("Tabel {TableName} berhasil dibuat.", tableName);
            }
            catch (OracleException ex) when (ex.Number == 955)
            {
                logger.LogInformation("Tabel {TableName} sudah ada.", tableName);
            }
        }
    }
}
