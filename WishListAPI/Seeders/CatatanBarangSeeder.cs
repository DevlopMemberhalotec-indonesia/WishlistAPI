using System.Data;
using Dapper;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;

namespace WishListAPI.Seeders
{
    public static class CatatanBarangSeeder
    {
        public static async Task InitializeAsync(
            IDbConnection db,
            ILogger logger,
            string defaultUserId)
        {
            const string ddl = """
                CREATE TABLE TEAM_DEV.catatan_barang (
                    id               VARCHAR2(36) PRIMARY KEY,
                    user_id          VARCHAR2(36) NOT NULL,
                    nama_barang      VARCHAR2(255) NOT NULL,
                    link             VARCHAR2(1000),
                    harga_barang     NUMBER(15,2),
                    deskripsi_barang VARCHAR2(1000),
                    jumlah_barang    NUMBER(10) DEFAULT 1 NOT NULL,
                    status           VARCHAR2(20) DEFAULT 'BELUM' NOT NULL,
                    create_at        TIMESTAMP DEFAULT SYSTIMESTAMP NOT NULL,
                    update_at        TIMESTAMP DEFAULT SYSTIMESTAMP NOT NULL,
                    CONSTRAINT fk_catatan_user FOREIGN KEY (user_id)
                        REFERENCES TEAM_DEV.users(id)
                )
                """;

            await DatabaseSeeder.EnsureTableAsync(db, logger, "CATATAN_BARANG", ddl);
            await DatabaseSeeder.EnsureColumnAsync(
                db,
                logger,
                "CATATAN_BARANG",
                "STATUS",
                "ALTER TABLE TEAM_DEV.catatan_barang ADD (status VARCHAR2(20) DEFAULT 'BELUM' NOT NULL)");

            var userCount = await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM TEAM_DEV.users WHERE id = :UserId",
                new { UserId = defaultUserId });

            if (userCount == 0)
            {
                logger.LogInformation(
                    "User default {UserId} tidak ditemukan, seed catatan barang dilewati.",
                    defaultUserId);
                return;
            }

            var now = DateTime.UtcNow;
            var items = new[]
            {
                new
                {
                    Id = "CB001",
                    UserId = defaultUserId,
                    NamaBarang = "Laptop ASUS ROG",
                    Link = "https://example.com/laptop",
                    HargaBarang = 15000000m,
                    DeskripsiBarang = "Laptop untuk kuliah dan gaming",
                    JumlahBarang = 1,
                    Status = "BERJALAN",
                    CreateAt = now,
                    UpdateAt = now
                },
                new
                {
                    Id = "CB002",
                    UserId = defaultUserId,
                    NamaBarang = "Mouse Logitech MX Master 3S",
                    Link = "https://example.com/mouse",
                    HargaBarang = 1500000m,
                    DeskripsiBarang = "Mouse wireless untuk produktivitas",
                    JumlahBarang = 1,
                    Status = "BELUM",
                    CreateAt = now,
                    UpdateAt = now
                }
            };

            const string sql = """
                INSERT INTO TEAM_DEV.catatan_barang
                    (id, user_id, nama_barang, link, harga_barang, deskripsi_barang,
                     jumlah_barang, status, create_at, update_at)
                VALUES
                    (:Id, :UserId, :NamaBarang, :Link, :HargaBarang, :DeskripsiBarang,
                     :JumlahBarang, :Status, :CreateAt, :UpdateAt)
                """;

            foreach (var item in items)
            {
                var existingUserId = await db.ExecuteScalarAsync<string?>(
                    "SELECT user_id FROM TEAM_DEV.catatan_barang WHERE id = :Id",
                    new { item.Id });

                if (existingUserId is not null)
                {
                    if (!string.Equals(existingUserId, defaultUserId, StringComparison.Ordinal))
                    {
                        await db.ExecuteAsync(
                            """
                            UPDATE TEAM_DEV.catatan_barang
                            SET user_id = :UserId, update_at = :UpdateAt
                            WHERE id = :Id
                            """,
                            new { item.UserId, item.UpdateAt, item.Id });
                        logger.LogInformation(
                            "Catatan barang default {Id} dipindahkan ke user default.",
                            item.Id);
                    }

                    continue;
                }

                try
                {
                    await db.ExecuteAsync(sql, item);
                    logger.LogInformation("Catatan barang default {Id} berhasil dibuat.", item.Id);
                }
                catch (OracleException ex) when (ex.Number == 1)
                {
                    logger.LogInformation("Catatan barang default {Id} sudah ada.", item.Id);
                }
            }
        }
    }
}
