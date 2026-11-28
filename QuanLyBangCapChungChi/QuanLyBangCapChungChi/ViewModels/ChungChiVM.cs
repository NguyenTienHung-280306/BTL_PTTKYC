using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using QuanLyBangCapChungChi.Enums;

namespace QuanLyBangCapChungChi.ViewModels
{
    public class NopChungChiVM
    {
        [Required(ErrorMessage = "Vui lòng nhập số hiệu/mã chứng chỉ")]
        [Display(Name = "Số hiệu chứng chỉ")]
        public string SoHieuChungChi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn loại chứng chỉ")]
        [Display(Name = "Loại chứng chỉ")]
        public int LoaiChungChiId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập điểm hoặc xếp loại")]
        [Display(Name = "Điểm số / Bậc trình độ")]
        public string DiemSoHoacXepLoai { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn ngày thi / ngày cấp")]
        [DataType(DataType.Date)]
        [Display(Name = "Ngày cấp")]
        public DateTime NgayThiHoacCap { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Ngày hết hạn (nếu có)")]
        public DateTime? NgayHetHan { get; set; }

        [Required(ErrorMessage = "Vui lòng tải lên ảnh hoặc bản scan chứng chỉ")]
        [Display(Name = "File minh chứng (ảnh/PDF)")]
        public IFormFile? FileMinhChung { get; set; }
    }

    public class TraCuuChungChiVM
    {
        public string? TuKhoa { get; set; } // Mã SV hoặc Số hiệu chứng chỉ
        public int? LoaiChungChiId { get; set; }
        public TrangThaiDuyet? TrangThai { get; set; }
    }
}
