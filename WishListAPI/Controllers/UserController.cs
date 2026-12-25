using System.Data;
using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WishListAPI.DTO;

namespace WishListAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/me")]
    public class UserController : ControllerBase
    {
        private readonly IDbConnection _db;

        public UserController(IDbConnection db)
        {
            _db = db;
        }

        [HttpGet]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<UserResponse>> GetCurrentUser(CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new { message = "Token tidak memiliki identitas user." });
            }

            const string sql = """
                SELECT
                    id AS "Id",
                    first_name AS "FirstName",
                    last_name AS "LastName",
                    email AS "Email"
                FROM TEAM_DEV.users
                WHERE id = :Id
                """;

            var user = await _db.QuerySingleOrDefaultAsync<UserResponse>(new CommandDefinition(
                sql,
                new { Id = userId },
                cancellationToken: cancellationToken));

            if (user is null)
            {
                return NotFound(new { message = "User tidak ditemukan." });
            }

            return Ok(user);
        }
    }
}
