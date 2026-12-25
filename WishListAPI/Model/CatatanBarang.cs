namespace WishListAPI.Model
{
    public enum WishListStatus
    {
        BELUM,
        BERJALAN,
        SELESAI,
        BATAL
    }

    public class CatatanBarang
    {
        public string id { get; set; } = string.Empty;
        public string userId { get; set; } = string.Empty;
        public string namaBarang { get; set; } = string.Empty;
        public string? Link { get; set; }
        public decimal? hargaBarang { get; set; }
        public string? deskripsiBarang { get; set; }
        public int jumlahBarang { get; set; }
        public string status { get; set; } = WishListStatus.BELUM.ToString();
        public DateTime createAt { get; set; }
        public DateTime updateAt { get; set; }
    }
}
