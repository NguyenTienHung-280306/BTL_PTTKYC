using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using QuanLyBangCapChungChi.Enums;

namespace QuanLyBangCapChungChi.Models
{
    public class TaiKhoan
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string MatKhauHash { get; set; } = string.Empty;

        public VaiTro VaiTro { get; set; } = VaiTro.SinhVien;

        [MaxLength(100)]
        public string HoTen { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? SoDienThoai { get; set; }

        public string? MaSinhVien { get; set; }
        [ForeignKey("MaSinhVien")]
        public SinhVien? SinhVien { get; set; }

        public bool DaKichHoat { get; set; } = true;
    }
}
