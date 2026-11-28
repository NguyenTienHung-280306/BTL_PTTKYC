using System.ComponentModel.DataAnnotations;

namespace QuanLyBangCapChungChi.Models
{
    public class NhatKyHeThong
    {
        [Key]
        public int Id { get; set; }

        public DateTime ThoiGian { get; set; } = DateTime.Now;

        [Required]
        [MaxLength(50)]
        public string TenDangNhap { get; set; } = "admin_khaothi";

        [MaxLength(100)]
        public string HoTen { get; set; } = "TS. Trần Quang Hưng";

        [Required]
        [MaxLength(100)]
        public string HanhDong { get; set; } = string.Empty;

        [MaxLength(100)]
        public string DoiTuong { get; set; } = string.Empty;

        public string ChiTiet { get; set; } = string.Empty;

        [MaxLength(50)]
        public string DiaChiIp { get; set; } = "127.0.0.1";

        [MaxLength(100)]
        public string MaHash { get; set; } = string.Empty;
    }
}
