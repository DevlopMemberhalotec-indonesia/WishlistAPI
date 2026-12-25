using System.ComponentModel.DataAnnotations;
using WishListAPI.Model;

namespace WishListAPI.DTO
{
    public class CreateCatatanBarangRequest
    {
        [Required, MaxLength(255)]
        public string NamaBarang { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Link { get; set; }

        [Range(typeof(decimal), "0", "9999999999999.99")]
        public decimal? HargaBarang { get; set; }

        [MaxLength(1000)]
        public string? DeskripsiBarang { get; set; }

        [Range(1, int.MaxValue)]
        public int JumlahBarang { get; set; } = 1;

        [EnumDataType(typeof(WishListStatus))]
        public WishListStatus Status { get; set; } = WishListStatus.BELUM;
    }

    public class UpdateCatatanBarangRequest
    {
        [Required, MaxLength(255)]
        public string NamaBarang { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Link { get; set; }

        [Range(typeof(decimal), "0", "9999999999999.99")]
        public decimal? HargaBarang { get; set; }

        [MaxLength(1000)]
        public string? DeskripsiBarang { get; set; }

        [Range(1, int.MaxValue)]
        public int JumlahBarang { get; set; } = 1;

        [EnumDataType(typeof(WishListStatus))]
        public WishListStatus Status { get; set; } = WishListStatus.BELUM;
    }

    public class UpdateStatusRequest
    {
        [Required, EnumDataType(typeof(WishListStatus))]
        public WishListStatus? Status { get; set; }
    }
}
