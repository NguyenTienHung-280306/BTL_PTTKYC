using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using QuanLyBangCapChungChi.Enums;

namespace QuanLyBangCapChungChi.Models
{
    public class ChungChiNgoaiNgu
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string SoHieuChungChi { get; set; } = string.Empty; // Mã số vào sổ hoặc số chứng minh trên bằng

        [MaxLength(50)]
        public string SoVaoSo { get; set; } = string.Empty; // Mã sổ gốc lưu trữ

        [Required]
        [MaxLength(20)]
        public string MaSinhVien { get; set; } = string.Empty;
        [ForeignKey("MaSinhVien")]
        public SinhVien? SinhVien { get; set; }

        public int LoaiChungChiId { get; set; }
        [ForeignKey("LoaiChungChiId")]
        public LoaiChungChi? LoaiChungChi { get; set; }

        public int? DotNopId { get; set; }
        [ForeignKey("DotNopId")]
        public DotNopChungChi? DotNop { get; set; }

        [Required]
        [MaxLength(50)]
        public string DiemSoHoacXepLoai { get; set; } = string.Empty; // 6.5, 750, B2, N3...

        [MaxLength(50)]
        public string BacNgoaiNgu { get; set; } = string.Empty; // Bậc 4 / B2, C1, N2...

        // Điểm thành phần
        [MaxLength(20)]
        public string DiemNghe { get; set; } = "---";
        [MaxLength(20)]
        public string DiemDoc { get; set; } = "---";
        [MaxLength(20)]
        public string DiemViet { get; set; } = "---";
        [MaxLength(20)]
        public string DiemNoi { get; set; } = "---";

        [MaxLength(200)]
        public string HoiDongThi { get; set; } = string.Empty; // ĐH Ngoại ngữ - ĐHQGHN, IDP, IIG...

        public DateTime NgayThiHoacCap { get; set; }

        public DateTime? NgayHetHan { get; set; }

        [MaxLength(255)]
        public string FileDinhKemUrl { get; set; } = string.Empty; // Đường dẫn file ảnh/PDF scan

        [MaxLength(100)]
        public string MaHashSha256 { get; set; } = string.Empty; // Chữ ký số toàn vẹn dữ liệu

        public TrangThaiDuyet TrangThai { get; set; } = TrangThaiDuyet.ChoDuyet;

        public string? GhiChuTuChoi { get; set; }

        public DateTime NgayNop { get; set; } = DateTime.Now;

        public string? NguoiDuyetId { get; set; }

        public DateTime? NgayDuyet { get; set; }
    }
}
