namespace SchoolDashboard.Services;

/// <summary>
/// Xử lý toàn bộ quy tắc tính Điểm học tập (BP, HP, bội số 0.5) và Điểm rèn luyện
/// (Tháng, Học kỳ, Năm học, Toàn khóa nhân hệ số 1.0, 1.1, 1.2... và Xếp loại 6 mức).
/// Sử dụng kiểu decimal tuyệt đối để không mất độ chính xác ở các bước trung gian.
/// </summary>
public static class TinhDiemService
{
    /// <summary>
    /// Kiểm tra điểm thành phần (KTTX, TH, GHP, CP) có hợp lệ trong [0, 10] và là bội số của 0,5 hay không.
    /// </summary>
    public static bool LaBoiSoCua05(decimal? diem)
    {
        if (diem is null) return true;
        if (diem.Value < 0m || diem.Value > 10m) return false;
        var nhanDoi = diem.Value * 2m;
        return nhanDoi == Math.Truncate(nhanDoi);
    }

    /// <summary>
    /// Quy tắc làm tròn đến bội số gần nhất của 0,5:
    /// - Phần thập phân &lt; 0,25: làm tròn xuống số nguyên gần nhất.
    /// - Phần thập phân từ 0,25 đến dưới 0,75: làm tròn thành 0,5.
    /// - Phần thập phân từ 0,75 trở lên: làm tròn lên số nguyên tiếp theo.
    /// </summary>
    public static decimal LamTronDen05(decimal giaTriChinhXac)
    {
        if (giaTriChinhXac <= 0m) return 0m;
        decimal phanNguyen = Math.Floor(giaTriChinhXac);
        decimal phanThapPhan = giaTriChinhXac - phanNguyen;

        decimal ketQua = phanThapPhan switch
        {
            < 0.25m => phanNguyen,
            < 0.75m => phanNguyen + 0.5m,
            _ => phanNguyen + 1.0m
        };

        return Math.Min(10.0m, ketQua);
    }

    /// <summary>
    /// Tính điểm Bộ phận (BP):
    /// - Có điểm TH: (KTTX + TH + 2 * GHP) / 4
    /// - Không có điểm TH: (KTTX + 2 * GHP) / 3
    /// Giữ nguyên độ chính xác của phép tính trung gian, chỉ làm tròn ở bước kết quả cuối cùng của BP.
    /// </summary>
    public static decimal? TinhDiemBP(decimal? kttx, decimal? th, decimal? ghp, bool coDiemTH)
    {
        if (kttx is null || ghp is null) return null;
        if (coDiemTH && th is null) return null;

        decimal giaTriTrungGian = coDiemTH && th.HasValue
            ? (kttx.Value + th.Value + 2m * ghp.Value) / 4m
            : (kttx.Value + 2m * ghp.Value) / 3m;

        return LamTronDen05(giaTriTrungGian);
    }

    /// <summary>
    /// Tính điểm Học phần (HP) = BP * 0.4 + CP * 60%.
    /// Trong trường hợp không có điểm CP (Cuối học phần), KHÔNG hiện điểm HP (trả về null).
    /// Giữ nguyên độ chính xác trung gian của phép nhân 0.4 và 0.6, chỉ làm tròn ở bước kết quả cuối cùng của HP.
    /// </summary>
    public static decimal? TinhDiemHP(decimal? diemBP, decimal? diemCP)
    {
        if (diemBP is null || diemCP is null) return null;
        decimal giaTriTrungGian = diemBP.Value * 0.4m + diemCP.Value * 0.6m;
        return LamTronDen05(giaTriTrungGian);
    }

    /// <summary>
    /// Điểm rèn luyện Học kỳ = Trung bình cộng điểm rèn luyện của các tháng trong học kỳ đó.
    /// </summary>
    public static decimal? TinhDiemRenLuyenHocKy(IEnumerable<decimal> diemCacThang)
    {
        var ds = diemCacThang.ToList();
        if (ds.Count == 0) return null;
        return Math.Round(ds.Average(), 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Điểm rèn luyện Năm học = Trung bình cộng điểm rèn luyện của các học kỳ trong năm học đó.
    /// </summary>
    public static decimal? TinhDiemRenLuyenNamHoc(IEnumerable<decimal> diemCacHocKy)
    {
        var ds = diemCacHocKy.ToList();
        if (ds.Count == 0) return null;
        return Math.Round(ds.Average(), 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Điểm rèn luyện Toàn khóa học:
    /// Trung bình chung điểm rèn luyện của các năm học trong toàn khóa học nhân hệ số:
    /// Năm đầu tính hệ số 1,0; mỗi năm tiếp theo cộng thêm 0,1 so với năm học liền trước (1.0, 1.1, 1.2, 1.3...).
    /// </summary>
    public static (decimal? DiemToanKhoa, string ThuyetMinhHeSo) TinhDiemRenLuyenToanKhoa(
        IReadOnlyList<(string NamHoc, int ChiSoNamThu, decimal DiemNam)> diemTheoNam)
    {
        if (diemTheoNam.Count == 0) return (null, "");

        decimal tongTuSo = 0m;
        decimal tongHeSo = 0m;
        var chiTiet = new List<string>();

        foreach (var item in diemTheoNam.OrderBy(x => x.ChiSoNamThu))
        {
            // ChiSoNamThu bắt đầu từ 0 (năm 1 -> 1.0, năm 2 -> 1.1, năm 3 -> 1.2...)
            decimal heSo = 1.0m + 0.1m * item.ChiSoNamThu;
            tongTuSo += item.DiemNam * heSo;
            tongHeSo += heSo;
            chiTiet.Add($"{item.NamHoc}: {item.DiemNam:0.00} × {heSo:0.0}");
        }

        if (tongHeSo == 0m) return (null, "");
        decimal ketQua = Math.Round(tongTuSo / tongHeSo, 2, MidpointRounding.AwayFromZero);
        return (ketQua, string.Join(" | ", chiTiet));
    }

    /// <summary>
    /// Xếp loại kết quả rèn luyện (thang điểm 10):
    /// 1. Xuất sắc: từ 9,0 đến 10 điểm
    /// 2. Tốt: từ 8,0 đến dưới 9,0 điểm
    /// 3. Khá: từ 7,0 đến dưới 8,0 điểm
    /// 4. Trung bình: từ 5,0 đến dưới 7,0 điểm
    /// 5. Yếu: từ 3,0 đến dưới 5,0 điểm
    /// 6. Kém: dưới 3,0 điểm
    /// </summary>
    public static string XepLoaiRenLuyen(decimal? diem)
    {
        if (diem is null) return "Chưa xếp loại";
        return diem.Value switch
        {
            >= 9.0m => "Xuất sắc",
            >= 8.0m => "Tốt",
            >= 7.0m => "Khá",
            >= 5.0m => "Trung bình",
            >= 3.0m => "Yếu",
            _ => "Kém"
        };
    }
}
