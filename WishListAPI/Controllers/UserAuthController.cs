using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Oracle.ManagedDataAccess.Client;
using WishListAPI.DTO;
using WishListAPI.Model;

namespace WishListAPI.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class UserAuthController : ControllerBase
    {
        private readonly IDbConnection _db;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IConfiguration _configuration;
        private readonly ILogger<UserAuthController> _logger;

        public UserAuthController(
            IDbConnection db,
            IPasswordHasher<User> passwordHasher,
            IConfiguration configuration,
            ILogger<UserAuthController> logger)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("register")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UserResponse>> Register(
            [FromBody] RegisterRequest request,
            CancellationToken cancellationToken)
        {
            var firstName = request.FirstName.Trim();
            var lastName = request.LastName.Trim();
            var email = request.Email.Trim().ToLowerInvariant();

            var count = await _db.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(1) FROM TEAM_DEV.users WHERE LOWER(email) = :Email",
                new { Email = email },
                cancellationToken: cancellationToken));

            if (count > 0)
            {
                return Conflict(new { message = "Email sudah terdaftar." });
            }

            var id = Guid.NewGuid().ToString("N");
            var now = DateTime.UtcNow;
            var user = new User(
                id,
                firstName,
                lastName,
                email,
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

            try
            {
                await _db.ExecuteAsync(new CommandDefinition(sql, new
                {
                    user.Id,
                    user.FirstName,
                    user.LastName,
                    user.Email,
                    Password = hash,
                    user.CreateAt,
                    user.UpdateAt
                }, cancellationToken: cancellationToken));
            }
            catch (OracleException ex) when (ex.Number == 1)
            {
                return Conflict(new { message = "Email sudah terdaftar." });
            }

            _logger.LogInformation("User baru terdaftar: {UserId}", id);

            var response = new UserResponse(id, firstName, lastName, email);
            return Created("/api/me", response);
        }

        [HttpPost("login")]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<LoginResponse>> Login(
            [FromBody] LoginRequest request,
            CancellationToken cancellationToken)
        {
            const string sql = """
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

            var email = request.Email.Trim().ToLowerInvariant();
            var user = await _db.QuerySingleOrDefaultAsync<User>(new CommandDefinition(
                sql,
                new { Email = email },
                cancellationToken: cancellationToken));

            if (user is null)
            {
                return Unauthorized(new { message = "Email atau password salah." });
            }

            var result = _passwordHasher.VerifyHashedPassword(user, user.Password, request.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new { message = "Email atau password salah." });
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                var newHash = _passwordHasher.HashPassword(user, request.Password);
                await _db.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE TEAM_DEV.users
                    SET password = :Password, update_at = :UpdateAt
                    WHERE id = :Id
                    """,
                    new { Password = newHash, UpdateAt = DateTime.UtcNow, user.Id },
                    cancellationToken: cancellationToken));
            }

            return Ok(CreateLoginResponse(user));
        }

        private LoginResponse CreateLoginResponse(User user)
        {
            var key = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Konfigurasi 'Jwt:Key' tidak ditemukan.");
            var issuer = _configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException("Konfigurasi 'Jwt:Issuer' tidak ditemukan.");
            var audience = _configuration["Jwt:Audience"]
                ?? throw new InvalidOperationException("Konfigurasi 'Jwt:Audience' tidak ditemukan.");
            var expiresMinutes = _configuration.GetValue<int?>("Jwt:ExpiresMinutes") ?? 10;

            var now = DateTime.UtcNow;
            var expiresAt = now.AddMinutes(expiresMinutes);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(
                    JwtRegisteredClaimNames.Iat,
                    EpochTime.GetIntDate(now).ToString(),
                    ClaimValueTypes.Integer64)
            };

            var credentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: now,
                expires: expiresAt,
                signingCredentials: credentials);

            var jwt = new JwtSecurityTokenHandler().WriteToken(token);

            return new LoginResponse(
                jwt,
                expiresAt,
                new UserResponse(user.Id, user.FirstName, user.LastName, user.Email));
        }
    }
}
