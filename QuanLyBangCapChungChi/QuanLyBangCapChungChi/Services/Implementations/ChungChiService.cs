using Microsoft.EntityFrameworkCore;
using QuanLyBangCapChungChi.Data;
using QuanLyBangCapChungChi.Enums;
using QuanLyBangCapChungChi.Models;
using QuanLyBangCapChungChi.Services.Interfaces;

namespace QuanLyBangCapChungChi.Services.Implementations
{
    public class ChungChiService : IChungChiService
    {
        private readonly ApplicationDbContext _context;

        public ChungChiService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ChungChiNgoaiNgu?> TraCuuAsync(string soHieu, string? candidateNameOrCccd = null, DateTime? dob = null)
        {
            if (string.IsNullOrWhiteSpace(soHieu))
                return null;

            var cleanSoHieu = soHieu.Trim().ToUpper();

            var query = _context.ChungChis
                .Include(c => c.SinhVien)
                .Include(c => c.LoaiChungChi)
                .Include(c => c.DotNop)
                .AsQueryable();

            // Ưu tiên tìm khớp tuyệt đối số hiệu chứng chỉ trước
            var cert = await query.FirstOrDefaultAsync(c => c.SoHieuChungChi.ToUpper() == cleanSoHieu);
            if (cert == null)
            {
                cert = await query.FirstOrDefaultAsync(c => c.SoHieuChungChi.ToUpper().Contains(cleanSoHieu));
            }

            // Nếu không tìm thấy bằng số hiệu, thử tìm theo CCCD hoặc MSSV
            if (cert == null && !string.IsNullOrWhiteSpace(candidateNameOrCccd))
            {
                var cleanKeyword = candidateNameOrCccd.Trim().ToUpper();
                cert = await query.FirstOrDefaultAsync(c => c.SinhVien != null && (c.SinhVien.SoCccd == cleanKeyword 
                                                                                || c.SinhVien.MaSinhVien.ToUpper() == cleanKeyword
                                                                                || c.SinhVien.HoTen.ToUpper().Contains(cleanKeyword)));
            }

            return cert;
        }

        public async Task<List<ChungChiNgoaiNgu>> GetAllAsync(string? search = null, string? type = null, string? status = null, string? year = null)
        {
            var query = _context.ChungChis
                .Include(c => c.SinhVien)
                .Include(c => c.LoaiChungChi)
                .Include(c => c.DotNop)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToUpper();
                query = query.Where(c => c.SoHieuChungChi.ToUpper().Contains(s)
                                      || (c.SinhVien != null && (c.SinhVien.HoTen.ToUpper().Contains(s) || c.SinhVien.SoCccd.Contains(s) || c.SinhVien.MaSinhVien.ToUpper().Contains(s))));
            }

            if (!string.IsNullOrWhiteSpace(type) && type != "ALL")
            {
                query = query.Where(c => c.LoaiChungChi != null && c.LoaiChungChi.TenChungChi.ToUpper().Contains(type.ToUpper()));
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
            {
                var st = status.Trim().ToUpper();
                if (st == "VALID" || st.Contains("ĐÃ CẤP") || st == "DADUYET")
                    query = query.Where(c => c.TrangThai == TrangThaiDuyet.DaDuyet && (c.NgayHetHan == null || c.NgayHetHan > DateTime.Now));
                else if (st == "PENDING" || st.Contains("CHỜ") || st == "CHODUYET")
                    query = query.Where(c => c.TrangThai == TrangThaiDuyet.ChoDuyet);
                else if (st == "EXPIRED" || st.Contains("HẾT HẠN"))
                    query = query.Where(c => c.NgayHetHan != null && c.NgayHetHan <= DateTime.Now && c.TrangThai != TrangThaiDuyet.TuChoi);
                else if (st == "REVOKED" || st.Contains("THU HỒI") || st == "TUCHOI")
                    query = query.Where(c => c.TrangThai == TrangThaiDuyet.TuChoi);
            }

            if (!string.IsNullOrWhiteSpace(year) && year != "ALL" && int.TryParse(year, out int y))
            {
                query = query.Where(c => c.NgayThiHoacCap.Year == y);
            }

            return await query.OrderByDescending(c => c.NgayThiHoacCap).ToListAsync();
        }

        public async Task<ChungChiNgoaiNgu?> GetByIdAsync(int id)
        {
            return await _context.ChungChis
                .Include(c => c.SinhVien)
                .Include(c => c.LoaiChungChi)
                .Include(c => c.DotNop)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<bool> CreateAsync(ChungChiNgoaiNgu cc)
        {
            try
            {
                // Kiểm tra nếu số hiệu đã tồn tại thì tự động tạo số hiệu duy nhất để tránh vi phạm Unique Index
                if (string.IsNullOrWhiteSpace(cc.SoHieuChungChi))
                {
                    cc.SoHieuChungChi = $"CERT-{DateTime.Now.Year}-{Random.Shared.Next(10000, 99999)}";
                }
                else
                {
                    var cleanSoHieu = cc.SoHieuChungChi.Trim();
                    var exists = await _context.ChungChis.AnyAsync(c => c.SoHieuChungChi == cleanSoHieu);
                    if (exists)
                    {
                        cc.SoHieuChungChi = $"{cleanSoHieu}-{Random.Shared.Next(100, 999)}";
                    }
                }

                // Tự sinh mã băm SHA256 giả lập bảo mật nếu chưa có
                if (string.IsNullOrEmpty(cc.MaHashSha256))
                {
                    cc.MaHashSha256 = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
                }
                cc.NgayNop = DateTime.Now;

                _context.ChungChis.Add(cc);
                return await _context.SaveChangesAsync() > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ChungChiService.CreateAsync Error] {ex.Message}");
                return false;
            }
        }

        public async Task<bool> ApproveAsync(int id, string nguoiDuyet)
        {
            var cert = await _context.ChungChis.FindAsync(id);
            if (cert == null) return false;

            cert.TrangThai = TrangThaiDuyet.DaDuyet;
            cert.NguoiDuyetId = nguoiDuyet;
            cert.NgayDuyet = DateTime.Now;

            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> RevokeAsync(int id, string lyDo)
        {
            var cert = await _context.ChungChis.FindAsync(id);
            if (cert == null) return false;

            cert.TrangThai = TrangThaiDuyet.TuChoi;
            cert.GhiChuTuChoi = lyDo;
            cert.NgayDuyet = DateTime.Now;

            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<KpiStatsDto> GetKpiStatsAsync()
        {
            var now = DateTime.Now;
            var tongDaCap = await _context.ChungChis.CountAsync(c => c.TrangThai == TrangThaiDuyet.DaDuyet && (c.NgayHetHan == null || c.NgayHetHan > now));
            var choDuyet = await _context.YeuCauCapBanCungs.CountAsync(y => y.TrangThai == "ChoDuyet");
            var thuHoi = await _context.ChungChis.CountAsync(c => c.TrangThai == TrangThaiDuyet.TuChoi);
            var hetHan = await _context.ChungChis.CountAsync(c => c.NgayHetHan != null && c.NgayHetHan <= now && c.TrangThai != TrangThaiDuyet.TuChoi);
            var thuHoiHoacHetHan = thuHoi + hetHan;

            var luotTraCuu = await _context.NhatKyHeThongs.CountAsync(n => n.HanhDong == "Tra cứu văn bằng" || n.HanhDong.Contains("Tra cứu"));

            return new KpiStatsDto
            {
                TongDaCap = tongDaCap,
                ChoDuyet = choDuyet,
                LuotTraCuuThang = luotTraCuu,
                ThuHoiHoacHetHan = thuHoiHoacHetHan,
                ThuHoi = thuHoi,
                HetHan = hetHan
            };
        }
    }
}
