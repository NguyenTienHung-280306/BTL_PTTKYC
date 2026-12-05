using Microsoft.EntityFrameworkCore;
using QuanLyBangCapChungChi.Enums;
using QuanLyBangCapChungChi.Models;

namespace QuanLyBangCapChungChi.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(ApplicationDbContext context)
        {
            // Tự động tạo bảng nếu chưa có
            await context.Database.EnsureCreatedAsync();

            // Tự động đồng bộ schema mới cho SQLite nếu CSDL cũ đã tồn tại từ trước
            await EnsureColumnExistsAsync(context, "TaiKhoans", "SoDienThoai", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "TaiKhoans", "HoTen", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "TaiKhoans", "Email", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "TaiKhoans", "VaiTro", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "TaiKhoans", "DaKichHoat", "INTEGER NOT NULL DEFAULT 1");
            await EnsureColumnExistsAsync(context, "TaiKhoans", "TrangThai", "TEXT NULL");

            await EnsureColumnExistsAsync(context, "ChungChis", "DiemNghe", "TEXT NULL DEFAULT '---'");
            await EnsureColumnExistsAsync(context, "ChungChis", "DiemDoc", "TEXT NULL DEFAULT '---'");
            await EnsureColumnExistsAsync(context, "ChungChis", "DiemViet", "TEXT NULL DEFAULT '---'");
            await EnsureColumnExistsAsync(context, "ChungChis", "DiemNoi", "TEXT NULL DEFAULT '---'");
            await EnsureColumnExistsAsync(context, "ChungChis", "SoVaoSo", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "ChungChis", "BacNgoaiNgu", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "ChungChis", "GhiChuTuChoi", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "ChungChis", "NguoiDuyetId", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "ChungChis", "NgayDuyet", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "ChungChis", "MaHashSha256", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "ChungChis", "FileDinhKemUrl", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "ChungChis", "HoiDongThi", "TEXT NULL");

            await EnsureColumnExistsAsync(context, "NhatKyHeThongs", "HoTen", "TEXT NULL");

            // Đảm bảo bảng YeuCauHoTros có đầy đủ cột
            await EnsureColumnExistsAsync(context, "YeuCauHoTros", "SoCccd", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "YeuCauHoTros", "SoHieuChungChi", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "YeuCauHoTros", "SoDienThoai", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "YeuCauHoTros", "Email", "TEXT NULL");
            await EnsureColumnExistsAsync(context, "YeuCauHoTros", "TrangThai", "TEXT NULL DEFAULT 'Chờ xử lý'");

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

                await context.Database.ExecuteSqlRawAsync(@"CREATE TABLE IF NOT EXISTS NhatKyHeThongs (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ThoiGian TEXT NOT NULL,
                    TenDangNhap TEXT NOT NULL,
                    HoTen TEXT NULL,
                    HanhDong TEXT NOT NULL,
                    DoiTuong TEXT NULL,
                    ChiTiet TEXT NULL,
                    DiaChiIp TEXT NULL,
                    MaHash TEXT NULL
                );");

                await context.Database.ExecuteSqlRawAsync(@"CREATE TABLE IF NOT EXISTS YeuCauCapBanCungs (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    MaYeuCau TEXT NOT NULL,
                    ChungChiId INTEGER NOT NULL,
                    MaSinhVien TEXT NULL,
                    HoTen TEXT NULL,
                    SoDienThoai TEXT NULL,
                    Email TEXT NULL,
                    HinhThucNhan TEXT NULL,
                    DiaChiNhan TEXT NULL,
                    GhiChu TEXT NULL,
                    NgayYeuCau TEXT NOT NULL,
                    TrangThai TEXT NOT NULL,
                    NgayHenLay TEXT NULL,
                    DiaDiemHen TEXT NULL,
                    GhiChuDuyet TEXT NULL,
                    NguoiDuyet TEXT NULL,
                    NgayDuyet TEXT NULL,
                    DaGuiEmailThongBao INTEGER NOT NULL DEFAULT 0,
                    NgayGuiEmail TEXT NULL,
                    NoiDungEmail TEXT NULL
                );");
            }
            catch { }

            // Đảm bảo cập nhật điểm thành phần hợp lệ cho các chứng chỉ cũ trong DB
            try
            {
                var certsNeedingScores = await context.ChungChis.Include(c => c.LoaiChungChi).ToListAsync();
                bool hasUpdates = false;
                foreach (var c in certsNeedingScores)
                {
                    var loai = c.LoaiChungChi?.TenChungChi?.ToUpper() ?? "";
                    if (string.IsNullOrWhiteSpace(c.DiemNghe) || c.DiemNghe == "---")
                    {
                        if (loai.Contains("TOEIC")) c.DiemNghe = "410";
                        else if (loai.Contains("IELTS")) c.DiemNghe = "7.0";
                        else c.DiemNghe = "7.0";
                        hasUpdates = true;
                    }
                    if (string.IsNullOrWhiteSpace(c.DiemDoc) || c.DiemDoc == "---")
                    {
                        if (loai.Contains("TOEIC")) c.DiemDoc = "410";
                        else if (loai.Contains("IELTS")) c.DiemDoc = "7.5";
                        else c.DiemDoc = "6.5";
                        hasUpdates = true;
                    }
                    if (string.IsNullOrWhiteSpace(c.DiemViet) || c.DiemViet == "---")
                    {
                        if (loai.Contains("TOEIC")) c.DiemViet = "---";
                        else if (loai.Contains("IELTS")) c.DiemViet = "6.5";
                        else c.DiemViet = "6.5";
                        hasUpdates = true;
                    }
                    if (string.IsNullOrWhiteSpace(c.DiemNoi) || c.DiemNoi == "---")
                    {
                        if (loai.Contains("TOEIC")) c.DiemNoi = "---";
                        else if (loai.Contains("IELTS")) c.DiemNoi = "7.0";
                        else c.DiemNoi = "6.0";
                        hasUpdates = true;
                    }
                    if (string.IsNullOrWhiteSpace(c.HoiDongThi))
                    {
                        c.HoiDongThi = "Trường Đại học Ngoại ngữ - ĐHQGHN";
                        hasUpdates = true;
                    }
                }
                if (hasUpdates)
                {
                    await context.SaveChangesAsync();
                }
            }
            catch { }

            // Khởi tạo nhật ký hệ thống ban đầu nếu chưa có
            if (!context.NhatKyHeThongs.Any())
            {
                context.NhatKyHeThongs.AddRange(
                    new NhatKyHeThong
                    {
                        ThoiGian = DateTime.Now.AddHours(-2),
                        TenDangNhap = "admin_khaothi",
                        HoTen = "TS. Trần Quang Hưng",
                        HanhDong = "Ký số cấp phát",
                        DoiTuong = "VSTEP-2026-89472",
                        ChiTiet = "Ký số thành công và cấp chứng chỉ VSTEP B2 cho thí sinh NGUYỄN VĂN AN (CCCD: 001201008945). Điểm tổng kết: 6.5/10.",
                        DiaChiIp = "192.168.1.45",
                        MaHash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855"
                    },
                    new NhatKyHeThong
                    {
                        ThoiGian = DateTime.Now.AddHours(-4),
                        TenDangNhap = "canbo_duyet",
                        HoTen = "ThS. Lê Hoàng Yến",
                        HanhDong = "Thẩm định hồ sơ",
                        DoiTuong = "TOEIC-2026-99014",
                        ChiTiet = "Tiếp nhận hồ sơ trực tuyến chứng chỉ TOEIC 820 của sinh viên B22DCVT102, đang chờ đối soát cơ sở dữ liệu IIG.",
                        DiaChiIp = "192.168.1.82",
                        MaHash = "a7b92f0148c291048a1b49028e194829384bf194829ba819204829fa194829ba"
                    },
                    new NhatKyHeThong
                    {
                        ThoiGian = DateTime.Now.AddDays(-1),
                        TenDangNhap = "admin_khaothi",
                        HoTen = "TS. Trần Quang Hưng",
                        HanhDong = "Thu hồi văn bằng",
                        DoiTuong = "HSK5-2025-99881",
                        ChiTiet = "Thu hồi hiệu lực chứng chỉ HSK5 theo Quyết định số 142/QĐ-KT do phát hiện văn bằng không đồng nhất dữ liệu gốc.",
                        DiaChiIp = "14.232.18.90",
                        MaHash = "f5a892b492041284a12048120481028401928401294801294812094812094812"
                    }
                );
                await context.SaveChangesAsync();
            }

            // Đảm bảo có nhật ký tra cứu thực tế trong CSDL
            if (!context.NhatKyHeThongs.Any(n => n.HanhDong.Contains("Tra cứu")))
            {
                var sampleLookups = new List<NhatKyHeThong>
                {
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddHours(-1), TenDangNhap = "khach_tracuu", HoTen = "Công ty TNHH Phần mềm FPT", HanhDong = "Tra cứu văn bằng", DoiTuong = "VSTEP-2026-89472", ChiTiet = "Tra cứu trực tuyến thành công chứng chỉ VSTEP-2026-89472 (NGUYỄN VĂN AN).", DiaChiIp = "118.70.182.44", MaHash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855" },
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddHours(-3), TenDangNhap = "khach_tracuu", HoTen = "Tập đoàn Viettel", HanhDong = "Tra cứu văn bằng", DoiTuong = "IELTS-TRF-26VN042", ChiTiet = "Tra cứu trực tuyến thành công chứng chỉ IELTS-TRF-26VN042 (LÊ HOÀNG YẾN).", DiaChiIp = "125.235.4.19", MaHash = "a7b92f0148c291048a1b49028e194829384bf194829ba819204829fa194829ba" },
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddHours(-6), TenDangNhap = "khach_tracuu", HoTen = "TRẦN MINH ĐỨC", HanhDong = "Tra cứu văn bằng", DoiTuong = "TOEIC-2026-99014", ChiTiet = "Tra cứu trực tuyến thành công chứng chỉ TOEIC-2026-99014 (TRẦN MINH ĐỨC).", DiaChiIp = "14.161.22.8", MaHash = "c129f984a92041284a1204812048102840192840129480129481209481209481" },
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddHours(-9), TenDangNhap = "khach_tracuu", HoTen = "Ngân hàng Vietcombank", HanhDong = "Tra cứu văn bằng", DoiTuong = "VSTEP-2026-89472", ChiTiet = "Xác minh văn bằng ứng viên tuyển dụng VSTEP Bậc 4 / B2.", DiaChiIp = "113.190.23.102", MaHash = "d9201481a92041284a1204812048102840192840129480129481209481209482" },
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddHours(-15), TenDangNhap = "khach_tracuu", HoTen = "VŨ THỊ MAI", HanhDong = "Tra cứu văn bằng", DoiTuong = "JLPT-N2-2026-091", ChiTiet = "Tra cứu trực tuyến thành công chứng chỉ JLPT N2.", DiaChiIp = "171.244.10.88", MaHash = "b8102938a92041284a1204812048102840192840129480129481209481209483" },
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddDays(-1).AddHours(2), TenDangNhap = "khach_tracuu", HoTen = "Samsung Electronics VN", HanhDong = "Tra cứu văn bằng", DoiTuong = "TOEIC-2026-99014", ChiTiet = "Đối soát chứng chỉ TOEIC chuẩn quốc tế.", DiaChiIp = "42.112.35.12", MaHash = "e9102938a92041284a1204812048102840192840129480129481209481209484" },
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddDays(-1).AddHours(-4), TenDangNhap = "khach_tracuu", HoTen = "HOÀNG THU THẢO", HanhDong = "Tra cứu văn bằng", DoiTuong = "VSTEP-2026-89472", ChiTiet = "Thí sinh tra cứu kết quả và tải chứng chỉ điện tử.", DiaChiIp = "27.72.100.201", MaHash = "f9102938a92041284a1204812048102840192840129480129481209481209485" },
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddDays(-2), TenDangNhap = "khach_tracuu", HoTen = "Công ty CP MISA", HanhDong = "Tra cứu văn bằng", DoiTuong = "IELTS-TRF-26VN042", ChiTiet = "Đối soát năng lực tiếng Anh IELTS 7.5.", DiaChiIp = "113.160.88.9", MaHash = "a9102938a92041284a1204812048102840192840129480129481209481209486" },
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddDays(-3), TenDangNhap = "khach_tracuu", HoTen = "ĐẶNG QUỐC BẢO", HanhDong = "Tra cứu văn bằng", DoiTuong = "HSK4-2026-1029", ChiTiet = "Tra cứu văn bằng HSK4 hợp pháp.", DiaChiIp = "14.241.9.155", MaHash = "c9102938a92041284a1204812048102840192840129480129481209481209487" },
                    new NhatKyHeThong { ThoiGian = DateTime.Now.AddDays(-4), TenDangNhap = "khach_tracuu", HoTen = "VNG Corporation", HanhDong = "Tra cứu văn bằng", DoiTuong = "VSTEP-2026-89472", ChiTiet = "Thẩm định hồ sơ ứng viên chuyên viên công nghệ.", DiaChiIp = "118.69.180.12", MaHash = "d9102938a92041284a1204812048102840192840129480129481209481209488" }
                };
                context.NhatKyHeThongs.AddRange(sampleLookups);
                await context.SaveChangesAsync();
            }

            // Nếu đã có dữ liệu loại chứng chỉ thì bỏ qua seed
            if (context.LoaiChungChis.Any())
            {
                return;
            }

            // 1. Seed Loại chứng chỉ
            var loaiVstep = new LoaiChungChi { TenChungChi = "VSTEP", DonViCap = "Các trường Đại học được Bộ GD&ĐT cấp phép", ThoiHanThang = 24, MoTa = "Khung năng lực ngoại ngữ 6 bậc dùng cho Việt Nam (B1, B2, C1)" };
            var loaiIelts = new LoaiChungChi { TenChungChi = "IELTS Academic", DonViCap = "IDP Education & British Council", ThoiHanThang = 24, MoTa = "Hệ thống kiểm tra tiếng Anh quốc tế (Thang điểm 0 - 9.0)" };
            var loaiToeic = new LoaiChungChi { TenChungChi = "TOEIC (LR)", DonViCap = "IIG Việt Nam (Đại diện ETS)", ThoiHanThang = 24, MoTa = "Bài thi tiếng Anh giao tiếp quốc tế (Thang điểm 10 - 990)" };
            var loaiJlpt = new LoaiChungChi { TenChungChi = "JLPT (Tiếng Nhật)", DonViCap = "Quỹ Giao lưu Quốc tế Nhật Bản (Japan Foundation)", ThoiHanThang = 24, MoTa = "Kỳ thi đánh giá năng lực tiếng Nhật (N1 - N5)" };
            var loaiHsk = new LoaiChungChi { TenChungChi = "HSK (Tiếng Trung)", DonViCap = "Văn phòng Hán Ban Trung Quốc (CTI)", ThoiHanThang = 24, MoTa = "Kỳ thi năng lực Hán ngữ quốc tế (Cấp 1 - 6)" };

            context.LoaiChungChis.AddRange(loaiVstep, loaiIelts, loaiToeic, loaiJlpt, loaiHsk);
            await context.SaveChangesAsync();

            // 2. Seed Đợt nộp chứng chỉ
            var dot1 = new DotNopChungChi { TenDot = "Đợt xét chuẩn đầu ra ngoại ngữ Tốt nghiệp Đợt 1 / 2026", NgayBatDau = DateTime.Parse("2026-01-05"), NgayKetThuc = DateTime.Parse("2026-04-15"), DangMo = true, GhiChu = "Dành cho sinh viên tốt nghiệp đợt tháng 6/2026" };
            var dot2 = new DotNopChungChi { TenDot = "Đợt xét chuẩn đầu ra ngoại ngữ Đợt 4 / 2025", NgayBatDau = DateTime.Parse("2025-10-01"), NgayKetThuc = DateTime.Parse("2025-12-15"), DangMo = false, GhiChu = "Đã hoàn thành thẩm định và ra quyết định" };

            context.DotNops.AddRange(dot1, dot2);
            await context.SaveChangesAsync();

            // 3. Seed Sinh viên
            var sv1 = new SinhVien
            {
                MaSinhVien = "B21DCCN045",
                HoTen = "NGUYỄN VĂN AN",
                SoCccd = "001201008945",
                NgaySinh = DateTime.Parse("2003-08-15"),
                GioiTinh = "Nam",
                Lop = "D21CNPM01",
                Khoa = "Công nghệ Thông tin",
                Email = "an.nv@student.edu.vn",
                SoDienThoai = "0912345678",
                AnhTheUrl = "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=400&auto=format&fit=crop&q=80"
            };

            var sv2 = new SinhVien
            {
                MaSinhVien = "B21DCKT089",
                HoTen = "TRẦN MINH QUÂN",
                SoCccd = "031202001594",
                NgaySinh = DateTime.Parse("2002-02-20"),
                GioiTinh = "Nam",
                Lop = "D21KT02",
                Khoa = "Kinh Tế Đối Ngoại",
                Email = "quan.tm@student.edu.vn",
                SoDienThoai = "0987654321",
                AnhTheUrl = "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?w=400&auto=format&fit=crop&q=80"
            };

            var sv3 = new SinhVien
            {
                MaSinhVien = "B22DCVT102",
                HoTen = "LÊ THỊ THU HÀ",
                SoCccd = "038303009214",
                NgaySinh = DateTime.Parse("2004-05-10"),
                GioiTinh = "Nữ",
                Lop = "D22VT01",
                Khoa = "Viễn Thông",
                Email = "ha.ltt@student.edu.vn",
                SoDienThoai = "0901234890",
                AnhTheUrl = "https://images.unsplash.com/photo-1494790108377-be9c29b29330?w=400&auto=format&fit=crop&q=80"
            };

            var sv4 = new SinhVien
            {
                MaSinhVien = "B20DCDT014",
                HoTen = "PHẠM HOÀNG ĐỨC",
                SoCccd = "001200004921",
                NgaySinh = DateTime.Parse("2001-11-10"),
                GioiTinh = "Nam",
                Lop = "D20DT03",
                Khoa = "Điện Tử",
                Email = "duc.ph@student.edu.vn",
                SoDienThoai = "0934567890",
                AnhTheUrl = "https://images.unsplash.com/photo-1500648767791-00dcc994a43e?w=400&auto=format&fit=crop&q=80"
            };

            var sv5 = new SinhVien
            {
                MaSinhVien = "B20DCAT055",
                HoTen = "VŨ ĐÌNH LONG",
                SoCccd = "025201009112",
                NgaySinh = DateTime.Parse("2002-09-18"),
                GioiTinh = "Nam",
                Lop = "D20AT02",
                Khoa = "An Toàn Thông Tin",
                Email = "long.vd@student.edu.vn",
                SoDienThoai = "0945678123",
                AnhTheUrl = "https://images.unsplash.com/photo-1472099645785-5658abf4ff4e?w=400&auto=format&fit=crop&q=80"
            };

            context.SinhViens.AddRange(sv1, sv2, sv3, sv4, sv5);
            await context.SaveChangesAsync();

            // 4. Seed Chứng chỉ
            var cc1 = new ChungChiNgoaiNgu
            {
                SoHieuChungChi = "VSTEP-2026-89472",
                SoVaoSo = "VS/26/04812",
                MaSinhVien = "B21DCCN045",
                LoaiChungChiId = loaiVstep.Id,
                DotNopId = dot1.Id,
                DiemSoHoacXepLoai = "6.5 / 10",
                BacNgoaiNgu = "BẬC 4 / B2 (VSTEP)",
                DiemNghe = "7.0",
                DiemDoc = "6.5",
                DiemViet = "6.5",
                DiemNoi = "6.0",
                HoiDongThi = "Trường Đại học Ngoại ngữ - ĐHQGHN",
                NgayThiHoacCap = DateTime.Parse("2026-03-12"),
                NgayHetHan = DateTime.Parse("2028-03-12"),
                FileDinhKemUrl = "https://images.unsplash.com/photo-1606326608606-aa0b62935f2b?w=1200&auto=format&fit=crop&q=80",
                MaHashSha256 = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                TrangThai = TrangThaiDuyet.DaDuyet,
                NguoiDuyetId = "admin_khaothi",
                NgayDuyet = DateTime.Parse("2026-03-15")
            };

            var cc2 = new ChungChiNgoaiNgu
            {
                SoHieuChungChi = "IELTS-TRF-26VN042",
                SoVaoSo = "TRF: 26VN004128TRAN",
                MaSinhVien = "B21DCKT089",
                LoaiChungChiId = loaiIelts.Id,
                DotNopId = dot1.Id,
                DiemSoHoacXepLoai = "7.5 / 9.0",
                BacNgoaiNgu = "IELTS ACADEMIC 7.5 (C1)",
                DiemNghe = "8.0",
                DiemDoc = "8.0",
                DiemViet = "7.0",
                DiemNoi = "7.0",
                HoiDongThi = "IDP Education Vietnam - Hội đồng Khảo thí Cambridge",
                NgayThiHoacCap = DateTime.Parse("2026-02-18"),
                NgayHetHan = DateTime.Parse("2028-02-18"),
                FileDinhKemUrl = "https://images.unsplash.com/photo-1546410531-bb4caa6b424d?w=1200&auto=format&fit=crop&q=80",
                MaHashSha256 = "c584a29ff0189d48b104928e10492a8394bf19204a9104829fa194829ba81920",
                TrangThai = TrangThaiDuyet.DaDuyet,
                NguoiDuyetId = "admin_khaothi",
                NgayDuyet = DateTime.Parse("2026-02-25")
            };

            var cc3 = new ChungChiNgoaiNgu
            {
                SoHieuChungChi = "TOEIC-2026-99014",
                SoVaoSo = "TOEIC/VN/2026-99014",
                MaSinhVien = "B22DCVT102",
                LoaiChungChiId = loaiToeic.Id,
                DotNopId = dot1.Id,
                DiemSoHoacXepLoai = "820 / 990",
                BacNgoaiNgu = "TOEIC 820",
                DiemNghe = "420",
                DiemDoc = "400",
                DiemViet = "---",
                DiemNoi = "---",
                HoiDongThi = "IIG Việt Nam (Viện Khảo thí Giáo dục Hoa Kỳ - ETS)",
                NgayThiHoacCap = DateTime.Parse("2026-11-24"),
                NgayHetHan = DateTime.Parse("2028-11-24"),
                FileDinhKemUrl = "https://images.unsplash.com/photo-1589829545856-d10d557cf95f?w=1200&auto=format&fit=crop&q=80",
                MaHashSha256 = "a7b92f0148c291048a1b49028e194829384bf194829ba819204829fa194829ba",
                TrangThai = TrangThaiDuyet.ChoDuyet
            };

            var cc4 = new ChungChiNgoaiNgu
            {
                SoHieuChungChi = "JLPT-N2-2024-0012",
                SoVaoSo = "JEES/2024/0012",
                MaSinhVien = "B20DCDT014",
                LoaiChungChiId = loaiJlpt.Id,
                DotNopId = dot2.Id,
                DiemSoHoacXepLoai = "135 / 180 (Pass)",
                BacNgoaiNgu = "JLPT N2",
                DiemNghe = "45",
                DiemDoc = "48",
                DiemViet = "---",
                DiemNoi = "---",
                HoiDongThi = "Quỹ Giao lưu Quốc tế Nhật Bản (JEES)",
                NgayThiHoacCap = DateTime.Parse("2024-07-10"),
                NgayHetHan = DateTime.Parse("2026-07-10"), // Đã hết hạn
                MaHashSha256 = "8f194829384bf194829ba819204829fa194829baa7b92f0148c291048a1b4902",
                TrangThai = TrangThaiDuyet.DaDuyet,
                NguoiDuyetId = "admin_khaothi",
                NgayDuyet = DateTime.Parse("2024-07-20")
            };

            var cc5 = new ChungChiNgoaiNgu
            {
                SoHieuChungChi = "HSK5-2025-99881",
                SoVaoSo = "HSK/2025/99881",
                MaSinhVien = "B20DCAT055",
                LoaiChungChiId = loaiHsk.Id,
                DotNopId = dot2.Id,
                DiemSoHoacXepLoai = "240 / 300",
                BacNgoaiNgu = "HSK Cấp 5",
                DiemNghe = "80",
                DiemDoc = "82",
                DiemViet = "78",
                DiemNoi = "---",
                HoiDongThi = "Viện Khổng Tử - ĐHQGHN",
                NgayThiHoacCap = DateTime.Parse("2025-09-15"),
                NgayHetHan = DateTime.Parse("2027-09-15"),
                MaHashSha256 = "f5a892b492041284a7b92f0148c291048a1b49028e194829384bf194829ba819",
                TrangThai = TrangThaiDuyet.TuChoi,
                GhiChuTuChoi = "Biên bản số 412/QĐ-KL kết luận can thiệp kết quả trái phép - Thu hồi văn bằng.",
                NguoiDuyetId = "admin_tong",
                NgayDuyet = DateTime.Parse("2025-10-02")
            };

            context.ChungChis.AddRange(cc1, cc2, cc3, cc4, cc5);
            await context.SaveChangesAsync();

            // 5. Seed Tài khoản cán bộ & quản trị viên (Tuyệt đối không có tài khoản sinh viên trong Admin Portal)
            try
            {
                var oldStudentAccounts = context.TaiKhoans.Where(t => t.VaiTro == VaiTro.SinhVien).ToList();
                if (oldStudentAccounts.Any())
                {
                    context.TaiKhoans.RemoveRange(oldStudentAccounts);
                    await context.SaveChangesAsync();
                }

                if (!context.TaiKhoans.Any())
                {
                    var tkAdmin = new TaiKhoan
                    {
                        TenDangNhap = "admin_khaothi",
                        MatKhauHash = "123456",
                        HoTen = "TS. Trần Quang Hưng",
                        Email = "hung.tq@moet.edu.vn",
                        SoDienThoai = "0912 888 999",
                        VaiTro = VaiTro.Admin,
                        DaKichHoat = true
                    };

                    var tkCanBo = new TaiKhoan
                    {
                        TenDangNhap = "canbo_duyet",
                        MatKhauHash = "123456",
                        HoTen = "ThS. Lê Hoàng Yến",
                        Email = "yen.lh@moet.edu.vn",
                        SoDienThoai = "0988 123 456",
                        VaiTro = VaiTro.CanBoKhaoThi,
                        DaKichHoat = true
                    };

                    var tkVanThu = new TaiKhoan
                    {
                        TenDangNhap = "canbo_vanthu",
                        MatKhauHash = "123456",
                        HoTen = "CN. Nguyễn Minh Đức",
                        Email = "duc.nm@moet.edu.vn",
                        SoDienThoai = "0904 567 890",
                        VaiTro = VaiTro.CanBoKhaoThi,
                        DaKichHoat = true
                    };

                    context.TaiKhoans.AddRange(tkAdmin, tkCanBo, tkVanThu);
                    await context.SaveChangesAsync();
                }
            }
            catch { }

            // 6. Seed Yêu Cầu Cấp Bản Cứng mẫu
            if (!context.YeuCauCapBanCungs.Any())
            {
                var firstCert = context.ChungChis.Include(c => c.SinhVien).FirstOrDefault(c => c.TrangThai == TrangThaiDuyet.DaDuyet);
                if (firstCert != null)
                {
                    context.YeuCauCapBanCungs.AddRange(
                        new YeuCauCapBanCung
                        {
                            MaYeuCau = "YC-BC-2026-001",
                            ChungChiId = firstCert.Id,
                            MaSinhVien = firstCert.SinhVien?.MaSinhVien ?? "B21DCCN045",
                            HoTen = firstCert.SinhVien?.HoTen ?? "NGUYỄN VĂN AN",
                            SoDienThoai = "0987654321",
                            Email = "nguyenvanan.ptit@gmail.com",
                            HinhThucNhan = "Nhận trực tiếp tại trường",
                            DiaChiNhan = "Văn phòng Khảo thí (P.102 Nhà A1)",
                            GhiChu = "Xin cấp bản cứng phôi gốc phục vụ hoàn thiện hồ sơ xét tốt nghiệp Đại học",
                            NgayYeuCau = DateTime.Now.AddDays(-1),
                            TrangThai = "ChoDuyet"
                        }
                    );
                    await context.SaveChangesAsync();
                }
            }
        }

        private static async Task EnsureColumnExistsAsync(ApplicationDbContext context, string tableName, string columnName, string columnDefinition)
        {
            try
            {
                var conn = context.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open)
                {
                    await conn.OpenAsync();
                }

                using var cmd = conn.CreateCommand();
                cmd.CommandText = $"PRAGMA table_info('{tableName}');";
                var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        columns.Add(reader.GetString(1));
                    }
                }

                if (!columns.Contains(columnName))
                {
                    await context.Database.ExecuteSqlRawAsync($"ALTER TABLE \"{tableName}\" ADD COLUMN \"{columnName}\" {columnDefinition};");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EnsureColumnExists] {tableName}.{columnName} notice: {ex.Message}");
            }
        }
    }
}
