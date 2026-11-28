using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QuanLyBangCapChungChi.Data;
using QuanLyBangCapChungChi.Enums;
using QuanLyBangCapChungChi.Models;

namespace QuanLyBangCapChungChi.Pages
{
    public class InChungChiModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public InChungChiModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public ChungChiNgoaiNgu? Cert { get; set; }
        public bool IsValidForPrint { get; set; } = false;
        public string BlockMessage { get; set; } = string.Empty;

        public async Task OnGetAsync(string? soHieu)
        {
            if (string.IsNullOrWhiteSpace(soHieu))
                soHieu = "VSTEP-2026-89472";

            var cleanSoHieu = soHieu.Trim();
            Cert = await _context.ChungChis
                .Include(c => c.SinhVien)
                .Include(c => c.LoaiChungChi)
                .FirstOrDefaultAsync(c => c.SoHieuChungChi.ToUpper() == cleanSoHieu.ToUpper());

            if (Cert == null)
            {
                Cert = await _context.ChungChis
                    .Include(c => c.SinhVien)
                    .Include(c => c.LoaiChungChi)
                    .FirstOrDefaultAsync(c => c.SoHieuChungChi.ToUpper().Contains(cleanSoHieu.ToUpper()));
            }

            if (Cert == null)
            {
                IsValidForPrint = false;
                BlockMessage = $"Không tìm thấy chứng chỉ với số hiệu '{soHieu}' trong cơ sở dữ liệu.";
                return;
            }

            if (Cert.TrangThai == TrangThaiDuyet.TuChoi)
            {
                IsValidForPrint = false;
                BlockMessage = $"CHỨNG CHỈ ĐÃ BỊ THU HỒI / HỦY HIỆU LỰC PHÁP LÝ! Lý do: {Cert.GhiChuTuChoi ?? "Theo quyết định của Hội đồng thanh tra khảo thí"}. Hệ thống nghiêm cấm in ấn hoặc trích lục bản sao dưới mọi hình thức.";
                return;
            }

            if (Cert.TrangThai == TrangThaiDuyet.ChoDuyet)
            {
                IsValidForPrint = false;
                BlockMessage = "HỒ SƠ CHỨNG CHỈ ĐANG CHỜ THẨM ĐỊNH! Chứng chỉ chưa được phê duyệt và ký số chính thức, không thể in trích lục.";
                return;
            }

            IsValidForPrint = true;
        }
    }
}
