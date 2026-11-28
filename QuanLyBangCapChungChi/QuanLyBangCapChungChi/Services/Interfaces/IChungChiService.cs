using QuanLyBangCapChungChi.Models;

namespace QuanLyBangCapChungChi.Services.Interfaces
{
    public interface IChungChiService
    {
        Task<ChungChiNgoaiNgu?> TraCuuAsync(string soHieu, string? candidateNameOrCccd = null, DateTime? dob = null);
        Task<List<ChungChiNgoaiNgu>> GetAllAsync(string? search = null, string? type = null, string? status = null, string? year = null);
        Task<ChungChiNgoaiNgu?> GetByIdAsync(int id);
        Task<bool> CreateAsync(ChungChiNgoaiNgu cc);
        Task<bool> ApproveAsync(int id, string nguoiDuyet);
        Task<bool> RevokeAsync(int id, string lyDo);
        Task<KpiStatsDto> GetKpiStatsAsync();
    }

    public class KpiStatsDto
    {
        public int TongDaCap { get; set; }
        public int ChoDuyet { get; set; }
        public int LuotTraCuuThang { get; set; }
        public int ThuHoiHoacHetHan { get; set; }
        public int ThuHoi { get; set; }
        public int HetHan { get; set; }
    }
}
