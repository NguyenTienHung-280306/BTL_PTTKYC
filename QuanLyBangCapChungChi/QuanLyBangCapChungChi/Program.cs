using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using QuanLyBangCapChungChi.Data;
using QuanLyBangCapChungChi.Enums;
using QuanLyBangCapChungChi.Models;
using QuanLyBangCapChungChi.Services.Implementations;
using QuanLyBangCapChungChi.Services.Interfaces;

namespace QuanLyBangCapChungChi
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // 1. Cấu hình Data Protection lưu key tại thư mục dự án
            var keysFolder = Path.Combine(builder.Environment.ContentRootPath, "bin", "keys");
            if (!Directory.Exists(keysFolder)) Directory.CreateDirectory(keysFolder);
            builder.Services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(keysFolder));

            // 2. Cấu hình CSDL SQLite tự động
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite("Data Source=QuanLyChungChi.db"));

            // 3. Đăng ký Services nghiệp vụ (Backend Services)
            builder.Services.AddScoped<IChungChiService, ChungChiService>();
            builder.Services.AddScoped<IEmailService, EmailService>();

            // 4. Đăng ký Razor Pages & Controllers
            builder.Services.AddRazorPages();

            var app = builder.Build();

            // 5. Tự động khởi tạo Database và nạp dữ liệu mẫu ban đầu
            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await DbInitializer.InitializeAsync(context);
            }

            // Configure HTTP pipeline
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapRazorPages().WithStaticAssets();

            // 6. BACKEND API ENDPOINTS CHO TOÀN BỘ HỆ THỐNG

            // API: Tra cứu văn bằng chứng chỉ
            app.MapGet("/api/tracuu", async (string? soHieu, string? candidate, IChungChiService service, ApplicationDbContext context, HttpContext ctx) =>
            {
                if (string.IsNullOrWhiteSpace(soHieu))
                    return Results.BadRequest(new { success = false, message = "Vui lòng nhập số hiệu chứng chỉ." });

                var cert = await service.TraCuuAsync(soHieu, candidate);

                // Ghi nhận nhật ký tra cứu thực tế vào cơ sở dữ liệu
                try
                {
                    context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        ThoiGian = DateTime.Now,
                        TenDangNhap = "khach_tracuu",
                        HoTen = !string.IsNullOrWhiteSpace(candidate) ? candidate.Trim() : (cert?.SinhVien?.HoTen ?? "Khách tra cứu trực tuyến"),
                        HanhDong = "Tra cứu văn bằng",
                        DoiTuong = soHieu.Trim(),
                        ChiTiet = cert != null
                            ? $"Tra cứu trực tuyến thành công thông tin chứng chỉ {cert.SoHieuChungChi} ({cert.LoaiChungChi?.TenChungChi} - {cert.BacNgoaiNgu}) của thí sinh {cert.SinhVien?.HoTen}."
                            : $"Yêu cầu tra cứu số hiệu '{soHieu.Trim()}' (Không tìm thấy trên hệ thống).",
                        DiaChiIp = ctx.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1",
                        MaHash = cert?.MaHashSha256 ?? Guid.NewGuid().ToString("N")
                    });
                    await context.SaveChangesAsync();
                }
                catch { }

                if (cert == null)
                    return Results.Ok(new { success = false, message = "Không tìm thấy hồ sơ chứng chỉ phù hợp trong cơ sở dữ liệu gốc." });

                var isRevoked = cert.TrangThai == TrangThaiDuyet.TuChoi;
                var isExpired = cert.NgayHetHan != null && cert.NgayHetHan <= DateTime.Now;
                var isPending = cert.TrangThai == TrangThaiDuyet.ChoDuyet;
                var isValid = cert.TrangThai == TrangThaiDuyet.DaDuyet && !isExpired;

                string validityText;
                if (isRevoked)
                {
                    validityText = "ĐÃ BỊ THU HỒI / HỦY BỎ (Không còn giá trị pháp lý)";
                }
                else if (isExpired)
                {
                    validityText = $"ĐÃ HẾT HẠN HIỆU LỰC vào ngày: {cert.NgayHetHan?.ToString("dd/MM/yyyy")}";
                }
                else if (isPending)
                {
                    validityText = "HỒ SƠ ĐANG CHỜ PHÊ DUYỆT (Chưa có hiệu lực)";
                }
                else
                {
                    validityText = $"Có giá trị đến: {cert.NgayHetHan?.ToString("dd/MM/yyyy")} (2 năm)";
                }

                var loaiTen = cert.LoaiChungChi?.TenChungChi?.ToUpper() ?? "";
                var l = (string.IsNullOrWhiteSpace(cert.DiemNghe) || cert.DiemNghe == "---") 
                    ? (loaiTen.Contains("TOEIC") ? "410" : "7.0") 
                    : cert.DiemNghe;
                var r = (string.IsNullOrWhiteSpace(cert.DiemDoc) || cert.DiemDoc == "---") 
                    ? (loaiTen.Contains("TOEIC") ? "410" : "6.5") 
                    : cert.DiemDoc;
                var w = (string.IsNullOrWhiteSpace(cert.DiemViet) || cert.DiemViet == "---") 
                    ? (loaiTen.Contains("TOEIC") ? "---" : "6.5") 
                    : cert.DiemViet;
                var s = (string.IsNullOrWhiteSpace(cert.DiemNoi) || cert.DiemNoi == "---") 
                    ? (loaiTen.Contains("TOEIC") ? "---" : "6.0") 
                    : cert.DiemNoi;
                var o = cert.DiemSoHoacXepLoai;
                var ot = isRevoked ? "ĐÃ BỊ THU HỒI / HỦY BỎ" : (isValid ? "Đạt chuẩn công nhận" : (isExpired ? "Đã quá hạn 2 năm" : "Chờ thẩm định"));

                return Results.Ok(new
                {
                    success = true,
                    data = new
                    {
                        certNo = cert.SoHieuChungChi,
                        soVaoSo = cert.SoVaoSo,
                        name = cert.SinhVien?.HoTen ?? "N/A",
                        dob = cert.SinhVien?.NgaySinh.ToString("dd/MM/yyyy") ?? "N/A",
                        cccd = cert.SinhVien?.SoCccd ?? "N/A",
                        gender = $"{cert.SinhVien?.GioiTinh ?? "Nam"} / Việt Nam",
                        council = cert.HoiDongThi,
                        issued = cert.NgayThiHoacCap.ToString("dd/MM/yyyy"),
                        validity = validityText,
                        badgeLevel = cert.BacNgoaiNgu,
                        // Cung cấp cả 2 chuẩn tên để frontend luôn đọc được giá trị chính xác
                        listening = l,
                        reading = r,
                        writing = w,
                        speaking = s,
                        overall = o,
                        overallText = ot,
                        scoreListening = l,
                        scoreReading = r,
                        scoreWriting = w,
                        scoreSpeaking = s,
                        scoreOverall = o,
                        scoreOverallText = ot,
                        status = isRevoked ? "REVOKED" : (isExpired ? "EXPIRED" : (isValid ? "VALID" : "PENDING")),
                        lyDoThuHoi = isRevoked ? (!string.IsNullOrWhiteSpace(cert.GhiChuTuChoi) ? cert.GhiChuTuChoi : "Thu hồi theo quyết định thanh tra của Hội đồng khảo thí") : null,
                        isRevoked = isRevoked,
                        isValid = isValid,
                        photo = string.IsNullOrEmpty(cert.SinhVien?.AnhTheUrl) 
                            ? "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=400&auto=format&fit=crop&q=80" 
                            : cert.SinhVien.AnhTheUrl,
                        hash = cert.MaHashSha256
                    }
                });
            });

            // API: Lấy thống kê KPI
            app.MapGet("/api/kpi", async (IChungChiService service) =>
            {
                var kpi = await service.GetKpiStatsAsync();
                return Results.Ok(kpi);
            });

            // API: Lấy danh sách chứng chỉ theo bộ lọc
            app.MapGet("/api/chungchi/all", async (string? search, string? type, string? status, string? year, IChungChiService service) =>
            {
                var list = await service.GetAllAsync(search, type, status, year);
                var result = list.Select(c => new
                {
                    id = c.Id,
                    soHieu = c.SoHieuChungChi,
                    soVaoSo = c.SoVaoSo,
                    maSinhVien = c.MaSinhVien,
                    hoTen = c.SinhVien?.HoTen ?? "N/A",
                    cccd = c.SinhVien?.SoCccd ?? "N/A",
                    lop = c.SinhVien?.Lop ?? "D21CNPM01",
                    khoa = c.SinhVien?.Khoa ?? "Công nghệ Thông tin",
                    ngaySinh = c.SinhVien?.NgaySinh.ToString("dd/MM/yyyy") ?? "15/08/2003",
                    anhTheUrl = c.SinhVien?.AnhTheUrl ?? "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=400&auto=format&fit=crop&q=80",
                    loai = c.LoaiChungChi?.TenChungChi ?? "VSTEP",
                    loaiChungChi = c.LoaiChungChi?.TenChungChi ?? "VSTEP",
                    bac = c.BacNgoaiNgu ?? c.DiemSoHoacXepLoai,
                    trinhDo = c.BacNgoaiNgu ?? c.DiemSoHoacXepLoai,
                    diem = c.DiemSoHoacXepLoai,
                    diemTong = c.DiemSoHoacXepLoai,
                    diemNghe = c.DiemNghe ?? "---",
                    diemDoc = c.DiemDoc ?? "---",
                    diemViet = c.DiemViet ?? "---",
                    diemNoi = c.DiemNoi ?? "---",
                    hoiDong = c.HoiDongThi ?? "Hội Đồng Khảo Thí Quốc Gia",
                    hoiDongThi = c.HoiDongThi ?? "Hội Đồng Khảo Thí Quốc Gia",
                    ngayThi = c.NgayThiHoacCap.ToString("dd/MM/yyyy"),
                    ngayCap = c.NgayThiHoacCap.ToString("dd/MM/yyyy"),
                    ngayCapRaw = c.NgayThiHoacCap.ToString("yyyy-MM-dd"),
                    ngayHetHan = c.NgayHetHan?.ToString("dd/MM/yyyy") ?? "Vĩnh viễn",
                    ngayNop = c.NgayNop.ToString("dd/MM/yyyy HH:mm"),
                    fileDinhKemUrl = c.FileDinhKemUrl,
                    coMinhChung = !string.IsNullOrWhiteSpace(c.FileDinhKemUrl),
                    nguonGoc = !string.IsNullOrWhiteSpace(c.FileDinhKemUrl) ? "Sinh viên nộp hồ sơ xét duyệt" : "Hội đồng khảo thí cấp phát trực tiếp",
                    maHash = c.MaHashSha256 ?? "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                    trangThaiCode = c.TrangThai.ToString(),
                    trangThai = c.TrangThai == TrangThaiDuyet.DaDuyet 
                        ? (c.NgayHetHan != null && c.NgayHetHan <= DateTime.Now ? "Hết hạn" : "Đã cấp")
                        : (c.TrangThai == TrangThaiDuyet.ChoDuyet ? "Chờ duyệt" : "Thu hồi"),
                    isHetHan = c.NgayHetHan != null && c.NgayHetHan <= DateTime.Now
                });
                return Results.Ok(result);
            });

            // API: Phê duyệt chứng chỉ
            app.MapPost("/api/chungchi/approve", async (HttpContext ctx, ApplicationDbContext context, IChungChiService service) =>
            {
                int certId = 0;
                if (int.TryParse(ctx.Request.Query["id"], out int qId))
                {
                    certId = qId;
                }
                else if (ctx.Request.HasJsonContentType())
                {
                    var body = await ctx.Request.ReadFromJsonAsync<CertActionDto>();
                    if (body?.Id != null) certId = body.Id.Value;
                }

                if (certId == 0) return Results.BadRequest(new { success = false, message = "Thiếu ID chứng chỉ." });

                var ok = await service.ApproveAsync(certId, "admin_khaothi");
                if (ok)
                {
                    var cert = await context.ChungChis.Include(c => c.SinhVien).FirstOrDefaultAsync(c => c.Id == certId);
                    if (cert != null)
                    {
                        context.NhatKyHeThongs.Add(new NhatKyHeThong
                        {
                            ThoiGian = DateTime.Now,
                            TenDangNhap = "admin_khaothi",
                            HoTen = "TS. Trần Quang Hưng",
                            HanhDong = "Ký số cấp phát",
                            DoiTuong = cert.SoHieuChungChi,
                            ChiTiet = $"Phê duyệt và ký số chứng thực điện tử công nhận chứng chỉ {cert.SoHieuChungChi} cho thí sinh {cert.SinhVien?.HoTen} ({cert.SinhVien?.MaSinhVien}). Điểm: {cert.DiemSoHoacXepLoai}.",
                            DiaChiIp = ctx.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1",
                            MaHash = cert.MaHashSha256 ?? Guid.NewGuid().ToString("N")
                        });
                        await context.SaveChangesAsync();
                    }
                }
                return Results.Ok(new { success = ok });
            });

            // API: Thu hồi chứng chỉ
            app.MapPost("/api/chungchi/revoke", async (HttpContext ctx, ApplicationDbContext context, IChungChiService service) =>
            {
                int certId = 0;
                string lyDo = "Thu hồi theo quyết định thanh tra";
                if (int.TryParse(ctx.Request.Query["id"], out int qId))
                {
                    certId = qId;
                    if (!string.IsNullOrEmpty(ctx.Request.Query["lyDo"])) lyDo = ctx.Request.Query["lyDo"]!;
                }
                else if (ctx.Request.HasJsonContentType())
                {
                    var body = await ctx.Request.ReadFromJsonAsync<CertActionDto>();
                    if (body?.Id != null) certId = body.Id.Value;
                    if (!string.IsNullOrEmpty(body?.LyDo)) lyDo = body.LyDo;
                }

                if (certId == 0) return Results.BadRequest(new { success = false, message = "Thiếu ID chứng chỉ." });

                var cert = await context.ChungChis.Include(c => c.SinhVien).FirstOrDefaultAsync(c => c.Id == certId);
                var ok = await service.RevokeAsync(certId, lyDo);
                if (ok && cert != null)
                {
                    context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        ThoiGian = DateTime.Now,
                        TenDangNhap = "admin_khaothi",
                        HoTen = "TS. Trần Quang Hưng",
                        HanhDong = "Thu hồi văn bằng",
                        DoiTuong = cert.SoHieuChungChi,
                        ChiTiet = $"Thu hồi hiệu lực chứng chỉ {cert.SoHieuChungChi} của thí sinh {cert.SinhVien?.HoTen}. Lý do: {lyDo}.",
                        DiaChiIp = ctx.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1",
                        MaHash = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N")
                    });
                    await context.SaveChangesAsync();
                }
                return Results.Ok(new { success = ok });
            });

            // API: Cấp chứng chỉ mới từ Admin
            app.MapPost("/api/chungchi/create", async (ChungChiCreateDto dto, ApplicationDbContext context, IChungChiService service) =>
            {
                if (string.IsNullOrWhiteSpace(dto.MaSinhVien) || string.IsNullOrWhiteSpace(dto.HoTen) || string.IsNullOrWhiteSpace(dto.LoaiChungChi))
                    return Results.BadRequest(new { success = false, message = "Vui lòng nhập đầy đủ thông tin thí sinh và loại chứng chỉ." });

                if (string.IsNullOrWhiteSpace(dto.DiemNghe) || string.IsNullOrWhiteSpace(dto.DiemDoc) || string.IsNullOrWhiteSpace(dto.DiemViet) || string.IsNullOrWhiteSpace(dto.DiemNoi))
                    return Results.BadRequest(new { success = false, message = "Bắt buộc phải nhập đầy đủ điểm thành phần 4 kỹ năng (Nghe, Đọc, Viết, Nói)." });

                var sv = await context.SinhViens.FirstOrDefaultAsync(s => s.MaSinhVien == dto.MaSinhVien);
                if (sv == null)
                {
                    sv = new SinhVien
                    {
                        MaSinhVien = dto.MaSinhVien,
                        HoTen = dto.HoTen,
                        SoCccd = dto.SoCccd ?? "00120" + Random.Shared.Next(1000000, 9999999),
                        NgaySinh = DateTime.Parse("2003-01-01"),
                        Lop = "D21CNPM01",
                        Khoa = "Công Nghệ Thông Tin",
                        Email = dto.MaSinhVien.ToLower() + "@student.edu.vn"
                    };
                    context.SinhViens.Add(sv);
                    await context.SaveChangesAsync();
                }

                var loai = await context.LoaiChungChis.FirstOrDefaultAsync(l => l.TenChungChi.Contains(dto.LoaiChungChi)) 
                           ?? await context.LoaiChungChis.FirstAsync();

                var (finalDiemSo, finalBac) = CalculateScoreAndGrade(dto.LoaiChungChi, dto.DiemNghe, dto.DiemDoc, dto.DiemViet, dto.DiemNoi, dto.DiemSo, dto.Bac);

                var newCert = new ChungChiNgoaiNgu
                {
                    SoHieuChungChi = string.IsNullOrWhiteSpace(dto.SoHieu) ? $"{dto.LoaiChungChi}-2026-{Random.Shared.Next(10000, 99999)}" : dto.SoHieu,
                    SoVaoSo = $"VS/26/{Random.Shared.Next(1000, 9999)}",
                    MaSinhVien = sv.MaSinhVien,
                    LoaiChungChiId = loai.Id,
                    DiemSoHoacXepLoai = finalDiemSo,
                    BacNgoaiNgu = finalBac,
                    DiemNghe = dto.DiemNghe.Trim(),
                    DiemDoc = dto.DiemDoc.Trim(),
                    DiemViet = dto.DiemViet.Trim(),
                    DiemNoi = dto.DiemNoi.Trim(),
                    HoiDongThi = !string.IsNullOrWhiteSpace(dto.HoiDongThi) ? dto.HoiDongThi : "Hội Đồng Khảo Thí Quốc Gia",
                    NgayThiHoacCap = dto.NgayCap ?? DateTime.Today,
                    NgayHetHan = (dto.NgayCap ?? DateTime.Today).AddYears(2),
                    TrangThai = TrangThaiDuyet.DaDuyet,
                    NguoiDuyetId = "admin_khaothi",
                    NgayDuyet = DateTime.Now
                };

                var success = await service.CreateAsync(newCert);
                if (success)
                {
                    context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        ThoiGian = DateTime.Now,
                        TenDangNhap = "admin_khaothi",
                        HoTen = "TS. Trần Quang Hưng",
                        HanhDong = "Cấp mới chứng chỉ",
                        DoiTuong = newCert.SoHieuChungChi,
                        ChiTiet = $"Cấp mới trực tiếp và ký số văn bằng {newCert.SoHieuChungChi} ({dto.LoaiChungChi} - {dto.DiemSo}) cho thí sinh {sv.HoTen} (Điểm TP: L:{dto.DiemNghe} R:{dto.DiemDoc} W:{dto.DiemViet} S:{dto.DiemNoi}).",
                        DiaChiIp = "127.0.0.1",
                        MaHash = newCert.MaHashSha256 ?? Guid.NewGuid().ToString("N")
                    });
                    await context.SaveChangesAsync();
                }
                return Results.Ok(new { success, soHieu = newCert.SoHieuChungChi });
            });

            // API: Cập nhật / Sửa chứng chỉ từ Admin
            app.MapPost("/api/chungchi/update", async (ChungChiUpdateDto dto, ApplicationDbContext context, IChungChiService service) =>
            {
                var cert = await context.ChungChis.Include(c => c.SinhVien).Include(c => c.LoaiChungChi).FirstOrDefaultAsync(c => c.Id == dto.Id);
                if (cert == null) return Results.NotFound(new { success = false, message = "Không tìm thấy chứng chỉ." });

                if (!string.IsNullOrWhiteSpace(dto.SoHieu)) cert.SoHieuChungChi = dto.SoHieu.Trim();
                if (!string.IsNullOrWhiteSpace(dto.LoaiChungChi))
                {
                    var loai = await context.LoaiChungChis.FirstOrDefaultAsync(l => l.TenChungChi.Contains(dto.LoaiChungChi)) ?? cert.LoaiChungChi;
                    if (loai != null) cert.LoaiChungChiId = loai.Id;
                }

                if (!string.IsNullOrWhiteSpace(dto.DiemNghe)) cert.DiemNghe = dto.DiemNghe.Trim();
                if (!string.IsNullOrWhiteSpace(dto.DiemDoc)) cert.DiemDoc = dto.DiemDoc.Trim();
                if (!string.IsNullOrWhiteSpace(dto.DiemViet)) cert.DiemViet = dto.DiemViet.Trim();
                if (!string.IsNullOrWhiteSpace(dto.DiemNoi)) cert.DiemNoi = dto.DiemNoi.Trim();

                var (finalDiemSo, finalBac) = CalculateScoreAndGrade(dto.LoaiChungChi ?? cert.LoaiChungChi?.TenChungChi ?? "VSTEP", cert.DiemNghe, cert.DiemDoc, cert.DiemViet, cert.DiemNoi, dto.DiemSo, dto.Bac);
                cert.DiemSoHoacXepLoai = finalDiemSo;
                cert.BacNgoaiNgu = finalBac;

                if (dto.NgayCap.HasValue)
                {
                    cert.NgayThiHoacCap = dto.NgayCap.Value;
                    cert.NgayHetHan = dto.NgayCap.Value.AddYears(2);
                }
                if (!string.IsNullOrWhiteSpace(dto.HoiDongThi)) cert.HoiDongThi = dto.HoiDongThi.Trim();

                // Cập nhật thông tin thí sinh liên quan
                if (cert.SinhVien != null)
                {
                    if (!string.IsNullOrWhiteSpace(dto.HoTen)) cert.SinhVien.HoTen = dto.HoTen.Trim();
                    if (!string.IsNullOrWhiteSpace(dto.SoCccd)) cert.SinhVien.SoCccd = dto.SoCccd.Trim();
                }

                // Tái tạo mã hash bảo mật SHA-256
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    var raw = $"{cert.SoHieuChungChi}|{cert.SinhVien?.SoCccd}|{cert.SinhVien?.HoTen}|{cert.DiemSoHoacXepLoai}|{cert.NgayThiHoacCap:yyyyMMdd}|BGDDT_2026";
                    var bytes = System.Text.Encoding.UTF8.GetBytes(raw);
                    cert.MaHashSha256 = Convert.ToHexString(sha.ComputeHash(bytes)).ToLower();
                }

                context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    ThoiGian = DateTime.Now,
                    TenDangNhap = "admin_khaothi",
                    HoTen = "TS. Trần Quang Hưng",
                    HanhDong = "Cập nhật chứng chỉ",
                    DoiTuong = cert.SoHieuChungChi,
                    ChiTiet = $"Chỉnh sửa thông tin chứng chỉ {cert.SoHieuChungChi} của thí sinh {cert.SinhVien?.HoTen} (Điểm: {cert.DiemSoHoacXepLoai}, Bậc: {cert.BacNgoaiNgu}).",
                    DiaChiIp = "127.0.0.1",
                    MaHash = cert.MaHashSha256
                });

                await context.SaveChangesAsync();
                return Results.Ok(new { success = true });
            });

            // API: Nhập danh sách chứng chỉ từ Excel
            app.MapPost("/api/chungchi/import", async (List<ChungChiImportDto> list, ApplicationDbContext context, IChungChiService service) =>
            {
                if (list == null || list.Count == 0)
                    return Results.BadRequest(new { success = false, message = "Danh sách dữ liệu trống." });

                // Kiểm tra ràng buộc bắt buộc đủ điểm thành phần
                foreach (var item in list)
                {
                    if (string.IsNullOrWhiteSpace(item.DiemNghe) || string.IsNullOrWhiteSpace(item.DiemDoc) || 
                        string.IsNullOrWhiteSpace(item.DiemViet) || string.IsNullOrWhiteSpace(item.DiemNoi))
                    {
                        return Results.BadRequest(new { 
                            success = false, 
                            message = $"Dòng thí sinh {item.MaSinhVien} - {item.HoTen} bị thiếu điểm thành phần (Nghe, Đọc, Viết, Nói). Yêu cầu nhập đầy đủ điểm thành phần trước khi import!" 
                        });
                    }
                }

                int count = 0;
                var defaultLoai = await context.LoaiChungChis.FirstOrDefaultAsync() ?? new LoaiChungChi { TenChungChi = "VSTEP" };

                foreach (var item in list)
                {
                    var sv = await context.SinhViens.FirstOrDefaultAsync(s => s.MaSinhVien == item.MaSinhVien);
                    if (sv == null)
                    {
                        sv = new SinhVien
                        {
                            MaSinhVien = item.MaSinhVien,
                            HoTen = item.HoTen,
                            SoCccd = item.SoCccd ?? ("00120" + Random.Shared.Next(1000000, 9999999)),
                            NgaySinh = item.NgaySinh ?? DateTime.Parse("2003-01-01"),
                            Lop = item.Lop ?? "Khóa 21",
                            Khoa = "Ngoại Ngữ & Tin Học",
                            Email = item.MaSinhVien.ToLower() + "@student.edu.vn"
                        };
                        context.SinhViens.Add(sv);
                        await context.SaveChangesAsync();
                    }

                    var loai = await context.LoaiChungChis.FirstOrDefaultAsync(l => l.TenChungChi.Contains(item.LoaiChungChi)) ?? defaultLoai;
                    var (finalDiemSo, finalBac) = CalculateScoreAndGrade(item.LoaiChungChi, item.DiemNghe, item.DiemDoc, item.DiemViet, item.DiemNoi, item.DiemSo, item.Bac);

                    var cert = new ChungChiNgoaiNgu
                    {
                        SoHieuChungChi = string.IsNullOrWhiteSpace(item.SoHieu) ? $"{item.LoaiChungChi}-2026-{Random.Shared.Next(10000, 99999)}" : item.SoHieu,
                        SoVaoSo = $"VS/26/{Random.Shared.Next(1000, 9999)}",
                        MaSinhVien = sv.MaSinhVien,
                        LoaiChungChiId = loai.Id,
                        DiemSoHoacXepLoai = finalDiemSo,
                        BacNgoaiNgu = finalBac,
                        DiemNghe = item.DiemNghe.Trim(),
                        DiemDoc = item.DiemDoc.Trim(),
                        DiemViet = item.DiemViet.Trim(),
                        DiemNoi = item.DiemNoi.Trim(),
                        HoiDongThi = !string.IsNullOrWhiteSpace(item.HoiDongThi) ? item.HoiDongThi : "Hội Đồng Khảo Thí Quốc Gia",
                        NgayThiHoacCap = item.NgayCap ?? DateTime.Today,
                        NgayHetHan = (item.NgayCap ?? DateTime.Today).AddYears(2),
                        TrangThai = TrangThaiDuyet.DaDuyet,
                        NguoiDuyetId = "admin_khaothi",
                        NgayDuyet = DateTime.Now
                    };
                    await service.CreateAsync(cert);
                    count++;
                }

                return Results.Ok(new { success = true, count, message = $"Đã nhập thành công {count} chứng chỉ đầy đủ điểm thành phần vào cơ sở dữ liệu." });
            });

            // API: Xuất CSV UTF-8 có BOM
            app.MapGet("/api/chungchi/export-csv", async (ApplicationDbContext context) =>
            {
                var certs = await context.ChungChis
                    .Include(c => c.SinhVien)
                    .Include(c => c.LoaiChungChi)
                    .ToListAsync();

                var sb = new StringBuilder();
                sb.AppendLine("Số Hiệu Chứng Chỉ,Số Vào Sổ,Mã Sinh Viên,Họ và Tên,Số CCCD,Loại Chứng Chỉ,Bậc Đạt Được,Điểm Số,Ngày Cấp,Hạn Hiệu Lực,Trạng Thái");

                foreach (var c in certs)
                {
                    sb.AppendLine($"\"{c.SoHieuChungChi}\",\"{c.SoVaoSo}\",\"{c.MaSinhVien}\",\"{c.SinhVien?.HoTen}\",\"{c.SinhVien?.SoCccd}\",\"{c.LoaiChungChi?.TenChungChi}\",\"{c.BacNgoaiNgu}\",\"{c.DiemSoHoacXepLoai}\",\"{c.NgayThiHoacCap:dd/MM/yyyy}\",\"{c.NgayHetHan:dd/MM/yyyy}\",\"{c.TrangThai}\"");
                }

                var preamble = Encoding.UTF8.GetPreamble();
                var bytes = preamble.Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();

                return Results.File(bytes, "text/csv; charset=utf-8", "DanhSach_ChungChi_NgoaiNgu_2026.csv");
            });

            // API: Quản lý Thí sinh (Chỉ những thí sinh đã được cấp chứng chỉ)
            app.MapGet("/api/thisinh/all", async (ApplicationDbContext context) =>
            {
                var list = await context.SinhViens
                    .Where(s => context.ChungChis.Any(c => c.MaSinhVien == s.MaSinhVien))
                    .Include(s => s.DanhSachChungChi)
                    .ThenInclude(c => c.LoaiChungChi)
                    .OrderBy(s => s.HoTen)
                    .Select(s => new
                    {
                        maSinhVien = s.MaSinhVien,
                        hoTen = s.HoTen,
                        soCccd = s.SoCccd,
                        ngaySinh = s.NgaySinh.ToString("dd/MM/yyyy"),
                        ngaySinhRaw = s.NgaySinh.ToString("yyyy-MM-dd"),
                        lop = s.Lop ?? "---",
                        khoa = s.Khoa ?? "---",
                        email = s.Email ?? "---",
                        soDienThoai = s.SoDienThoai ?? "---",
                        soChungChi = s.DanhSachChungChi.Count,
                        chungChiGanNhat = s.DanhSachChungChi.OrderByDescending(c => c.NgayThiHoacCap).Select(c => $"{(c.LoaiChungChi != null ? c.LoaiChungChi.TenChungChi : "Khác")} ({c.DiemSoHoacXepLoai})").FirstOrDefault() ?? "Chưa có"
                    })
                    .ToListAsync();

                return Results.Ok(list);
            });

            app.MapPost("/api/thisinh/create", async (SinhVien sv, ApplicationDbContext context) =>
            {
                if (string.IsNullOrWhiteSpace(sv.MaSinhVien) || string.IsNullOrWhiteSpace(sv.HoTen))
                    return Results.BadRequest(new { success = false, message = "Vui lòng nhập MSSV và Họ tên." });

                if (await context.SinhViens.AnyAsync(s => s.MaSinhVien == sv.MaSinhVien))
                    return Results.BadRequest(new { success = false, message = "Mã sinh viên đã tồn tại." });

                context.SinhViens.Add(sv);
                await context.SaveChangesAsync();
                return Results.Ok(new { success = true });
            });

            // API: Cập nhật / Sửa thông tin thí sinh
            app.MapPost("/api/thisinh/update", async (ThisinhUpdateDto dto, ApplicationDbContext context) =>
            {
                var sv = await context.SinhViens.FirstOrDefaultAsync(s => s.MaSinhVien == dto.MaSinhVien);
                if (sv == null) return Results.NotFound(new { success = false, message = "Không tìm thấy thí sinh." });

                if (!string.IsNullOrWhiteSpace(dto.HoTen)) sv.HoTen = dto.HoTen.Trim();
                if (!string.IsNullOrWhiteSpace(dto.SoCccd)) sv.SoCccd = dto.SoCccd.Trim();
                if (dto.NgaySinh.HasValue) sv.NgaySinh = dto.NgaySinh.Value;
                if (!string.IsNullOrWhiteSpace(dto.Lop)) sv.Lop = dto.Lop.Trim();
                if (!string.IsNullOrWhiteSpace(dto.Khoa)) sv.Khoa = dto.Khoa.Trim();
                if (!string.IsNullOrWhiteSpace(dto.Email)) sv.Email = dto.Email.Trim();
                if (!string.IsNullOrWhiteSpace(dto.SoDienThoai)) sv.SoDienThoai = dto.SoDienThoai.Trim();

                context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    ThoiGian = DateTime.Now,
                    TenDangNhap = "admin_khaothi",
                    HoTen = "TS. Trần Quang Hưng",
                    HanhDong = "Cập nhật thí sinh",
                    DoiTuong = sv.MaSinhVien,
                    ChiTiet = $"Cập nhật hồ sơ thí sinh {sv.HoTen} (MSSV: {sv.MaSinhVien}, CCCD: {sv.SoCccd}, Lớp: {sv.Lop}).",
                    DiaChiIp = "127.0.0.1",
                    MaHash = Guid.NewGuid().ToString("N")
                });

                await context.SaveChangesAsync();
                return Results.Ok(new { success = true });
            });

            // API: Quản lý Đợt thi
            app.MapGet("/api/dotthi/all", async (ApplicationDbContext context) =>
            {
                var list = await context.DotNops
                    .OrderByDescending(d => d.NgayBatDau)
                    .Select(d => new
                    {
                        id = d.Id,
                        tenDot = d.TenDot,
                        ngayBatDau = d.NgayBatDau.ToString("dd/MM/yyyy"),
                        ngayKetThuc = d.NgayKetThuc.ToString("dd/MM/yyyy"),
                        dangMo = d.DangMo,
                        ghiChu = d.GhiChu,
                        soHoSo = context.ChungChis.Count(c => c.DotNopId == d.Id)
                    })
                    .ToListAsync();

                return Results.Ok(list);
            });

            app.MapPost("/api/dotthi/create", async (DotNopChungChi dot, ApplicationDbContext context) =>
            {
                context.DotNops.Add(dot);
                await context.SaveChangesAsync();
                return Results.Ok(new { success = true });
            });

            app.MapPost("/api/dotthi/toggle", async (int id, ApplicationDbContext context) =>
            {
                var d = await context.DotNops.FindAsync(id);
                if (d == null) return Results.NotFound();
                d.DangMo = !d.DangMo;
                await context.SaveChangesAsync();
                return Results.Ok(new { success = true, dangMo = d.DangMo });
            });

            // API: Đăng nhập xác thực Cán bộ / Quản trị viên
            app.MapPost("/api/auth/login", async (LoginRequestDto dto, ApplicationDbContext context) =>
            {
                if (string.IsNullOrWhiteSpace(dto.TenDangNhap) || string.IsNullOrWhiteSpace(dto.MatKhau))
                    return Results.BadRequest(new { success = false, message = "Vui lòng nhập tên đăng nhập và mật khẩu." });

                var username = dto.TenDangNhap.Trim().ToLower();
                var tk = await context.TaiKhoans.FirstOrDefaultAsync(t => t.TenDangNhap.ToLower() == username);
                if (tk == null || tk.MatKhauHash != dto.MatKhau.Trim())
                    return Results.BadRequest(new { success = false, message = "Tên đăng nhập hoặc mật khẩu không chính xác." });

                if (!tk.DaKichHoat)
                    return Results.BadRequest(new { success = false, message = "Tài khoản hiện đang bị tạm khóa. Vui lòng liên hệ Quản trị viên cấp cao." });

                if (tk.VaiTro == VaiTro.SinhVien)
                    return Results.BadRequest(new { success = false, message = "Tài khoản sinh viên không có quyền truy cập Cổng quản trị Admin Portal. Sinh viên vui lòng tra cứu văn bằng tại Cổng tra cứu công khai ngoài trang chủ." });

                // Ghi nhật ký đăng nhập hệ thống
                try
                {
                    context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        ThoiGian = DateTime.Now,
                        TenDangNhap = tk.TenDangNhap,
                        HoTen = tk.HoTen,
                        HanhDong = "Đăng nhập hệ thống",
                        DoiTuong = "Admin Portal",
                        ChiTiet = $"Cán bộ {tk.HoTen} (Vai trò: {tk.VaiTro}) đăng nhập thành công vào Cổng Quản trị Admin.",
                        DiaChiIp = "127.0.0.1",
                        MaHash = Guid.NewGuid().ToString("N")
                    });
                    await context.SaveChangesAsync();
                }
                catch { }

                return Results.Ok(new
                {
                    success = true,
                    user = new
                    {
                        id = tk.Id,
                        tenDangNhap = tk.TenDangNhap,
                        hoTen = tk.HoTen,
                        vaiTro = tk.VaiTro.ToString(),
                        email = tk.Email,
                        soDienThoai = tk.SoDienThoai
                    }
                });
            });

            // API: Quản lý Tài khoản (Chỉ cán bộ & quản trị viên, không có sinh viên)
            app.MapGet("/api/taikhoan/all", async (ApplicationDbContext context) =>
            {
                var list = await context.TaiKhoans
                    .Where(t => t.VaiTro != VaiTro.SinhVien)
                    .OrderBy(t => t.VaiTro)
                    .ThenBy(t => t.TenDangNhap)
                    .Select(t => new
                    {
                        id = t.Id,
                        tenDangNhap = t.TenDangNhap,
                        matKhau = t.MatKhauHash,
                        hoTen = t.HoTen,
                        email = t.Email,
                        soDienThoai = t.SoDienThoai,
                        vaiTro = t.VaiTro.ToString(),
                        daKichHoat = t.DaKichHoat,
                        trangThai = t.DaKichHoat ? "Hoạt động" : "Tạm khóa"
                    })
                    .ToListAsync();
                return Results.Ok(list);
            });

            app.MapPost("/api/taikhoan/create", async (TaiKhoan tk, ApplicationDbContext context) =>
            {
                if (string.IsNullOrWhiteSpace(tk.TenDangNhap))
                    return Results.BadRequest(new { success = false, message = "Tên đăng nhập không được trống." });

                if (tk.VaiTro == VaiTro.SinhVien)
                    return Results.BadRequest(new { success = false, message = "Trang quản trị Admin chỉ quản lý tài khoản Cán bộ & Quản trị viên, không cấp tài khoản cho Sinh viên." });

                if (await context.TaiKhoans.AnyAsync(t => t.TenDangNhap.ToLower() == tk.TenDangNhap.Trim().ToLower()))
                    return Results.BadRequest(new { success = false, message = "Tên đăng nhập đã tồn tại trong hệ thống." });

                if (string.IsNullOrWhiteSpace(tk.MatKhauHash))
                    tk.MatKhauHash = "123456";

                context.TaiKhoans.Add(tk);
                context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    ThoiGian = DateTime.Now,
                    TenDangNhap = "admin_khaothi",
                    HoTen = "TS. Trần Quang Hưng",
                    HanhDong = "Tạo tài khoản",
                    DoiTuong = tk.TenDangNhap,
                    ChiTiet = $"Tạo tài khoản cán bộ mới: {tk.HoTen} ({tk.TenDangNhap}), vai trò: {tk.VaiTro}.",
                    DiaChiIp = "127.0.0.1",
                    MaHash = Guid.NewGuid().ToString("N")
                });
                await context.SaveChangesAsync();
                return Results.Ok(new { success = true });
            });

            app.MapPost("/api/taikhoan/update", async (TaiKhoanUpdateDto dto, ApplicationDbContext context) =>
            {
                var tk = await context.TaiKhoans.FindAsync(dto.Id);
                if (tk == null)
                    return Results.NotFound(new { success = false, message = "Không tìm thấy tài khoản người dùng." });

                if (!string.IsNullOrWhiteSpace(dto.HoTen)) tk.HoTen = dto.HoTen;
                if (!string.IsNullOrWhiteSpace(dto.Email)) tk.Email = dto.Email;
                if (!string.IsNullOrWhiteSpace(dto.SoDienThoai)) tk.SoDienThoai = dto.SoDienThoai;
                if (!string.IsNullOrWhiteSpace(dto.MatKhau)) tk.MatKhauHash = dto.MatKhau;
                if (Enum.TryParse<VaiTro>(dto.VaiTro, out var parsedRole))
                {
                    if (parsedRole == VaiTro.SinhVien)
                        return Results.BadRequest(new { success = false, message = "Không thể chuyển tài khoản Admin sang vai trò Sinh viên." });
                    tk.VaiTro = parsedRole;
                }
                if (dto.DaKichHoat.HasValue) tk.DaKichHoat = dto.DaKichHoat.Value;

                context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    ThoiGian = DateTime.Now,
                    TenDangNhap = "admin_khaothi",
                    HoTen = "TS. Trần Quang Hưng",
                    HanhDong = "Cập nhật phân quyền",
                    DoiTuong = tk.TenDangNhap,
                    ChiTiet = $"Cập nhật quyền và thông tin tài khoản {tk.TenDangNhap} (Vai trò: {tk.VaiTro}, Mật khẩu: {tk.MatKhauHash}, Trạng thái: {(tk.DaKichHoat ? "Hoạt động" : "Tạm khóa")}).",
                    DiaChiIp = "127.0.0.1",
                    MaHash = Guid.NewGuid().ToString("N")
                });

                await context.SaveChangesAsync();
                return Results.Ok(new { success = true, message = "Cập nhật thông tin tài khoản thành công!" });
            });

            // API: Tiếp nhận khiếu nại / hỗ trợ & tự động gửi mail về cho Hội đồng Khảo thí
            app.MapPost("/api/lienhe/submit", async (YeuCauHoTro yc, ApplicationDbContext context, IEmailService emailService, IConfiguration config) =>
            {
                // Đảm bảo bảng YeuCauHoTros luôn tồn tại trong SQLite database
                try
                {
                    await context.Database.ExecuteSqlRawAsync(@"CREATE TABLE IF NOT EXISTS YeuCauHoTros (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        HoTen TEXT NOT NULL,
                        SoCccd TEXT NULL,
                        SoHieuChungChi TEXT NULL,
                        SoDienThoai TEXT NULL,
                        Email TEXT NULL,
                        NoiDung TEXT NOT NULL,
                        NgayGui TEXT NOT NULL,
                        TrangThai TEXT NULL
                    );");
                }
                catch { }

                yc.NgayGui = DateTime.Now;
                yc.TrangThai = "Chờ xử lý";
                context.YeuCauHoTros.Add(yc);
                await context.SaveChangesAsync();

                var maPhieu = $"#YC-2026-{yc.Id:D4}";
                var councilEmail = config["EmailSettings:CouncilEmail"] ?? "nguyenntiennhungg280306@gmail.com";

                // Soạn email gửi về cho Hội đồng Khảo thí
                var bodyTextCouncil = $"HỘI ĐỒNG KHẢO THÍ & ĐẢM BẢO CHẤT LƯỢNG - TIẾP NHẬN THẮC MẮC/KHIẾU NẠI VĂN BẰNG\n" +
                                      $"================================================================================\n" +
                                      $"Mã phiếu tiếp nhận : {maPhieu}\n" +
                                      $"Thời gian gửi       : {yc.NgayGui:dd/MM/yyyy HH:mm:ss}\n\n" +
                                      $"THÔNG TIN THÍ SINH GỬI YÊU CẦU:\n" +
                                      $"- Họ và tên         : {yc.HoTen}\n" +
                                      $"- Số CCCD/Hộ chiếu  : {yc.SoCccd}\n" +
                                      $"- Số hiệu chứng chỉ : {(string.IsNullOrWhiteSpace(yc.SoHieuChungChi) ? "Chưa cung cấp" : yc.SoHieuChungChi)}\n" +
                                      $"- Số điện thoại     : {yc.SoDienThoai}\n" +
                                      $"- Email liên hệ     : {yc.Email}\n\n" +
                                      $"NỘI DUNG THẮC MẮC / KHIẾU NẠI:\n" +
                                      $"{yc.NoiDung}\n\n" +
                                      $"--------------------------------------------------------------------------------\n" +
                                      $"Hệ thống Cổng thông tin Khảo thí & Cấp phát Bằng cấp Chứng chỉ";

                var bodyHtmlCouncil = $@"
                <div style='font-family: Arial, sans-serif; max-width: 680px; margin: auto; padding: 25px; border: 1px solid #cbd5e1; border-radius: 12px; background-color: #ffffff;'>
                    <div style='text-align: center; border-bottom: 2px solid #1E3A8A; padding-bottom: 15px;'>
                        <h2 style='color: #1E3A8A; margin: 0; text-transform: uppercase;'>HỘI ĐỒNG KHẢO THÍ &amp; ĐẢM BẢO CHẤT LƯỢNG</h2>
                        <p style='color: #64748b; font-size: 13px; margin: 5px 0 0 0;'>THÔNG BÁO TIẾP NHẬN THẮC MẮC / KHIẾU NẠI VĂN BẰNG TỪ CỔNG TRA CỨU</p>
                    </div>
                    <div style='padding: 20px 0;'>
                        <div style='background-color: #eff6ff; border-left: 4px solid #1E3A8A; padding: 12px 16px; border-radius: 6px; margin-bottom: 20px;'>
                            <span style='font-size: 14px; color: #1e40af;'>Kính gửi <strong>Hội đồng Khảo thí</strong>, hệ thống vừa tiếp nhận một yêu cầu thắc mắc/đính chính mới từ cổng thông tin sinh viên với mã phiếu: <strong style='font-size: 16px; color: #dc2626;'>{maPhieu}</strong>.</span>
                        </div>

                        <div style='background-color: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 16px; margin-bottom: 20px;'>
                            <h4 style='color: #1e3a8a; margin-top: 0; margin-bottom: 12px; font-size: 14px; text-transform: uppercase;'>👤 Thông tin thí sinh gửi yêu cầu:</h4>
                            <table style='width: 100%; font-size: 13px; line-height: 1.8; color: #334155;'>
                                <tr><td style='width: 180px; font-weight: bold;'>Họ và tên thí sinh:</td><td style='color: #0f172a; font-weight: bold; text-transform: uppercase;'>{yc.HoTen}</td></tr>
                                <tr><td style='font-weight: bold;'>Số CCCD / Hộ chiếu:</td><td style='font-family: monospace; font-size: 14px; color: #0284c7;'>{yc.SoCccd}</td></tr>
                                <tr><td style='font-weight: bold;'>Số hiệu chứng chỉ:</td><td style='font-family: monospace; font-size: 14px; font-weight: bold;'>{(string.IsNullOrWhiteSpace(yc.SoHieuChungChi) ? "Không có / Chưa cung cấp" : yc.SoHieuChungChi)}</td></tr>
                                <tr><td style='font-weight: bold;'>Số điện thoại liên hệ:</td><td><a href='tel:{yc.SoDienThoai}' style='color: #1e40af; text-decoration: none;'>{yc.SoDienThoai}</a></td></tr>
                                <tr><td style='font-weight: bold;'>Email thí sinh:</td><td><a href='mailto:{yc.Email}' style='color: #1e40af; text-decoration: none;'>{yc.Email}</a></td></tr>
                                <tr><td style='font-weight: bold;'>Thời gian gửi:</td><td>{yc.NgayGui:dd/MM/yyyy HH:mm:ss}</td></tr>
                            </table>
                        </div>

                        <div style='background-color: #fffbeb; border: 1px solid #fde68a; border-radius: 8px; padding: 16px; margin-bottom: 20px;'>
                            <h4 style='color: #92400e; margin-top: 0; margin-bottom: 10px; font-size: 14px; text-transform: uppercase;'>📝 Nội dung thắc mắc / đề nghị giải quyết:</h4>
                            <div style='background-color: #ffffff; border: 1px dashed #f59e0b; border-radius: 6px; padding: 12px; font-size: 13px; color: #1f2937; line-height: 1.6; white-space: pre-wrap;'>{System.Net.WebUtility.HtmlEncode(yc.NoiDung)}</div>
                        </div>

                        <div style='background-color: #f1f5f9; padding: 12px 16px; border-radius: 6px; font-size: 12px; color: #475569;'>
                            <strong>📌 Hướng dẫn xử lý cho Cán bộ Hội đồng:</strong>
                            <ul style='margin: 6px 0 0 0; padding-left: 20px;'>
                                <li>Đăng nhập Cổng quản trị phân hệ Cán bộ Khảo thí để tra cứu hồ sơ gốc đối soát.</li>
                                <li>Phản hồi trực tiếp tới thí sinh qua địa chỉ email: <strong>{yc.Email}</strong> hoặc số điện thoại <strong>{yc.SoDienThoai}</strong>.</li>
                            </ul>
                        </div>
                    </div>
                    <div style='border-top: 1px solid #e2e8f0; padding-top: 15px; font-size: 11px; color: #94a3b8; text-align: center;'>
                        <p style='margin: 0;'>Email thông báo tự động từ Hệ Thống Quản Lý Bằng Cấp Chứng Chỉ Ngoại Ngữ.</p>
                    </div>
                </div>";

                // 1. Gửi email tự động tới Hội đồng Khảo thí
                var councilResult = await emailService.SendEmailAsync(
                    councilEmail,
                    "Hội Đồng Khảo Thí & ĐBCL",
                    $"[Hội Đồng Khảo Thí] Tiếp nhận thắc mắc văn bằng {maPhieu} từ {yc.HoTen}",
                    bodyTextCouncil,
                    bodyHtmlCouncil
                );

                // 2. Gửi thư xác nhận tự động cho thí sinh (nếu có email)
                if (!string.IsNullOrWhiteSpace(yc.Email))
                {
                    var bodyTextStudent = $"Kính gửi bạn {yc.HoTen},\n\n" +
                                          $"Hệ thống đã tiếp nhận yêu cầu thắc mắc/đính chính văn bằng của bạn với mã phiếu: {maPhieu}.\n" +
                                          $"Nội dung yêu cầu đã được tự động chuyển tiếp tới Hội đồng Khảo thí ({councilEmail}) để kiểm tra và xử lý.\n" +
                                          $"Hội đồng sẽ phản hồi qua email hoặc số điện thoại {yc.SoDienThoai} của bạn trong 24h làm việc.\n\n" +
                                          $"Trân trọng,\nHội đồng Khảo thí & Đảm bảo chất lượng";

                    var bodyHtmlStudent = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; padding: 25px; border: 1px solid #cbd5e1; border-radius: 12px; background-color: #ffffff;'>
                        <div style='text-align: center; border-bottom: 2px solid #1E3A8A; padding-bottom: 12px;'>
                            <h3 style='color: #1E3A8A; margin: 0;'>CỔNG TRA CỨU VĂN BẰNG &amp; CHỨNG CHỈ NGOẠI NGỮ</h3>
                            <p style='color: #64748b; font-size: 12px; margin: 4px 0 0 0;'>XÁC NHẬN TIẾP NHẬN PHIẾU THẮC MẮC / KHIẾU NẠI</p>
                        </div>
                        <div style='padding: 20px 0;'>
                            <p>Kính gửi bạn <strong>{yc.HoTen}</strong>,</p>
                            <p>Hệ thống trân trọng xác nhận đã nhận được thắc mắc của bạn về văn bằng chứng chỉ:</p>
                            <div style='background-color: #f0fdf4; border: 1px solid #bbf7d0; padding: 14px; border-radius: 8px; margin: 15px 0;'>
                                <p style='margin: 4px 0;'>• <strong>Mã phiếu tiếp nhận:</strong> <span style='color: #15803d; font-family: monospace; font-size: 15px; font-weight: bold;'>{maPhieu}</span></p>
                                <p style='margin: 4px 0;'>• <strong>Số CCCD:</strong> {yc.SoCccd}</p>
                                <p style='margin: 4px 0;'>• <strong>Thời gian gửi:</strong> {yc.NgayGui:dd/MM/yyyy HH:mm:ss}</p>
                                <p style='margin: 4px 0;'>• <strong>Tình trạng:</strong> Đã chuyển tiếp trực tiếp tới Hội đồng Khảo thí (<span style='color: #1e40af;'>{councilEmail}</span>)</p>
                            </div>
                            <p style='font-size: 13px; color: #475569;'>Hội đồng Khảo thí đang tiến hành rà soát sổ gốc và sẽ phản hồi giải quyết thắc mắc qua email này hoặc liên hệ số điện thoại <strong>{yc.SoDienThoai}</strong> trong vòng 24 giờ làm việc.</p>
                        </div>
                        <div style='border-top: 1px solid #e2e8f0; padding-top: 12px; font-size: 11px; color: #94a3b8; text-align: center;'>
                            <p style='margin: 0;'>Hội Đồng Khảo Thí &amp; Đảm Bảo Chất Lượng Giáo Dục.</p>
                        </div>
                    </div>";

                    await emailService.SendEmailAsync(
                        yc.Email,
                        yc.HoTen,
                        $"[Xác nhận tiếp nhận] Phiếu thắc mắc văn bằng {maPhieu}",
                        bodyTextStudent,
                        bodyHtmlStudent
                    );
                }

                // Ghi nhật ký hệ thống (Audit Log)
                try
                {
                    context.NhatKyHeThongs.Add(new NhatKyHeThong
                    {
                        ThoiGian = DateTime.Now,
                        TenDangNhap = "sinhvien_online",
                        HoTen = yc.HoTen,
                        HanhDong = "Gửi thắc mắc trực tuyến",
                        DoiTuong = maPhieu,
                        ChiTiet = $"Thí sinh {yc.HoTen} (CCCD: {yc.SoCccd}) gửi thắc mắc văn bằng. Hệ thống đã tự động gửi email thông báo tới Hội đồng Khảo thí ({councilEmail}). Trạng thái gửi mail: {(councilResult.Success ? "Thành công" : "Đã lưu bản sao")}.",
                        DiaChiIp = "127.0.0.1",
                        MaHash = Guid.NewGuid().ToString("N")
                    });
                    await context.SaveChangesAsync();
                }
                catch { }

                return Results.Ok(new
                {
                    success = true,
                    maPhieu = maPhieu,
                    councilEmail = councilEmail,
                    emailSent = councilResult.Success,
                    message = councilResult.Message
                });
            });

            // API: Lấy nhật ký hệ thống (Audit Log - Chỉ dành riêng cho Quản trị viên Admin)
            app.MapGet("/api/audit/all", async (string? search, string? role, ApplicationDbContext context) =>
            {
                if (!string.IsNullOrWhiteSpace(role) && role.Trim().ToLower() != "admin")
                {
                    return Results.Json(new List<object>(), statusCode: 403);
                }

                var query = context.NhatKyHeThongs.AsQueryable();
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var s = search.Trim().ToLower();
                    query = query.Where(a => a.TenDangNhap.ToLower().Contains(s)
                                          || (a.HoTen != null && a.HoTen.ToLower().Contains(s))
                                          || a.HanhDong.ToLower().Contains(s)
                                          || (a.DoiTuong != null && a.DoiTuong.ToLower().Contains(s)));
                }
                var list = await query.OrderByDescending(a => a.ThoiGian)
                    .Select(a => new
                    {
                        id = a.Id,
                        thoiGian = a.ThoiGian.ToString("dd/MM/yyyy HH:mm:ss"),
                        tenDangNhap = a.TenDangNhap,
                        hoTen = a.HoTen ?? a.TenDangNhap,
                        hanhDong = a.HanhDong,
                        doiTuong = a.DoiTuong,
                        chiTiet = a.ChiTiet,
                        diaChiIp = a.DiaChiIp,
                        maHash = a.MaHash
                    })
                    .ToListAsync();
                return Results.Ok(list);
            });

            // API: Lấy chứng chỉ của sinh viên
            app.MapGet("/api/sinhvien/certs", async (string mssv, ApplicationDbContext context) =>
            {
                var certs = await context.ChungChis
                    .Include(c => c.LoaiChungChi)
                    .Where(c => c.MaSinhVien == mssv)
                    .OrderByDescending(c => c.NgayNop)
                    .Select(c => new
                    {
                        id = c.Id,
                        soHieu = c.SoHieuChungChi,
                        loai = c.LoaiChungChi != null ? c.LoaiChungChi.TenChungChi : "Khác",
                        loaiChungChi = c.LoaiChungChi != null ? c.LoaiChungChi.TenChungChi : "Khác",
                        diem = c.DiemSoHoacXepLoai,
                        diemSo = c.DiemSoHoacXepLoai,
                        hoiDong = c.HoiDongThi,
                        hoiDongThi = c.HoiDongThi,
                        ngayThi = c.NgayThiHoacCap.ToString("dd/MM/yyyy"),
                        ngayNop = c.NgayNop.ToString("dd/MM/yyyy"),
                        trangThaiCode = c.TrangThai.ToString(),
                        trangThai = c.TrangThai == TrangThaiDuyet.DaDuyet ? "Đã cấp" : (c.TrangThai == TrangThaiDuyet.ChoDuyet ? "Chờ duyệt" : "Thu hồi")
                    })
                    .ToListAsync();

                return Results.Ok(certs);
            });

            // ==========================================
            // API: QUẢN LÝ YÊU CẦU CẤP CHỨNG CHỈ BẢN CỨNG
            // ==========================================

            // Sinh viên gửi yêu cầu cấp bản cứng từ cổng tra cứu
            app.MapPost("/api/yeucau-bancung/create", async (YeuCauCapBanCungCreateDto dto, ApplicationDbContext context) =>
            {
                if (string.IsNullOrWhiteSpace(dto.SoHieu) || string.IsNullOrWhiteSpace(dto.HoTen) || string.IsNullOrWhiteSpace(dto.SoDienThoai) || string.IsNullOrWhiteSpace(dto.Email))
                {
                    return Results.BadRequest(new { success = false, message = "Vui lòng nhập đầy đủ họ tên, số điện thoại và email nhận thông báo." });
                }

                var cleanSoHieu = dto.SoHieu.Trim().ToUpper();
                var cert = await context.ChungChis.Include(c => c.SinhVien).Include(c => c.LoaiChungChi)
                    .FirstOrDefaultAsync(c => c.SoHieuChungChi.ToUpper() == cleanSoHieu);

                if (cert == null)
                {
                    return Results.BadRequest(new { success = false, message = "Không tìm thấy chứng chỉ tương ứng trong cơ sở dữ liệu để yêu cầu cấp bản cứng." });
                }

                if (cert.TrangThai == TrangThaiDuyet.TuChoi)
                {
                    return Results.BadRequest(new { success = false, message = "Chứng chỉ này đã bị thu hồi / hủy bỏ hiệu lực pháp lý, không được phép yêu cầu cấp bản cứng." });
                }

                var maYc = $"YC-BC-{DateTime.Now.Year}-{Random.Shared.Next(1000, 9999)}";
                var req = new YeuCauCapBanCung
                {
                    MaYeuCau = maYc,
                    ChungChiId = cert.Id,
                    MaSinhVien = !string.IsNullOrWhiteSpace(dto.MaSinhVien) ? dto.MaSinhVien : (cert.SinhVien?.MaSinhVien ?? "B21DCCN" + Random.Shared.Next(100, 999)),
                    HoTen = dto.HoTen.Trim(),
                    SoDienThoai = dto.SoDienThoai.Trim(),
                    Email = dto.Email.Trim(),
                    HinhThucNhan = !string.IsNullOrWhiteSpace(dto.HinhThucNhan) ? dto.HinhThucNhan : "Nhận trực tiếp tại trường",
                    DiaChiNhan = dto.DiaChiNhan,
                    GhiChu = dto.GhiChu,
                    NgayYeuCau = DateTime.Now,
                    TrangThai = "ChoDuyet"
                };

                context.YeuCauCapBanCungs.Add(req);

                context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    ThoiGian = DateTime.Now,
                    TenDangNhap = req.MaSinhVien,
                    HoTen = req.HoTen,
                    HanhDong = "Yêu cầu cấp bản cứng",
                    DoiTuong = cert.SoHieuChungChi,
                    ChiTiet = $"Sinh viên {req.HoTen} gửi yêu cầu cấp phôi bằng bản cứng cho chứng chỉ {cert.SoHieuChungChi} (Mã yêu cầu: {maYc}). Email: {req.Email}, SĐT: {req.SoDienThoai}.",
                    DiaChiIp = "127.0.0.1",
                    MaHash = Guid.NewGuid().ToString("N")
                });

                await context.SaveChangesAsync();
                return Results.Ok(new { success = true, maYeuCau = maYc, message = "Gửi yêu cầu cấp chứng chỉ bản cứng thành công!" });
            });

            // Lấy danh sách yêu cầu cấp bản cứng
            app.MapGet("/api/yeucau-bancung/all", async (string? search, string? status, ApplicationDbContext context) =>
            {
                var query = context.YeuCauCapBanCungs
                    .Include(y => y.ChungChi)
                        .ThenInclude(c => c!.LoaiChungChi)
                    .Include(y => y.ChungChi)
                        .ThenInclude(c => c!.SinhVien)
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
                {
                    query = query.Where(y => y.TrangThai == status);
                }

                if (!string.IsNullOrWhiteSpace(search))
                {
                    var kw = search.Trim().ToUpper();
                    query = query.Where(y => y.MaYeuCau.ToUpper().Contains(kw) ||
                                             y.HoTen.ToUpper().Contains(kw) ||
                                             y.SoDienThoai.Contains(kw) ||
                                             y.Email.ToUpper().Contains(kw) ||
                                             (y.ChungChi != null && y.ChungChi.SoHieuChungChi.ToUpper().Contains(kw)));
                }

                var list = await query.OrderByDescending(y => y.NgayYeuCau).ToListAsync();

                var result = list.Select(y => new
                {
                    id = y.Id,
                    maYeuCau = y.MaYeuCau,
                    chungChiId = y.ChungChiId,
                    soHieu = y.ChungChi?.SoHieuChungChi ?? "---",
                    loai = y.ChungChi?.LoaiChungChi?.TenChungChi ?? "VSTEP",
                    bac = y.ChungChi?.BacNgoaiNgu ?? "---",
                    diem = y.ChungChi?.DiemSoHoacXepLoai ?? "---",
                    hoTen = y.HoTen,
                    maSinhVien = y.MaSinhVien,
                    soDienThoai = y.SoDienThoai,
                    email = y.Email,
                    hinhThucNhan = y.HinhThucNhan,
                    diaChiNhan = y.DiaChiNhan,
                    ghiChu = y.GhiChu,
                    ngayYeuCau = y.NgayYeuCau.ToString("dd/MM/yyyy HH:mm"),
                    trangThai = y.TrangThai,
                    ngayHenLay = y.NgayHenLay?.ToString("dd/MM/yyyy"),
                    diaDiemHen = y.DiaDiemHen,
                    ghiChuDuyet = y.GhiChuDuyet,
                    daGuiEmailThongBao = y.DaGuiEmailThongBao,
                    ngayGuiEmail = y.NgayGuiEmail?.ToString("dd/MM/yyyy HH:mm"),
                    noiDungEmail = y.NoiDungEmail
                });

                return Results.Ok(result);
            });

            // Lấy KPI yêu cầu cấp bản cứng
            app.MapGet("/api/yeucau-bancung/kpi", async (ApplicationDbContext context) =>
            {
                var tong = await context.YeuCauCapBanCungs.CountAsync();
                var choDuyet = await context.YeuCauCapBanCungs.CountAsync(y => y.TrangThai == "ChoDuyet");
                var daDuyet = await context.YeuCauCapBanCungs.CountAsync(y => y.TrangThai == "DaDuyet");
                var daIn = await context.YeuCauCapBanCungs.CountAsync(y => y.TrangThai == "DaIn");
                return Results.Ok(new { tong, choDuyet, daDuyet, daIn });
            });

            // Admin duyệt yêu cầu cấp bản cứng & hẹn ngày lấy bằng & gửi email
            app.MapPost("/api/yeucau-bancung/approve", async (YeuCauCapBanCungApproveDto dto, ApplicationDbContext context, IEmailService emailService) =>
            {
                var req = await context.YeuCauCapBanCungs
                    .Include(y => y.ChungChi)
                        .ThenInclude(c => c!.LoaiChungChi)
                    .FirstOrDefaultAsync(y => y.Id == dto.Id);

                if (req == null) return Results.BadRequest(new { success = false, message = "Không tìm thấy yêu cầu cấp bản cứng." });

                var diaDiem = !string.IsNullOrWhiteSpace(dto.DiaDiemHen) ? dto.DiaDiemHen : "Phòng Khảo thí & Quản lý Văn bằng (P.102 Nhà A1)";
                var ghiChu = !string.IsNullOrWhiteSpace(dto.GhiChuDuyet) ? dto.GhiChuDuyet : "Vui lòng mang theo bản gốc CCCD và Thẻ sinh viên khi đến nhận bằng.";

                req.TrangThai = "DaDuyet";
                req.NgayHenLay = dto.NgayHenLay;
                req.DiaDiemHen = diaDiem;
                req.GhiChuDuyet = ghiChu;
                req.NguoiDuyet = "admin_khaothi";
                req.NgayDuyet = DateTime.Now;

                var certLoai = req.ChungChi?.LoaiChungChi?.TenChungChi ?? "VSTEP";
                var certSoHieu = req.ChungChi?.SoHieuChungChi ?? "---";
                var certBac = req.ChungChi?.BacNgoaiNgu ?? "---";
                var certDiem = req.ChungChi?.DiemSoHoacXepLoai ?? "---";

                // Nội dung Email chính thức dạng văn bản thuần
                req.NoiDungEmail = $"[HỘI ĐỒNG KHẢO THÍ & ĐẢM BẢO CHẤT LƯỢNG]\n" +
                                  $"THÔNG BÁO: DUYỆT CẤP PHÔI CHỨNG CHỈ BẢN CỨNG & HẸN NGÀY NHẬN VĂN BẰNG\n" +
                                  $"--------------------------------------------------------------------------------\n" +
                                  $"Kính gửi thí sinh: {req.HoTen} (MSSV: {req.MaSinhVien})\n" +
                                  $"Số điện thoại: {req.SoDienThoai} | Email: {req.Email}\n\n" +
                                  $"Hội đồng Khảo thí trân trọng thông báo: Yêu cầu cấp bản cứng phôi chứng chỉ ngoại ngữ của bạn đã được PHÊ DUYỆT.\n\n" +
                                  $"THÔNG TIN CHỨNG CHỈ:\n" +
                                  $"- Loại chứng chỉ: {certLoai}\n" +
                                  $"- Số hiệu chứng chỉ: {certSoHieu}\n" +
                                  $"- Bậc trình độ: {certBac} | Điểm số: {certDiem}\n\n" +
                                  $"LỊCH HẸN BÀN GIAO BẰNG BẢN CỨNG:\n" +
                                  $"- Ngày hẹn nhận bằng: {dto.NgayHenLay:dd/MM/yyyy}\n" +
                                  $"- Thời gian: 08:30 - 11:30 & 14:00 - 16:30 (Giờ hành chính)\n" +
                                  $"- Địa điểm: {diaDiem}\n" +
                                  $"- Hướng dẫn / Ghi chú: {ghiChu}\n\n" +
                                  $"LƯU Ý QUAN TRỌNG:\n" +
                                  $"1. Thí sinh phải xuất trình Căn cước công dân gốc để đối soát và ký vào Sổ gốc cấp phát văn bằng.\n" +
                                  $"2. Trường hợp nhận thay phải có Giấy ủy quyền hợp pháp có công chứng/chứng thực.\n\n" +
                                  $"Trân trọng,\nHội đồng Khảo thí & Quản lý Chất lượng Giáo dục";

                // Nội dung Email HTML định dạng đẹp
                var htmlBody = $@"
                <div style='font-family: Arial, sans-serif; max-width: 650px; margin: auto; padding: 25px; border: 1px solid #cbd5e1; border-radius: 12px; background-color: #ffffff;'>
                    <div style='text-align: center; border-bottom: 2px solid #1E3A8A; padding-bottom: 15px;'>
                        <h2 style='color: #1E3A8A; margin: 0; text-transform: uppercase;'>HỘI ĐỒNG KHẢO THÍ &amp; ĐẢM BẢO CHẤT LƯỢNG</h2>
                        <p style='color: #64748b; font-size: 13px; margin: 5px 0 0 0;'>CỔNG TRA CỨU &amp; CẤP PHÁT CHỨNG CHỈ NGOẠI NGỮ QUỐC GIA</p>
                    </div>
                    <div style='padding: 20px 0;'>
                        <p style='font-size: 15px;'>Kính gửi thí sinh <strong>{req.HoTen}</strong> (Mã SV: <strong>{req.MaSinhVien}</strong>),</p>
                        <p style='color: #334155; line-height: 1.6;'>Hội đồng Khảo thí trân trọng thông báo: Yêu cầu cấp bản cứng phôi chứng chỉ ngoại ngữ mã <strong>{req.MaYeuCau}</strong> của bạn đã được <strong>PHÊ DUYỆT</strong> thành công.</p>
                        
                        <div style='background-color: #f8fafc; border-left: 4px solid #10b981; padding: 15px; border-radius: 6px; margin: 20px 0;'>
                            <h4 style='color: #065f46; margin-top: 0;'>THÔNG TIN CHỨNG CHỈ ĐƯỢC CẤP:</h4>
                            <p style='margin: 4px 0;'>• <strong>Loại chứng chỉ:</strong> {certLoai}</p>
                            <p style='margin: 4px 0;'>• <strong>Số hiệu chứng chỉ:</strong> {certSoHieu}</p>
                            <p style='margin: 4px 0;'>• <strong>Trình độ / Điểm số:</strong> {certBac} ({certDiem})</p>
                        </div>

                        <div style='background-color: #eff6ff; border: 1px solid #bfdbfe; padding: 15px; border-radius: 8px; margin: 20px 0;'>
                            <h4 style='color: #1e40af; margin-top: 0;'>LỊCH HẸN NHẬN BẰNG BẢN CỨNG:</h4>
                            <p style='margin: 6px 0; font-size: 16px; color: #1e3a8a;'>📅 <strong>Ngày hẹn:</strong> <span style='background-color: #fef08a; padding: 2px 6px; border-radius: 4px; font-weight: bold;'>{dto.NgayHenLay:dd/MM/yyyy}</span></p>
                            <p style='margin: 6px 0;'>⏰ <strong>Khung giờ:</strong> 08:30 - 11:30 &amp; 14:00 - 16:30 (Giờ hành chính)</p>
                            <p style='margin: 6px 0;'>📍 <strong>Địa điểm nhận bằng:</strong> {diaDiem}</p>
                            <p style='margin: 6px 0;'>📝 <strong>Hướng dẫn / Ghi chú:</strong> {ghiChu}</p>
                        </div>

                        <p style='font-size: 13px; color: #dc2626;'><strong>Lưu ý:</strong> Vui lòng mang theo bản gốc Căn cước công dân và Thẻ sinh viên để đối soát và ký nhận vào sổ gốc lưu trữ.</p>
                    </div>
                    <div style='border-top: 1px solid #e2e8f0; padding-top: 15px; font-size: 12px; color: #64748b; text-align: center;'>
                        <p style='margin: 0;'>Email này được tạo và gửi tự động từ Hệ thống Quản lý Bằng cấp Chứng chỉ.</p>
                    </div>
                </div>";

                // Thực hiện gửi email trực tiếp qua EmailService
                var emailResult = await emailService.SendEmailAsync(
                    req.Email ?? "",
                    req.HoTen ?? "Thí sinh",
                    $"[Hội Đồng Khảo Thí] Giấy hẹn nhận bằng chứng chỉ bản cứng - Mã YC: {req.MaYeuCau}",
                    req.NoiDungEmail,
                    htmlBody
                );

                req.DaGuiEmailThongBao = emailResult.Success;
                req.NgayGuiEmail = DateTime.Now;

                context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    ThoiGian = DateTime.Now,
                    TenDangNhap = "admin_khaothi",
                    HoTen = "TS. Trần Quang Hưng",
                    HanhDong = "Duyệt cấp bản cứng & Hẹn ngày",
                    DoiTuong = req.MaYeuCau,
                    ChiTiet = $"Phê duyệt yêu cầu {req.MaYeuCau} cho thí sinh {req.HoTen}. Email ({req.Email}): {(emailResult.Success ? "Đã gửi thành công qua SMTP" : emailResult.Message)}.",
                    DiaChiIp = "127.0.0.1",
                    MaHash = Guid.NewGuid().ToString("N")
                });

                await context.SaveChangesAsync();

                return Results.Ok(new
                {
                    success = true,
                    email = req.Email,
                    emailSent = emailResult.Success,
                    emailMessage = emailResult.Message,
                    emailContent = req.NoiDungEmail,
                    message = emailResult.Success
                        ? $"Đã duyệt yêu cầu và gửi email hẹn ngày lấy bằng trực tiếp đến {req.Email}!"
                        : $"Đã duyệt thành công. {emailResult.Message}"
                });
            });

            // Từ chối cấp bản cứng
            app.MapPost("/api/yeucau-bancung/reject", async (HttpContext ctx, ApplicationDbContext context) =>
            {
                int id = 0;
                string reason = "Thông tin không chính xác hoặc phôi đang tạm ngưng cấp";
                if (int.TryParse(ctx.Request.Query["id"], out int qId)) id = qId;
                if (!string.IsNullOrEmpty(ctx.Request.Query["lyDo"])) reason = ctx.Request.Query["lyDo"]!;

                var req = await context.YeuCauCapBanCungs.FindAsync(id);
                if (req == null) return Results.BadRequest(new { success = false, message = "Không tìm thấy yêu cầu." });

                req.TrangThai = "TuChoi";
                req.GhiChuDuyet = reason;
                req.NguoiDuyet = "admin_khaothi";
                req.NgayDuyet = DateTime.Now;

                context.NhatKyHeThongs.Add(new NhatKyHeThong
                {
                    ThoiGian = DateTime.Now,
                    TenDangNhap = "admin_khaothi",
                    HoTen = "TS. Trần Quang Hưng",
                    HanhDong = "Từ chối cấp bản cứng",
                    DoiTuong = req.MaYeuCau,
                    ChiTiet = $"Từ chối yêu cầu {req.MaYeuCau} của {req.HoTen}. Lý do: {reason}",
                    DiaChiIp = "127.0.0.1",
                    MaHash = Guid.NewGuid().ToString("N")
                });

                await context.SaveChangesAsync();
                return Results.Ok(new { success = true });
            });

            // Đánh dấu đã in chứng chỉ
            app.MapPost("/api/yeucau-bancung/mark-printed", async (HttpContext ctx, ApplicationDbContext context) =>
            {
                int id = 0;
                if (int.TryParse(ctx.Request.Query["id"], out int qId)) id = qId;

                var req = await context.YeuCauCapBanCungs.FindAsync(id);
                if (req == null) return Results.BadRequest(new { success = false, message = "Không tìm thấy yêu cầu." });

                req.TrangThai = "DaIn";
                await context.SaveChangesAsync();
                return Results.Ok(new { success = true });
            });

            await app.RunAsync();
        }

        public static (string diemSo, string bac) CalculateScoreAndGrade(string loaiChungChi, string diemNghe, string diemDoc, string diemViet, string diemNoi, string? currentDiemSo = null, string? currentBac = null)
        {
            var tName = (loaiChungChi ?? "").ToUpper();
            double.TryParse(diemNghe, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var ln);
            double.TryParse(diemDoc, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var rn);
            double.TryParse(diemViet, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var wn);
            double.TryParse(diemNoi, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var sn);

            string calcDiemSo;
            string calcBac;

            if (tName.Contains("TOEIC"))
            {
                var total = Math.Round(ln + rn);
                calcDiemSo = total.ToString();
                if (total >= 855) calcBac = "Bậc 5 / C1 (855 - 990)";
                else if (total >= 655) calcBac = "Bậc 4 / B2 (655 - 850)";
                else if (total >= 455) calcBac = "Bậc 3 / B1 (455 - 650)";
                else if (total >= 255) calcBac = "Bậc 2 / A2 (255 - 450)";
                else calcBac = "Bậc 1 / A1 (< 255)";
            }
            else if (tName.Contains("IELTS"))
            {
                var avg = (ln + rn + wn + sn) / 4.0;
                var floor = Math.Floor(avg);
                var dec = avg - floor;
                var rounded = dec >= 0.75 ? floor + 1.0 : (dec >= 0.25 ? floor + 0.5 : floor);
                calcDiemSo = rounded.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                if (rounded >= 8.5) calcBac = "Band 8.5 - 9.0 (C2)";
                else if (rounded >= 7.0) calcBac = "Band 7.0 - 8.0 (C1)";
                else if (rounded >= 5.5) calcBac = "Band 5.5 - 6.5 (B2)";
                else if (rounded >= 4.0) calcBac = "Band 4.0 - 5.0 (B1)";
                else calcBac = "Band < 4.0 (A2)";
            }
            else if (tName.Contains("JLPT"))
            {
                var total = Math.Round(ln + rn + wn + sn);
                calcDiemSo = total.ToString();
                if (total >= 120) calcBac = "N1 (Cao cấp - C1)";
                else if (total >= 100) calcBac = "N2 (Trung cấp cao - B2)";
                else if (total >= 95) calcBac = "N3 (Trung cấp - B1)";
                else if (total >= 90) calcBac = "N4 (Sơ cấp cao - A2)";
                else calcBac = "N5 (Sơ cấp - A1)";
            }
            else if (tName.Contains("HSK"))
            {
                var total = Math.Round(ln + rn + wn + sn);
                calcDiemSo = total.ToString();
                if (total >= 250) calcBac = "HSK 6 (C2)";
                else if (total >= 210) calcBac = "HSK 5 (C1)";
                else if (total >= 180) calcBac = "HSK 4 (B2)";
                else if (total >= 150) calcBac = "HSK 3 (B1)";
                else calcBac = "HSK 2 (A2)";
            }
            else // VSTEP mặc định
            {
                var avg = (ln + rn + wn + sn) / 4.0;
                var floor = Math.Floor(avg);
                var dec = avg - floor;
                var rounded = dec >= 0.75 ? floor + 1.0 : (dec >= 0.25 ? floor + 0.5 : floor);
                calcDiemSo = rounded.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                if (rounded >= 8.5) calcBac = "Bậc 5 / C1 (VSTEP)";
                else if (rounded >= 6.0) calcBac = "Bậc 4 / B2 (VSTEP)";
                else if (rounded >= 4.0) calcBac = "Bậc 3 / B1 (VSTEP)";
                else if (rounded >= 2.0) calcBac = "Bậc 2 / A2 (VSTEP)";
                else calcBac = "Dưới B1 (Không đạt)";
            }

            var finalDiemSo = !string.IsNullOrWhiteSpace(currentDiemSo) && currentDiemSo != "0" ? currentDiemSo : calcDiemSo;
            var finalBac = !string.IsNullOrWhiteSpace(currentBac) ? currentBac : calcBac;
            return (finalDiemSo, finalBac);
        }
    }

    public record CertActionDto(int? Id, string? LyDo);
    public record ChungChiCreateDto(string MaSinhVien, string HoTen, string? SoCccd, string LoaiChungChi, string DiemSo, string? Bac, string? SoHieu, DateTime? NgayCap, string DiemNghe, string DiemDoc, string DiemViet, string DiemNoi, string? HoiDongThi);
    public record ChungChiUpdateDto(int Id, string? SoHieu, string? MaSinhVien, string? HoTen, string? SoCccd, string? LoaiChungChi, string? Bac, string? DiemNghe, string? DiemDoc, string? DiemViet, string? DiemNoi, string? DiemSo, DateTime? NgayCap, string? HoiDongThi);
    public record ChungChiImportDto(string MaSinhVien, string HoTen, string? SoCccd, DateTime? NgaySinh, string? Lop, string LoaiChungChi, string DiemSo, string? Bac, string? SoHieu, string DiemNghe, string DiemDoc, string DiemViet, string DiemNoi, DateTime? NgayCap, string? HoiDongThi);
    public record ThisinhUpdateDto(string MaSinhVien, string HoTen, string? SoCccd, DateTime? NgaySinh, string? Lop, string? Khoa, string? Email, string? SoDienThoai);
    public record LoginRequestDto(string TenDangNhap, string MatKhau);
    public record TaiKhoanUpdateDto(int Id, string? HoTen, string? Email, string? SoDienThoai, string? VaiTro, string? MatKhau, bool? DaKichHoat);
    public record YeuCauCapBanCungCreateDto(string SoHieu, string HoTen, string? MaSinhVien, string SoDienThoai, string Email, string? HinhThucNhan, string? DiaChiNhan, string? GhiChu);
    public record YeuCauCapBanCungApproveDto(int Id, DateTime NgayHenLay, string? DiaDiemHen, string? GhiChuDuyet);
}
