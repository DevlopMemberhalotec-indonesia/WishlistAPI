using System.Data;
using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WishListAPI.Model;

namespace WishListAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/catatan-barang")]
    public class CatatanBarangController : ControllerBase
    {
        private readonly IDbConnection _db;

        public CatatanBarangController(IDbConnection db)
        {
            _db = db;
        }

        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<CatatanBarang>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<IEnumerable<CatatanBarang>>> GetCatatanBarang(
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new { message = "Token tidak memiliki identitas user." });
            }

            const string sql = """
            SELECT
                id AS "id",
                user_id AS "userId",
                nama_barang AS "namaBarang",
                link AS "Link",
                harga_barang AS "hargaBarang",
                deskripsi_barang AS "deskripsiBarang",
                jumlah_barang AS "jumlahBarang",
                create_at AS "createAt",
                update_at AS "updateAt"
            FROM TEAM_DEV.catatan_barang
            WHERE user_id = :UserId
            ORDER BY create_at DESC
            """;

            var items = await _db.QueryAsync<CatatanBarang>(new CommandDefinition(
                sql,
                new { UserId = userId },
                cancellationToken: cancellationToken));

            return Ok(items);
        }
    }
}
