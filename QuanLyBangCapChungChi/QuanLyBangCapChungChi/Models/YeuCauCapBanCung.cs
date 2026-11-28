using System;

namespace QuanLyBangCapChungChi.Models
{
    public class YeuCauCapBanCung
    {
        public int Id { get; set; }
        public string MaYeuCau { get; set; } = string.Empty;
        public int ChungChiId { get; set; }
        public ChungChiNgoaiNgu? ChungChi { get; set; }

        public string MaSinhVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string HinhThucNhan { get; set; } = "Trực tiếp";
        public string? DiaChiNhan { get; set; }
        public string? GhiChu { get; set; }

        public DateTime NgayYeuCau { get; set; } = DateTime.Now;
        public string TrangThai { get; set; } = "ChoDuyet"; // ChoDuyet, DaDuyet, DaIn, TuChoi

        public DateTime? NgayHenLay { get; set; }
        public string? DiaDiemHen { get; set; }
        public string? GhiChuDuyet { get; set; }
        public string? NguoiDuyet { get; set; }
        public DateTime? NgayDuyet { get; set; }
        public bool DaGuiEmailThongBao { get; set; } = false;
        public DateTime? NgayGuiEmail { get; set; }
        public string? NoiDungEmail { get; set; }
    }
}
