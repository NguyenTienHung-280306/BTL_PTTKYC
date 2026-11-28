using System.ComponentModel.DataAnnotations;

namespace QuanLyBangCapChungChi.Models
{
    public class SinhVien
    {
        [Key]
        [MaxLength(20)]
        public string MaSinhVien { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string HoTen { get; set; } = string.Empty;

        [MaxLength(20)]
        public string SoCccd { get; set; } = string.Empty;

        public DateTime NgaySinh { get; set; }

        [MaxLength(10)]
        public string GioiTinh { get; set; } = "Nam";

        [MaxLength(50)]
        public string Lop { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Khoa { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(15)]
        public string SoDienThoai { get; set; } = string.Empty;

        [MaxLength(255)]
        public string AnhTheUrl { get; set; } = string.Empty;

        public ICollection<ChungChiNgoaiNgu> DanhSachChungChi { get; set; } = new List<ChungChiNgoaiNgu>();
    }
}
