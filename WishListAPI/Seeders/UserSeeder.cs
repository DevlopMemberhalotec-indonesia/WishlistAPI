using System.Data;
using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using WishListAPI.Model;

namespace WishListAPI.Seeders
{
    public static class UserSeeder
    {
        public const string DefaultFirstName = "New";
        public const string DefaultLastName = "User";
        public const string DefaultEmail = "newuser@example.com";
        public const string DefaultPassword = "newuser123";

        public static async Task<string> InitializeAsync(
            IDbConnection db,
            ILogger logger,
            IPasswordHasher<User> passwordHasher)
        {
            const string ddl = """
                CREATE TABLE TEAM_DEV.users (
                    id          VARCHAR2(36) PRIMARY KEY,
                    first_name  VARCHAR2(100) NOT NULL,
                    last_name   VARCHAR2(100) NOT NULL,
                    email       VARCHAR2(255) NOT NULL UNIQUE,
                    password    VARCHAR2(255) NOT NULL,
                    create_at   TIMESTAMP DEFAULT SYSTIMESTAMP NOT NULL,
                    update_at   TIMESTAMP DEFAULT SYSTIMESTAMP NOT NULL
                )
                """;

            await DatabaseSeeder.EnsureTableAsync(db, logger, "USERS", ddl);

            const string selectSql = """
                SELECT
                    id AS "Id",
                    first_name AS "FirstName",
                    last_name AS "LastName",
                    email AS "Email",
                    password AS "Password",
                    create_at AS "CreateAt",
                    update_at AS "UpdateAt"
                FROM TEAM_DEV.users
                WHERE LOWER(email) = :Email
                """;

            var existing = await db.QuerySingleOrDefaultAsync<User>(
                selectSql,
                new { Email = DefaultEmail });

            if (existing is not null)
            {
                var verification = passwordHasher.VerifyHashedPassword(
                    existing,
                    existing.Password,
                    DefaultPassword);

                if (verification == PasswordVerificationResult.Failed)
                {
                    var newHash = passwordHasher.HashPassword(existing, DefaultPassword);
                    await db.ExecuteAsync(
                        """
                        UPDATE TEAM_DEV.users
                        SET password = :Password, update_at = :UpdateAt
                        WHERE id = :Id
                        """,
                        new { Password = newHash, UpdateAt = DateTime.UtcNow, existing.Id });
                    logger.LogInformation(
                        "Password user default {Email} disesuaikan dengan data seeder.",
                        DefaultEmail);
                }

                logger.LogInformation("User default {Email} sudah ada.", DefaultEmail);
                return existing.Id;
            }

            var now = DateTime.UtcNow;
            var id = Guid.NewGuid().ToString("N");
            var user = new User(
                id,
                DefaultFirstName,
                DefaultLastName,
                DefaultEmail,
                string.Empty,
                now,
                now);
            var hash = passwordHasher.HashPassword(user, DefaultPassword);

            const string sql = """
                INSERT INTO TEAM_DEV.users
                    (id, first_name, last_name, email, password, create_at, update_at)
                VALUES
                    (:Id, :FirstName, :LastName, :Email, :Password, :CreateAt, :UpdateAt)
                """;

            try
            {
                await db.ExecuteAsync(sql, new
                {
                    user.Id,
                    user.FirstName,
                    user.LastName,
                    user.Email,
                    Password = hash,
                    user.CreateAt,
                    user.UpdateAt
                });
                logger.LogInformation("User default {Email} berhasil dibuat.", DefaultEmail);
            }
            catch (OracleException ex) when (ex.Number == 1)
            {
                var existingId = await db.ExecuteScalarAsync<string?>(
                    "SELECT id FROM TEAM_DEV.users WHERE LOWER(email) = :Email",
                    new { Email = DefaultEmail });
                logger.LogInformation("User default {Email} sudah ada.", DefaultEmail);
                return existingId ?? id;
            }

            return id;
        }
    }
}
