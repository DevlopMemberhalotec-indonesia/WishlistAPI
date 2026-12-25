using System.Data;
using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WishListAPI.DTO;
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
                status AS "status",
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

        [HttpPost]
        [ProducesResponseType(typeof(CatatanBarang), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<CatatanBarang>> CreateCatatanBarang(
            [FromBody] CreateCatatanBarangRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new { message = "Token tidak memiliki identitas user." });
            }

            var now = DateTime.UtcNow;
            var item = new CatatanBarang
            {
                id = Guid.NewGuid().ToString("N"),
                userId = userId,
                namaBarang = request.NamaBarang.Trim(),
                Link = string.IsNullOrWhiteSpace(request.Link) ? null : request.Link.Trim(),
                hargaBarang = request.HargaBarang,
                deskripsiBarang = string.IsNullOrWhiteSpace(request.DeskripsiBarang)
                    ? null
                    : request.DeskripsiBarang.Trim(),
                jumlahBarang = request.JumlahBarang,
                status = request.Status.ToString(),
                createAt = now,
                updateAt = now
            };

            const string sql = """
                INSERT INTO TEAM_DEV.catatan_barang
                    (id, user_id, nama_barang, link, harga_barang, deskripsi_barang,
                     jumlah_barang, status, create_at, update_at)
                VALUES
                    (:id, :userId, :namaBarang, :Link, :hargaBarang, :deskripsiBarang,
                     :jumlahBarang, :status, :createAt, :updateAt)
                """;

            await _db.ExecuteAsync(new CommandDefinition(sql, new
            {
                id = item.id,
                userId = item.userId,
                namaBarang = item.namaBarang,
                Link = item.Link,
                hargaBarang = item.hargaBarang,
                deskripsiBarang = item.deskripsiBarang,
                jumlahBarang = item.jumlahBarang,
                status = item.status,
                createAt = item.createAt,
                updateAt = item.updateAt
            }, cancellationToken: cancellationToken));

            return Created($"/api/catatan-barang/{item.id}", item);
        }

        [HttpPut("{id}")]
        [ProducesResponseType(typeof(CatatanBarang), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CatatanBarang>> UpdateCatatanBarang(
            string id,
            [FromBody] UpdateCatatanBarangRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new { message = "Token tidak memiliki identitas user." });
            }

            const string sql = """
                UPDATE TEAM_DEV.catatan_barang
                SET nama_barang = :NamaBarang,
                    link = :Link,
                    harga_barang = :HargaBarang,
                    deskripsi_barang = :DeskripsiBarang,
                    jumlah_barang = :JumlahBarang,
                    status = :Status,
                    update_at = :UpdateAt
                WHERE id = :Id AND user_id = :UserId
                """;

            var affected = await _db.ExecuteAsync(new CommandDefinition(sql, new
            {
                Id = id,
                UserId = userId,
                NamaBarang = request.NamaBarang.Trim(),
                Link = string.IsNullOrWhiteSpace(request.Link) ? null : request.Link.Trim(),
                HargaBarang = request.HargaBarang,
                DeskripsiBarang = string.IsNullOrWhiteSpace(request.DeskripsiBarang)
                    ? null
                    : request.DeskripsiBarang.Trim(),
                JumlahBarang = request.JumlahBarang,
                Status = request.Status.ToString(),
                UpdateAt = DateTime.UtcNow
            }, cancellationToken: cancellationToken));

            if (affected == 0)
            {
                return NotFound(new { message = "Catatan barang tidak ditemukan." });
            }

            var item = await GetByIdAsync(id, userId, cancellationToken);
            return Ok(item);
        }

        [HttpPatch("{id}/status")]
        [ProducesResponseType(typeof(CatatanBarang), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CatatanBarang>> UpdateStatus(
            string id,
            [FromBody] UpdateStatusRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new { message = "Token tidak memiliki identitas user." });
            }

            const string sql = """
                UPDATE TEAM_DEV.catatan_barang
                SET status = :Status, update_at = :UpdateAt
                WHERE id = :Id AND user_id = :UserId
                """;

            var affected = await _db.ExecuteAsync(new CommandDefinition(sql, new
            {
                Id = id,
                UserId = userId,
                Status = request.Status!.Value.ToString(),
                UpdateAt = DateTime.UtcNow
            }, cancellationToken: cancellationToken));

            if (affected == 0)
            {
                return NotFound(new { message = "Catatan barang tidak ditemukan." });
            }

            var item = await GetByIdAsync(id, userId, cancellationToken);
            return Ok(item);
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteCatatanBarang(
            string id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new { message = "Token tidak memiliki identitas user." });
            }

            const string sql = """
                DELETE FROM TEAM_DEV.catatan_barang
                WHERE id = :Id AND user_id = :UserId
                """;

            var affected = await _db.ExecuteAsync(new CommandDefinition(
                sql,
                new { Id = id, UserId = userId },
                cancellationToken: cancellationToken));

            if (affected == 0)
            {
                return NotFound(new { message = "Catatan barang tidak ditemukan." });
            }

            return NoContent();
        }

        private async Task<CatatanBarang?> GetByIdAsync(
            string id,
            string userId,
            CancellationToken cancellationToken)
        {
            const string sql = """
                SELECT
                    id AS "id",
                    user_id AS "userId",
                    nama_barang AS "namaBarang",
                    link AS "Link",
                    harga_barang AS "hargaBarang",
                    deskripsi_barang AS "deskripsiBarang",
                    jumlah_barang AS "jumlahBarang",
                    status AS "status",
                    create_at AS "createAt",
                    update_at AS "updateAt"
                FROM TEAM_DEV.catatan_barang
                WHERE id = :Id AND user_id = :UserId
                """;

            return await _db.QuerySingleOrDefaultAsync<CatatanBarang>(new CommandDefinition(
                sql,
                new { Id = id, UserId = userId },
                cancellationToken: cancellationToken));
        }
    }
}
