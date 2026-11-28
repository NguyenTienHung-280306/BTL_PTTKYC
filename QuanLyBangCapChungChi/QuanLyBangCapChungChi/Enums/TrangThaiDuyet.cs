namespace QuanLyBangCapChungChi.Enums
{
    public enum TrangThaiDuyet
    {
        ChoDuyet = 0,     // Đang chờ cán bộ thẩm định
        DaDuyet = 1,      // Đã phê duyệt, hợp lệ
        TuChoi = 2,       // Từ chối (chứng chỉ không hợp lệ, giả mạo...)
        CanBoSung = 3     // Yêu cầu sinh viên bổ sung thêm minh chứng/ảnh chụp rõ hơn
    }
}
