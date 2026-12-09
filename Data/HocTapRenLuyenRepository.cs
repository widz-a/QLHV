using Microsoft.Data.SqlClient;
using SchoolDashboard.Algorithms;
using SchoolDashboard.Models;
using SchoolDashboard.Services;

namespace SchoolDashboard.Data;

public class HocTapRenLuyenRepository(KetNoiCSDL db)
{
    // ==================== MÔN HỌC & LỚP HỌC PHẦN ====================

    public List<MonHoc> LayDanhSachMonHoc()
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand(
            "SELECT MaMonHoc, TenMonHoc, SoTinChi, CoDiemTH FROM MonHoc ORDER BY MaMonHoc", conn);
        using var r = cmd.ExecuteReader();
        var ds = new List<MonHoc>();
        while (r.Read())
            ds.Add(new MonHoc
            {
                MaMonHoc = r.GetString(0),
                TenMonHoc = r.GetString(1),
                SoTinChi = r.GetInt32(2),
                CoDiemTH = r.GetBoolean(3)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuMonHoc(ThongTinPhienDangNhap phien, MonHoc mh, bool laThemMoi)
    {
        if (!phien.LaCanBoHoacAdmin) return (false, "Chỉ Cán bộ hoặc Admin mới được quản lý danh mục Môn học.");
        if (string.IsNullOrWhiteSpace(mh.MaMonHoc) || string.IsNullOrWhiteSpace(mh.TenMonHoc) || mh.SoTinChi <= 0)
            return (false, "Mã môn, Tên môn và Số tín chỉ (> 0) là bắt buộc.");

        using var conn = db.MoKetNoi();
        string sql = laThemMoi
            ? "INSERT INTO MonHoc (MaMonHoc, TenMonHoc, SoTinChi, CoDiemTH) VALUES (@m, @t, @tc, @th)"
            : "UPDATE MonHoc SET TenMonHoc=@t, SoTinChi=@tc, CoDiemTH=@th WHERE MaMonHoc=@m";
        try
        {
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@m", mh.MaMonHoc.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@t", mh.TenMonHoc.Trim());
            cmd.Parameters.AddWithValue("@tc", mh.SoTinChi);
            cmd.Parameters.AddWithValue("@th", mh.CoDiemTH);
            cmd.ExecuteNonQuery();
            return (true, "Đã lưu thông tin môn học.");
        }
        catch (SqlException ex)
        {
            return (false, $"Lỗi lưu môn học: {ex.Message}");
        }
    }

    public List<LopHocPhanTrungDoi> LayDanhSachLopHocPhan(string? maTrungDoi = null)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT lhp.MaLopHocPhan, lhp.MaMonHoc, mh.TenMonHoc, mh.SoTinChi, mh.CoDiemTH,
                   lhp.MaTrungDoi, td.TenTrungDoi, lhp.NamHoc, lhp.HocKy,
                   lhp.HinhThucThiCuoiHocPhan, lhp.NgayThiCuoiHocPhan
            FROM LopHocPhanTrungDoi lhp
            INNER JOIN MonHoc mh ON mh.MaMonHoc = lhp.MaMonHoc
            INNER JOIN TrungDoi td ON td.MaTrungDoi = lhp.MaTrungDoi
            WHERE (@td IS NULL OR lhp.MaTrungDoi = @td)
            ORDER BY lhp.NamHoc DESC, lhp.HocKy DESC, lhp.MaTrungDoi, lhp.MaMonHoc
            """, conn);
        cmd.Parameters.AddWithValue("@td", string.IsNullOrWhiteSpace(maTrungDoi) ? DBNull.Value : maTrungDoi);
        using var r = cmd.ExecuteReader();
        var ds = new List<LopHocPhanTrungDoi>();
        while (r.Read())
            ds.Add(new LopHocPhanTrungDoi
            {
                MaLopHocPhan = r.GetInt32(0),
                MaMonHoc = r.GetString(1),
                TenMonHoc = r.GetString(2),
                SoTinChi = r.GetInt32(3),
                CoDiemTH = r.GetBoolean(4),
                MaTrungDoi = r.GetString(5),
                TenTrungDoi = r.GetString(6),
                NamHoc = r.GetString(7),
                HocKy = r.GetInt32(8),
                HinhThucThiCuoiHocPhan = r.GetString(9),
                NgayThiCuoiHocPhan = KetNoiCSDL.DocNgayNull(r, 10)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuLopHocPhan(ThongTinPhienDangNhap phien, LopHocPhanTrungDoi lhp)
    {
        if (!phien.LaCanBoHoacAdmin) return (false, "Chỉ Cán bộ hoặc Admin được cập nhật lịch thi theo lớp.");
        if (string.IsNullOrWhiteSpace(lhp.MaMonHoc) || string.IsNullOrWhiteSpace(lhp.MaTrungDoi) || string.IsNullOrWhiteSpace(lhp.NamHoc))
            return (false, "Vui lòng chọn Môn học, Trung đội và Năm học.");

        using var conn = db.MoKetNoi();
        string sql = lhp.MaLopHocPhan == 0
            ? """
              INSERT INTO LopHocPhanTrungDoi (MaMonHoc, MaTrungDoi, NamHoc, HocKy, HinhThucThiCuoiHocPhan, NgayThiCuoiHocPhan)
              VALUES (@mh, @td, @nh, @hk, @ht, @nt)
              """
            : """
              UPDATE LopHocPhanTrungDoi
              SET MaMonHoc=@mh, MaTrungDoi=@td, NamHoc=@nh, HocKy=@hk, HinhThucThiCuoiHocPhan=@ht, NgayThiCuoiHocPhan=@nt
              WHERE MaLopHocPhan=@id
              """;
        using var cmd = new SqlCommand(sql, conn);
        if (lhp.MaLopHocPhan != 0) cmd.Parameters.AddWithValue("@id", lhp.MaLopHocPhan);
        cmd.Parameters.AddWithValue("@mh", lhp.MaMonHoc);
        cmd.Parameters.AddWithValue("@td", lhp.MaTrungDoi);
        cmd.Parameters.AddWithValue("@nh", lhp.NamHoc.Trim());
        cmd.Parameters.AddWithValue("@hk", lhp.HocKy);
        cmd.Parameters.AddWithValue("@ht", lhp.HinhThucThiCuoiHocPhan.Trim());
        cmd.Parameters.AddWithValue("@nt", (object?)lhp.NgayThiCuoiHocPhan?.Date ?? DBNull.Value);
        cmd.ExecuteNonQuery();
        return (true, "Đã lưu thông tin lớp học phần & lịch thi.");
    }

    // ==================== ĐIỂM HỌC TẬP (KTTX, TH, GHP, CP -> BP, HP) ====================

    public List<DiemHocTap> LayBangDiemTheoLopHocPhan(int maLopHocPhan, string? chiMaHocVien = null)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT ISNULL(d.MaDiem, 0), lhp.MaLopHocPhan, hv.MaHocVien, hv.HoVaTen, hv.MaTrungDoi, a.TenTieuDoi,
                   mh.MaMonHoc, mh.TenMonHoc, mh.SoTinChi, mh.CoDiemTH,
                   lhp.NamHoc, lhp.HocKy, lhp.HinhThucThiCuoiHocPhan, lhp.NgayThiCuoiHocPhan,
                   d.DiemKTTX, d.DiemTH, d.DiemGHP, d.DiemCP
            FROM LopHocPhanTrungDoi lhp
            INNER JOIN MonHoc mh ON mh.MaMonHoc = lhp.MaMonHoc
            INNER JOIN HocVien hv ON hv.MaTrungDoi = lhp.MaTrungDoi
            INNER JOIN TieuDoi a ON a.MaTieuDoi = hv.MaTieuDoi
            LEFT JOIN DiemHocTap d ON d.MaLopHocPhan = lhp.MaLopHocPhan AND d.MaHocVien = hv.MaHocVien
            WHERE lhp.MaLopHocPhan = @lhp
              AND (@hv IS NULL OR hv.MaHocVien = @hv)
            ORDER BY a.ThuTu, hv.MaHocVien
            """, conn);
        cmd.Parameters.AddWithValue("@lhp", maLopHocPhan);
        cmd.Parameters.AddWithValue("@hv", string.IsNullOrWhiteSpace(chiMaHocVien) ? DBNull.Value : chiMaHocVien);

        using var r = cmd.ExecuteReader();
        var ds = new List<DiemHocTap>();
        while (r.Read())
        {
            bool coTH = r.GetBoolean(9);
            var kttx = KetNoiCSDL.DocSoThapPhanNull(r, 14);
            var th = KetNoiCSDL.DocSoThapPhanNull(r, 15);
            var ghp = KetNoiCSDL.DocSoThapPhanNull(r, 16);
            var cp = KetNoiCSDL.DocSoThapPhanNull(r, 17);

            var bp = TinhDiemService.TinhDiemBP(kttx, th, ghp, coTH);
            var hp = TinhDiemService.TinhDiemHP(bp, cp); // null nếu chưa có CP!

            ds.Add(new DiemHocTap
            {
                MaDiem = r.GetInt32(0),
                MaLopHocPhan = r.GetInt32(1),
                MaHocVien = r.GetString(2),
                HoVaTen = r.GetString(3),
                MaTrungDoi = r.GetString(4),
                TenTieuDoi = r.GetString(5),
                MaMonHoc = r.GetString(6),
                TenMonHoc = r.GetString(7),
                SoTinChi = r.GetInt32(8),
                CoDiemTH = coTH,
                NamHoc = r.GetString(10),
                HocKy = r.GetInt32(11),
                HinhThucThiCuoiHocPhan = r.GetString(12),
                NgayThiCuoiHocPhan = KetNoiCSDL.DocNgayNull(r, 13),
                DiemKTTX = kttx,
                DiemTH = th,
                DiemGHP = ghp,
                DiemCP = cp,
                DiemBP = bp,
                DiemHP = hp
            });
        }

        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuDiemHocTap(ThongTinPhienDangNhap phien, DiemHocTap diem)
    {
        if (!phien.LaCanBoHoacAdmin)
            return (false, "Chỉ Cán bộ giáo viên hoặc Admin mới được nhập/chỉnh sửa điểm học tập.");

        if (!TinhDiemService.LaBoiSoCua05(diem.DiemKTTX) ||
            !TinhDiemService.LaBoiSoCua05(diem.DiemTH) ||
            !TinhDiemService.LaBoiSoCua05(diem.DiemGHP) ||
            !TinhDiemService.LaBoiSoCua05(diem.DiemCP))
        {
            return (false, "Tất cả điểm thành phần (KTTX, TH, GHP, CP) bắt buộc nằm trong [0; 10] và là bội số của 0,5.");
        }

        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            IF EXISTS (SELECT 1 FROM DiemHocTap WHERE MaLopHocPhan = @lhp AND MaHocVien = @hv)
                UPDATE DiemHocTap
                SET DiemKTTX = @kttx, DiemTH = @th, DiemGHP = @ghp, DiemCP = @cp
                WHERE MaLopHocPhan = @lhp AND MaHocVien = @hv
            ELSE
                INSERT INTO DiemHocTap (MaLopHocPhan, MaHocVien, DiemKTTX, DiemTH, DiemGHP, DiemCP)
                VALUES (@lhp, @hv, @kttx, @th, @ghp, @cp)
            """, conn);
        cmd.Parameters.AddWithValue("@lhp", diem.MaLopHocPhan);
        cmd.Parameters.AddWithValue("@hv", diem.MaHocVien);
        cmd.Parameters.AddWithValue("@kttx", (object?)diem.DiemKTTX ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@th", diem.CoDiemTH ? ((object?)diem.DiemTH ?? DBNull.Value) : DBNull.Value);
        cmd.Parameters.AddWithValue("@ghp", (object?)diem.DiemGHP ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cp", (object?)diem.DiemCP ?? DBNull.Value);
        cmd.ExecuteNonQuery();

        return (true, $"Đã cập nhật bảng điểm cho học viên {diem.HoVaTen}.");
    }

    // ==================== ĐIỂM RÈN LUYỆN (3 CẤP: AT/AP -> BT/BP -> GVCN) ====================

    public List<DiemRenLuyenThang> LayDiemRenLuyenThang(string maTrungDoi, string namHoc, int hocKy, int thang, string? maTieuDoi = null)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT ISNULL(drl.MaDRL, 0), hv.MaHocVien, hv.HoVaTen, hv.MaTrungDoi, td.TenTrungDoi,
                   hv.MaTieuDoi, a.TenTieuDoi, hv.MaChucVu,
                   drl.DiemTieuDoiDeXuat, ISNULL(drl.NhanXetTieuDoi, N''),
                   drl.DiemTrungDoiXet, ISNULL(drl.NhanXetTrungDoi, N''),
                   drl.DiemGVCNXacNhan, ISNULL(drl.NhanXetGVCN, N''),
                   ISNULL(drl.TrangThai, N'ChuaXet'),
                   ISNULL(drl.NguoiCapNhat, N''), ISNULL(drl.NgayCapNhat, GETDATE()),
                   ISNULL(drl.Nam, YEAR(GETDATE()))
            FROM HocVien hv
            INNER JOIN TrungDoi td ON td.MaTrungDoi = hv.MaTrungDoi
            INNER JOIN TieuDoi a ON a.MaTieuDoi = hv.MaTieuDoi
            LEFT JOIN DiemRenLuyenThang drl ON drl.MaHocVien = hv.MaHocVien
                AND drl.NamHoc = @nh AND drl.HocKy = @hk AND drl.Thang = @th
            WHERE hv.MaTrungDoi = @td
              AND (@a IS NULL OR hv.MaTieuDoi = @a)
            ORDER BY a.ThuTu, hv.MaHocVien
            """, conn);
        cmd.Parameters.AddWithValue("@td", maTrungDoi);
        cmd.Parameters.AddWithValue("@nh", namHoc);
        cmd.Parameters.AddWithValue("@hk", hocKy);
        cmd.Parameters.AddWithValue("@th", thang);
        cmd.Parameters.AddWithValue("@a", string.IsNullOrWhiteSpace(maTieuDoi) ? DBNull.Value : maTieuDoi);

        using var r = cmd.ExecuteReader();
        var ds = new List<DiemRenLuyenThang>();
        while (r.Read())
            ds.Add(new DiemRenLuyenThang
            {
                MaDRL = r.GetInt32(0),
                MaHocVien = r.GetString(1),
                HoVaTen = r.GetString(2),
                MaTrungDoi = r.GetString(3),
                TenTrungDoi = r.GetString(4),
                MaTieuDoi = r.GetString(5),
                TenTieuDoi = r.GetString(6),
                MaChucVu = KetNoiCSDL.DocChuoiNull(r, 7),
                NamHoc = namHoc,
                HocKy = hocKy,
                Thang = thang,
                DiemTieuDoiDeXuat = KetNoiCSDL.DocSoThapPhanNull(r, 8),
                NhanXetTieuDoi = r.GetString(9),
                DiemTrungDoiXet = KetNoiCSDL.DocSoThapPhanNull(r, 10),
                NhanXetTrungDoi = r.GetString(11),
                DiemGVCNXacNhan = KetNoiCSDL.DocSoThapPhanNull(r, 12),
                NhanXetGVCN = r.GetString(13),
                TrangThai = r.GetString(14),
                NguoiCapNhat = r.GetString(15),
                NgayCapNhat = r.GetDateTime(16),
                Nam = r.GetInt32(17)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) CapNhatDiemRenLuyenTheoCap(
        ThongTinPhienDangNhap phien, DiemRenLuyenThang phieu, string capThaoTac)
    {
        // capThaoTac: "TieuDoi" (AT/AP), "TrungDoi" (BT/BP), "GVCN" (GVCN / LanhDaoPQLHV / Admin)
        if (capThaoTac == "TieuDoi")
        {
            bool hopLe = phien.LaCanBoHoacAdmin ||
                         (phien.LaAT_AP && phien.MaTieuDoi == phieu.MaTieuDoi);
            if (!hopLe) return (false, "Chỉ Tiểu đội trưởng/Tiểu đội phó (AT/AP) của tiểu đội này mới được xét cấp tiểu đội.");
            if (phieu.DiemTieuDoiDeXuat is null or < 0m or > 10m)
                return (false, "Điểm đề xuất của tiểu đội phải từ 0,0 đến 10,0.");
            phieu.TrangThai = "ChoTrungDoiXet";
        }
        else if (capThaoTac == "TrungDoi")
        {
            bool hopLe = phien.LaCanBoHoacAdmin ||
                         (phien.LaBT_BP && phien.MaTrungDoi == phieu.MaTrungDoi);
            if (!hopLe) return (false, "Chỉ Trung đội trưởng/Trung đội phó (BT/BP) của trung đội này mới được xét cấp trung đội.");
            if (phieu.DiemTrungDoiXet is null or < 0m or > 10m)
                return (false, "Điểm xét của trung đội phải từ 0,0 đến 10,0.");
            phieu.TrangThai = "ChoGVCNXacNhan";
        }
        else if (capThaoTac == "GVCN")
        {
            if (!phien.LaCanBoHoacAdmin)
                return (false, "Chỉ GVCN, Lãnh đạo PQLHV hoặc Admin mới được xác nhận điểm rèn luyện chính thức.");
            if (phieu.DiemGVCNXacNhan is null or < 0m or > 10m)
                return (false, "Điểm xác nhận của GVCN phải từ 0,0 đến 10,0.");
            phieu.TrangThai = "DaXacNhan";
        }
        else
        {
            return (false, "Cấp xét duyệt không hợp lệ.");
        }

        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            IF EXISTS (SELECT 1 FROM DiemRenLuyenThang WHERE MaHocVien=@hv AND NamHoc=@nh AND HocKy=@hk AND Thang=@th)
                UPDATE DiemRenLuyenThang SET
                    DiemTieuDoiDeXuat = COALESCE(@d1, DiemTieuDoiDeXuat),
                    NhanXetTieuDoi = CASE WHEN @nx1 <> N'' THEN @nx1 ELSE NhanXetTieuDoi END,
                    DiemTrungDoiXet = COALESCE(@d2, DiemTrungDoiXet),
                    NhanXetTrungDoi = CASE WHEN @nx2 <> N'' THEN @nx2 ELSE NhanXetTrungDoi END,
                    DiemGVCNXacNhan = COALESCE(@d3, DiemGVCNXacNhan),
                    NhanXetGVCN = CASE WHEN @nx3 <> N'' THEN @nx3 ELSE NhanXetGVCN END,
                    TrangThai = @tt,
                    NguoiCapNhat = @ng,
                    NgayCapNhat = GETDATE()
                WHERE MaHocVien=@hv AND NamHoc=@nh AND HocKy=@hk AND Thang=@th
            ELSE
                INSERT INTO DiemRenLuyenThang (MaHocVien, NamHoc, HocKy, Thang, Nam,
                    DiemTieuDoiDeXuat, NhanXetTieuDoi, DiemTrungDoiXet, NhanXetTrungDoi,
                    DiemGVCNXacNhan, NhanXetGVCN, TrangThai, NguoiCapNhat)
                VALUES (@hv, @nh, @hk, @th, @nam, @d1, @nx1, @d2, @nx2, @d3, @nx3, @tt, @ng)
            """, conn);
        cmd.Parameters.AddWithValue("@hv", phieu.MaHocVien);
        cmd.Parameters.AddWithValue("@nh", phieu.NamHoc);
        cmd.Parameters.AddWithValue("@hk", phieu.HocKy);
        cmd.Parameters.AddWithValue("@th", phieu.Thang);
        cmd.Parameters.AddWithValue("@nam", phieu.Nam <= 0 ? DateTime.Now.Year : phieu.Nam);
        cmd.Parameters.AddWithValue("@d1", (object?)phieu.DiemTieuDoiDeXuat ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@nx1", phieu.NhanXetTieuDoi.Trim());
        cmd.Parameters.AddWithValue("@d2", (object?)phieu.DiemTrungDoiXet ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@nx2", phieu.NhanXetTrungDoi.Trim());
        cmd.Parameters.AddWithValue("@d3", (object?)phieu.DiemGVCNXacNhan ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@nx3", phieu.NhanXetGVCN.Trim());
        cmd.Parameters.AddWithValue("@tt", phieu.TrangThai);
        cmd.Parameters.AddWithValue("@ng", phien.HoVaTen);
        cmd.ExecuteNonQuery();

        return (true, $"Đã lưu điểm rèn luyện tháng {phieu.Thang} của {phieu.HoVaTen}.");
    }

    public List<TongHopRenLuyenHocVien> LayBangTongHopRenLuyen(string? maTrungDoi, string namHocXem)
    {
        using var conn = db.MoKetNoi();

        // 1. Tải danh sách trung đội & chuỗi các năm học để xác định thứ tự năm 1 (1.0), năm 2 (1.1), năm 3 (1.2)...
        var mapNamHocTrungDoi = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        using (var tdCmd = new SqlCommand("SELECT MaTrungDoi, CacNamHoc FROM TrungDoi", conn))
        using (var tr = tdCmd.ExecuteReader())
        {
            while (tr.Read())
            {
                var cacNam = tr.GetString(1)
                    .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList();
                mapNamHocTrungDoi[tr.GetString(0)] = cacNam;
            }
        }

        // 2. Tải danh sách học viên
        var dsHocVien = new List<(string MaHV, string HoTen, string MaTD, string TenTD, string TenA, string? ChucVu)>();
        using (var hvCmd = new SqlCommand("""
            SELECT hv.MaHocVien, hv.HoVaTen, hv.MaTrungDoi, td.TenTrungDoi, a.TenTieuDoi, hv.MaChucVu
            FROM HocVien hv
            INNER JOIN TrungDoi td ON td.MaTrungDoi = hv.MaTrungDoi
            INNER JOIN TieuDoi a ON a.MaTieuDoi = hv.MaTieuDoi
            WHERE (@td IS NULL OR hv.MaTrungDoi = @td)
            """, conn))
        {
            hvCmd.Parameters.AddWithValue("@td", string.IsNullOrWhiteSpace(maTrungDoi) ? DBNull.Value : maTrungDoi);
            using var hr = hvCmd.ExecuteReader();
            while (hr.Read())
                dsHocVien.Add((hr.GetString(0), hr.GetString(1), hr.GetString(2), hr.GetString(3), hr.GetString(4), KetNoiCSDL.DocChuoiNull(hr, 5)));
        }

        // 3. Tải tất cả điểm rèn luyện đã được GVCN xác nhận
        var dsDiem = new List<(string MaHV, string NamHoc, int HocKy, decimal Diem)>();
        using (var dCmd = new SqlCommand("""
            SELECT MaHocVien, NamHoc, HocKy, DiemGVCNXacNhan
            FROM DiemRenLuyenThang
            WHERE TrangThai = N'DaXacNhan' AND DiemGVCNXacNhan IS NOT NULL
            """, conn))
        using (var dr = dCmd.ExecuteReader())
        {
            while (dr.Read())
                dsDiem.Add((dr.GetString(0), dr.GetString(1), dr.GetInt32(2), dr.GetDecimal(3)));
        }

        var ketQua = new List<TongHopRenLuyenHocVien>();
        foreach (var hv in dsHocVien)
        {
            var diemCuaHV = dsDiem.Where(x => x.MaHV == hv.MaHV).ToList();

            var hk1 = TinhDiemService.TinhDiemRenLuyenHocKy(
                diemCuaHV.Where(x => x.NamHoc == namHocXem && x.HocKy == 1).Select(x => x.Diem));
            var hk2 = TinhDiemService.TinhDiemRenLuyenHocKy(
                diemCuaHV.Where(x => x.NamHoc == namHocXem && x.HocKy == 2).Select(x => x.Diem));

            var cacHKTrongNam = new List<decimal>();
            if (hk1.HasValue) cacHKTrongNam.Add(hk1.Value);
            if (hk2.HasValue) cacHKTrongNam.Add(hk2.Value);
            var diemNam = TinhDiemService.TinhDiemRenLuyenNamHoc(cacHKTrongNam);

            // Tính điểm toàn khóa theo danh sách năm học của Trung đội (1.0, 1.1, 1.2...)
            var dsNamKhoa = mapNamHocTrungDoi.TryGetValue(hv.MaTD, out var l) && l.Count > 0
                ? l
                : diemCuaHV.Select(x => x.NamHoc).Distinct().OrderBy(x => x).ToList();

            var diemTungNam = new List<(string NamHoc, int ChiSo, decimal Diem)>();
            for (int i = 0; i < dsNamKhoa.Count; i++)
            {
                var nh = dsNamKhoa[i];
                var dHK1 = TinhDiemService.TinhDiemRenLuyenHocKy(diemCuaHV.Where(x => x.NamHoc == nh && x.HocKy == 1).Select(x => x.Diem));
                var dHK2 = TinhDiemService.TinhDiemRenLuyenHocKy(diemCuaHV.Where(x => x.NamHoc == nh && x.HocKy == 2).Select(x => x.Diem));
                var dsHK = new List<decimal>();
                if (dHK1.HasValue) dsHK.Add(dHK1.Value);
                if (dHK2.HasValue) dsHK.Add(dHK2.Value);
                var tbNam = TinhDiemService.TinhDiemRenLuyenNamHoc(dsHK);
                if (tbNam.HasValue)
                    diemTungNam.Add((nh, i, tbNam.Value));
            }

            var (diemToanKhoa, chiTietHeSo) = TinhDiemService.TinhDiemRenLuyenToanKhoa(diemTungNam);

            ketQua.Add(new TongHopRenLuyenHocVien
            {
                MaHocVien = hv.MaHV,
                HoVaTen = hv.HoTen,
                MaTrungDoi = hv.MaTD,
                TenTrungDoi = hv.TenTD,
                TenTieuDoi = hv.TenA,
                MaChucVu = hv.ChucVu,
                NamHocDangXem = namHocXem,
                DiemHocKy1 = hk1,
                DiemHocKy2 = hk2,
                DiemNamHoc = diemNam,
                XepLoaiNamHoc = TinhDiemService.XepLoaiRenLuyen(diemNam),
                DiemToanKhoa = diemToanKhoa,
                XepLoaiToanKhoa = TinhDiemService.XepLoaiRenLuyen(diemToanKhoa),
                ChiTietHeSoNam = chiTietHeSo
            });
        }

        // Sắp xếp ổn định bằng thuật toán MergeSort của dự án theo Điểm toàn khóa giảm dần
        return MergeSort.Sort(ketQua, (a, b) => (a.DiemToanKhoa ?? -1m) > (b.DiemToanKhoa ?? -1m));
    }

    // ==================== KHEN THƯỞNG & KỶ LUẬT ====================

    public List<KhenThuongKyLuat> LayDanhSachKhenThuongKyLuat(string? maTrungDoi = null, string? loaiHoSo = null, string? maHocVien = null)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT kt.MaHoSo, kt.MaHocVien, hv.HoVaTen, hv.MaTrungDoi, td.TenTrungDoi, a.TenTieuDoi,
                   kt.LoaiHoSo, kt.HinhThuc, kt.SoQuyetDinh, kt.NgayQuyetDinh, kt.CapQuyetDinh, kt.NoiDung
            FROM KhenThuongKyLuat kt
            INNER JOIN HocVien hv ON hv.MaHocVien = kt.MaHocVien
            INNER JOIN TrungDoi td ON td.MaTrungDoi = hv.MaTrungDoi
            INNER JOIN TieuDoi a ON a.MaTieuDoi = hv.MaTieuDoi
            WHERE (@td IS NULL OR hv.MaTrungDoi = @td)
              AND (@loai IS NULL OR kt.LoaiHoSo = @loai)
              AND (@hv IS NULL OR kt.MaHocVien = @hv)
            ORDER BY kt.NgayQuyetDinh DESC, kt.MaHoSo DESC
            """, conn);
        cmd.Parameters.AddWithValue("@td", string.IsNullOrWhiteSpace(maTrungDoi) ? DBNull.Value : maTrungDoi);
        cmd.Parameters.AddWithValue("@loai", string.IsNullOrWhiteSpace(loaiHoSo) ? DBNull.Value : loaiHoSo);
        cmd.Parameters.AddWithValue("@hv", string.IsNullOrWhiteSpace(maHocVien) ? DBNull.Value : maHocVien);

        using var r = cmd.ExecuteReader();
        var ds = new List<KhenThuongKyLuat>();
        while (r.Read())
            ds.Add(new KhenThuongKyLuat
            {
                MaHoSo = r.GetInt32(0),
                MaHocVien = r.GetString(1),
                HoVaTen = r.GetString(2),
                MaTrungDoi = r.GetString(3),
                TenTrungDoi = r.GetString(4),
                TenTieuDoi = r.GetString(5),
                LoaiHoSo = r.GetString(6),
                HinhThuc = r.GetString(7),
                SoQuyetDinh = r.GetString(8),
                NgayQuyetDinh = r.GetDateTime(9),
                CapQuyetDinh = r.GetString(10),
                NoiDung = r.GetString(11)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuKhenThuongKyLuat(ThongTinPhienDangNhap phien, KhenThuongKyLuat hs)
    {
        if (!phien.LaCanBoHoacAdmin)
            return (false, "Chỉ Cán bộ hoặc Admin mới có quyền cập nhật hồ sơ khen thưởng, kỷ luật.");
        if (string.IsNullOrWhiteSpace(hs.MaHocVien) || string.IsNullOrWhiteSpace(hs.HinhThuc) || string.IsNullOrWhiteSpace(hs.NoiDung))
            return (false, "Vui lòng điền đầy đủ Học viên, Hình thức và Nội dung quyết định.");

        using var conn = db.MoKetNoi();
        string sql = hs.MaHoSo == 0
            ? """
              INSERT INTO KhenThuongKyLuat (MaHocVien, LoaiHoSo, HinhThuc, SoQuyetDinh, NgayQuyetDinh, CapQuyetDinh, NoiDung)
              VALUES (@hv, @l, @ht, @sqd, @nqd, @cqd, @nd)
              """
            : """
              UPDATE KhenThuongKyLuat
              SET MaHocVien=@hv, LoaiHoSo=@l, HinhThuc=@ht, SoQuyetDinh=@sqd, NgayQuyetDinh=@nqd, CapQuyetDinh=@cqd, NoiDung=@nd
              WHERE MaHoSo=@id
              """;
        using var cmd = new SqlCommand(sql, conn);
        if (hs.MaHoSo != 0) cmd.Parameters.AddWithValue("@id", hs.MaHoSo);
        cmd.Parameters.AddWithValue("@hv", hs.MaHocVien);
        cmd.Parameters.AddWithValue("@l", hs.LoaiHoSo);
        cmd.Parameters.AddWithValue("@ht", hs.HinhThuc.Trim());
        cmd.Parameters.AddWithValue("@sqd", hs.SoQuyetDinh.Trim());
        cmd.Parameters.AddWithValue("@nqd", hs.NgayQuyetDinh.Date);
        cmd.Parameters.AddWithValue("@cqd", hs.CapQuyetDinh.Trim());
        cmd.Parameters.AddWithValue("@nd", hs.NoiDung.Trim());
        cmd.ExecuteNonQuery();
        return (true, "Đã lưu hồ sơ Khen thưởng / Kỷ luật.");
    }

    public (bool ThanhCong, string ThongBao) XoaKhenThuongKyLuat(ThongTinPhienDangNhap phien, int maHoSo)
    {
        if (!phien.LaCanBoHoacAdmin) return (false, "Không đủ quyền xóa.");
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("DELETE FROM KhenThuongKyLuat WHERE MaHoSo = @id", conn);
        cmd.Parameters.AddWithValue("@id", maHoSo);
        cmd.ExecuteNonQuery();
        return (true, "Đã xóa bản ghi.");
    }
}
