using System.ComponentModel.DataAnnotations;

namespace QuanLyBangCapChungChi.Models
{
    public class DotNopChungChi
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string TenDot { get; set; } = string.Empty; // Ví dụ: "Đợt xét chuẩn đầu ra ngoại ngữ Đợt 1 - 2026"

        public DateTime NgayBatDau { get; set; }

        public DateTime NgayKetThuc { get; set; }

        public bool DangMo { get; set; } = true;

        public string? GhiChu { get; set; }
    }
}
