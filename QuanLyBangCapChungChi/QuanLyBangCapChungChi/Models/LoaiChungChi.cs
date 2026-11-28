using System.ComponentModel.DataAnnotations;

namespace QuanLyBangCapChungChi.Models
{
    public class LoaiChungChi
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string TenChungChi { get; set; } = string.Empty; // TOEIC, IELTS, VSTEP, JLPT, HSK...

        [MaxLength(150)]
        public string DonViCap { get; set; } = string.Empty; // IIG, British Council, IDP...

        public int ThoiHanThang { get; set; } = 24; // Thời hạn mặc định (ví dụ 24 tháng)

        public string MoTa { get; set; } = string.Empty;
    }
}
