using System.ComponentModel.DataAnnotations;

namespace QuanLyBangCapChungChi.Models
{
    public class YeuCauHoTro
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string HoTen { get; set; } = string.Empty;

        [MaxLength(20)]
        public string SoCccd { get; set; } = string.Empty;

        [MaxLength(50)]
        public string SoHieuChungChi { get; set; } = string.Empty;

        [MaxLength(20)]
        public string SoDienThoai { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string NoiDung { get; set; } = string.Empty;

        public DateTime NgayGui { get; set; } = DateTime.Now;

        [MaxLength(20)]
        public string TrangThai { get; set; } = "Chờ xử lý"; // Chờ xử lý, Đang kiểm tra, Đã phản hồi
    }
}
