using System.Data;
using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WishListAPI.DTO;
using WishListAPI.Model;

namespace WishListAPI.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthControllers : ControllerBase
    {
        private readonly IDbConnection _db;
        private readonly IPasswordHasher<User> _passwordHasher;

        public AuthControllers(IDbConnection db, IPasswordHasher<User> passwordHasher)
        {
            _db = db;
            _passwordHasher = passwordHasher;
        }

        [HttpPost("register")]
        public async Task<ActionResult<UserResponse>> Register([FromBody] RegisterRequest request)
        {
            var count = await _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM TEAM_DEV.users WHERE email = :Email",
                new { request.Email });

            if (count > 0)
            {
                return Conflict(new { message = "Email sudah terdaftar." });
            }

            var id = Guid.NewGuid().ToString("N");
            var now = DateTime.UtcNow;
            var user = new User(
                id,
                request.FirstName,
                request.LastName,
                request.Email,
                string.Empty,
                now,
                now);

            var hash = _passwordHasher.HashPassword(user, request.Password);

            const string sql = """
                INSERT INTO TEAM_DEV.users
                    (id, first_name, last_name, email, password, create_at, update_at)
                VALUES
                    (:Id, :FirstName, :LastName, :Email, :Password, :CreateAt, :UpdateAt)
                """;

            await _db.ExecuteAsync(sql, new
            {
                Id = id,
                request.FirstName,
                request.LastName,
                request.Email,
                Password = hash,
                CreateAt = now,
                UpdateAt = now
            });

            var response = new UserResponse(id, request.FirstName, request.LastName, request.Email);
            return Created($"/api/users/{id}", response);
        }

        [HttpPost("login")]
        public async Task<ActionResult<UserResponse>> Login([FromBody] LoginRequest request)
        {
            const string sql = """
                SELECT
                    id AS "id",
                    first_name AS "firstName",
                    last_name AS "lastName",
                    email AS "Email",
                    password AS "password",
                    create_at AS "createAt",
                    update_at AS "updateAt"
                FROM TEAM_DEV.users
                WHERE email = :Email
                """;

            var user = await _db.QuerySingleOrDefaultAsync<User>(sql, new { request.Email });

            if (user is null)
            {
                return Unauthorized(new { message = "Email atau password salah." });
            }

            var result = _passwordHasher.VerifyHashedPassword(user, user.password, request.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new { message = "Email atau password salah." });
            }

            return Ok(new UserResponse(user.id, user.firstName, user.lastName, user.Email));
        }
    }
}
