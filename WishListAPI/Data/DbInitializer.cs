using System.Data;
using Dapper;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;

namespace WishListAPI.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(IDbConnection db, ILogger logger)
        {
            await EnsureTableAsync(
                db,
                logger,
                "USERS",
                """
                CREATE TABLE TEAM_DEV.users (
                    id          VARCHAR2(36) PRIMARY KEY,
                    first_name  VARCHAR2(100) NOT NULL,
                    last_name   VARCHAR2(100) NOT NULL,
                    email       VARCHAR2(255) NOT NULL UNIQUE,
                    password    VARCHAR2(255) NOT NULL,
                    create_at   TIMESTAMP DEFAULT SYSTIMESTAMP NOT NULL,
                    update_at   TIMESTAMP DEFAULT SYSTIMESTAMP NOT NULL
                )
                """);

            await EnsureTableAsync(
                db,
                logger,
                "CATATAN_BARANG",
                """
                CREATE TABLE TEAM_DEV.catatan_barang (
                    id               VARCHAR2(36) PRIMARY KEY,
                    user_id          VARCHAR2(36) NOT NULL,
                    nama_barang      VARCHAR2(255) NOT NULL,
                    link             VARCHAR2(1000),
                    harga_barang     NUMBER(15,2),
                    deskripsi_barang VARCHAR2(1000),
                    jumlah_barang    NUMBER(10) DEFAULT 1 NOT NULL,
                    create_at        TIMESTAMP DEFAULT SYSTIMESTAMP NOT NULL,
                    update_at        TIMESTAMP DEFAULT SYSTIMESTAMP NOT NULL,
                    CONSTRAINT fk_catatan_user FOREIGN KEY (user_id)
                        REFERENCES TEAM_DEV.users(id)
                )
                """);
        }

        private static async Task EnsureTableAsync(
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