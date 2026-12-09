using Microsoft.Data.SqlClient;
using SchoolDashboard.Models;

namespace SchoolDashboard.Data;

public class QuanSoDieuHanhRepository(KetNoiCSDL db, HocTapRenLuyenRepository hocTapRepo)
{
    // ==================== ĐĂNG KÝ NGHỈ TRANH THỦ & THÔNG BÁO ====================

    public List<NghiTranhThu> LayDanhSachNghiTranhThu(string? maTrungDoi = null, string? maHocVien = null, string? trangThai = null)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT n.MaNghiTranhThu, n.MaHocVien, hv.HoVaTen, hv.MaTrungDoi, td.TenTrungDoi,
                   hv.MaTieuDoi, a.TenTieuDoi, n.NgayNghi, n.TuGio, n.DenGio, n.LyDo, n.DiaDiemNghi, n.SoDienThoaiLienHe,
                   n.TrangThai, n.NguoiGiaiQuyetGVCN, n.YKienGVCN, n.ThoiGianGVCN,
                   n.NguoiGiaiQuyetPQLHV, n.YKienPQLHV, n.ThoiGianPQLHV, n.ThoiGianDangKy
            FROM NghiTranhThu n
            INNER JOIN HocVien hv ON hv.MaHocVien = n.MaHocVien
            INNER JOIN TrungDoi td ON td.MaTrungDoi = hv.MaTrungDoi
            INNER JOIN TieuDoi a ON a.MaTieuDoi = hv.MaTieuDoi
            WHERE (@td IS NULL OR hv.MaTrungDoi = @td)
              AND (@hv IS NULL OR n.MaHocVien = @hv)
              AND (@tt IS NULL OR n.TrangThai = @tt)
            ORDER BY n.NgayNghi DESC, n.ThoiGianDangKy DESC
            """, conn);
        cmd.Parameters.AddWithValue("@td", string.IsNullOrWhiteSpace(maTrungDoi) ? DBNull.Value : maTrungDoi);
        cmd.Parameters.AddWithValue("@hv", string.IsNullOrWhiteSpace(maHocVien) ? DBNull.Value : maHocVien);
        cmd.Parameters.AddWithValue("@tt", string.IsNullOrWhiteSpace(trangThai) ? DBNull.Value : trangThai);

        using var r = cmd.ExecuteReader();
        var ds = new List<NghiTranhThu>();
        while (r.Read())
            ds.Add(DocBanGhiNghiTranhThu(r));
        return ds;
    }

    public NghiTranhThu? LayNghiTranhThuTheoMa(string maNghiTranhThu)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT n.MaNghiTranhThu, n.MaHocVien, hv.HoVaTen, hv.MaTrungDoi, td.TenTrungDoi,
                   hv.MaTieuDoi, a.TenTieuDoi, n.NgayNghi, n.TuGio, n.DenGio, n.LyDo, n.DiaDiemNghi, n.SoDienThoaiLienHe,
                   n.TrangThai, n.NguoiGiaiQuyetGVCN, n.YKienGVCN, n.ThoiGianGVCN,
                   n.NguoiGiaiQuyetPQLHV, n.YKienPQLHV, n.ThoiGianPQLHV, n.ThoiGianDangKy
            FROM NghiTranhThu n
            INNER JOIN HocVien hv ON hv.MaHocVien = n.MaHocVien
            INNER JOIN TrungDoi td ON td.MaTrungDoi = hv.MaTrungDoi
            INNER JOIN TieuDoi a ON a.MaTieuDoi = hv.MaTieuDoi
            WHERE n.MaNghiTranhThu = @m
            """, conn);
        cmd.Parameters.AddWithValue("@m", maNghiTranhThu);
        using var r = cmd.ExecuteReader();
        return r.Read() ? DocBanGhiNghiTranhThu(r) : null;
    }

    private static NghiTranhThu DocBanGhiNghiTranhThu(SqlDataReader r) => new()
    {
        MaNghiTranhThu = r.GetString(0),
        MaHocVien = r.GetString(1),
        HoVaTen = r.GetString(2),
        MaTrungDoi = r.GetString(3),
        TenTrungDoi = r.GetString(4),
        MaTieuDoi = r.GetString(5),
        TenTieuDoi = r.GetString(6),
        NgayNghi = r.GetDateTime(7),
        TuGio = r.GetTimeSpan(8),
        DenGio = r.GetTimeSpan(9),
        LyDo = r.GetString(10),
        DiaDiemNghi = r.GetString(11),
        SoDienThoaiLienHe = r.GetString(12),
        TrangThai = r.GetString(13),
        NguoiGiaiQuyetGVCN = KetNoiCSDL.DocChuoiNull(r, 14),
        YKienGVCN = r.GetString(15),
        ThoiGianGVCN = KetNoiCSDL.DocNgayNull(r, 16),
        NguoiGiaiQuyetPQLHV = KetNoiCSDL.DocChuoiNull(r, 17),
        YKienPQLHV = r.GetString(18),
        ThoiGianPQLHV = KetNoiCSDL.DocNgayNull(r, 19),
        ThoiGianDangKy = r.GetDateTime(20)
    };

    public (bool ThanhCong, string ThongBao) DangKyNghiTranhThu(ThongTinPhienDangNhap phien, NghiTranhThu don)
    {
        if (phien.LaHocVien && !string.Equals(phien.MaHocVien, don.MaHocVien, StringComparison.OrdinalIgnoreCase))
            return (false, "Học viên chỉ được đăng ký nghỉ tranh thủ cho bản thân.");
        if (string.IsNullOrWhiteSpace(don.MaHocVien) || string.IsNullOrWhiteSpace(don.LyDo) || string.IsNullOrWhiteSpace(don.DiaDiemNghi))
            return (false, "Vui lòng điền đầy đủ Lý do và Địa điểm nghỉ tranh thủ.");
        if (don.DenGio <= don.TuGio)
            return (false, "Giờ kết thúc nghỉ trong ngày phải sau giờ bắt đầu.");

        using var conn = db.MoKetNoi();
        using var tx = conn.BeginTransaction();
        try
        {
            string tienTo = $"NTT-{don.NgayNghi:yyyyMMdd}-";
            int stt;
            using (var cntCmd = new SqlCommand(
                "SELECT COUNT(1) + 1 FROM NghiTranhThu WHERE MaNghiTranhThu LIKE @p + '%'", conn, tx))
            {
                cntCmd.Parameters.AddWithValue("@p", tienTo);
                stt = (int)cntCmd.ExecuteScalar()!;
            }
            string maDon = $"{tienTo}{stt:D2}";
            while (true)
            {
                using var chk = new SqlCommand("SELECT COUNT(1) FROM NghiTranhThu WHERE MaNghiTranhThu = @m", conn, tx);
                chk.Parameters.AddWithValue("@m", maDon);
                if ((int)chk.ExecuteScalar()! == 0) break;
                stt++;
                maDon = $"{tienTo}{stt:D2}";
            }

            // Lấy họ tên & trung đội học viên để gửi thông báo trình GVCN
            string hoTen = "";
            string maTD = "";
            using (var hvCmd = new SqlCommand("SELECT HoVaTen, MaTrungDoi FROM HocVien WHERE MaHocVien = @hv", conn, tx))
            {
                hvCmd.Parameters.AddWithValue("@hv", don.MaHocVien);
                using var hr = hvCmd.ExecuteReader();
                if (!hr.Read()) return (false, "Không tìm thấy hồ sơ học viên.");
                hoTen = hr.GetString(0);
                maTD = hr.GetString(1);
            }

            using (var ins = new SqlCommand("""
                INSERT INTO NghiTranhThu (MaNghiTranhThu, MaHocVien, NgayNghi, TuGio, DenGio, LyDo, DiaDiemNghi, SoDienThoaiLienHe, TrangThai)
                VALUES (@ma, @hv, @ngay, @tu, @den, @ld, @dd, @sdt, N'ChoGVCNDuyet')
                """, conn, tx))
            {
                ins.Parameters.AddWithValue("@ma", maDon);
                ins.Parameters.AddWithValue("@hv", don.MaHocVien);
                ins.Parameters.AddWithValue("@ngay", don.NgayNghi.Date);
                ins.Parameters.AddWithValue("@tu", don.TuGio);
                ins.Parameters.AddWithValue("@den", don.DenGio);
                ins.Parameters.AddWithValue("@ld", don.LyDo.Trim());
                ins.Parameters.AddWithValue("@dd", don.DiaDiemNghi.Trim());
                ins.Parameters.AddWithValue("@sdt", don.SoDienThoaiLienHe.Trim());
                ins.ExecuteNonQuery();
            }

            TaoThongBaoNoiBo(conn, tx,
                $"Đơn nghỉ tranh thủ mới ({maDon})",
                $"Học viên {hoTen} ({maTD}) đăng ký nghỉ ngày {don.NgayNghi:dd/MM/yyyy} ({don.TuGio:hh\\:mm} - {don.DenGio:hh\\:mm}), kính trình GVCN giải quyết.",
                "NghiTranhThu", maDon, "/nghi-tranh-thu", CapQuyenHangSo.GVCN, maTD, null);

            tx.Commit();
            return (true, $"Đã gửi đơn nghỉ tranh thủ mã {maDon} trình GVCN giải quyết.");
        }
        catch (SqlException ex)
        {
            tx.Rollback();
            return (false, $"Lỗi gửi đơn: {ex.Message}");
        }
    }

    public (bool ThanhCong, string ThongBao) GiaiQuyetNghiTranhThu(
        ThongTinPhienDangNhap phien, string maDon, bool dongY, string yKien)
    {
        if (!phien.LaCanBoHoacAdmin)
            return (false, "Bạn không có thẩm quyền giải quyết đơn nghỉ tranh thủ.");

        var don = LayNghiTranhThuTheoMa(maDon);
        if (don is null) return (false, "Không tìm thấy đơn nghỉ tranh thủ.");

        using var conn = db.MoKetNoi();
        using var tx = conn.BeginTransaction();
        try
        {
            // Trường hợp 1: GVCN giải quyết bước 1 -> trình Lãnh đạo PQLHV (hoặc Từ chối)
            if (phien.LaGVCN)
            {
                if (don.TrangThai != "ChoGVCNDuyet")
                    return (false, "Đơn này không còn ở bước chờ GVCN giải quyết.");

                string trangThaiMoi = dongY ? "ChoPQLHVDuyet" : "TuChoi";
                using var upd = new SqlCommand("""
                    UPDATE NghiTranhThu
                    SET TrangThai = @tt, NguoiGiaiQuyetGVCN = @ng, YKienGVCN = @yk, ThoiGianGVCN = GETDATE()
                    WHERE MaNghiTranhThu = @ma
                    """, conn, tx);
                upd.Parameters.AddWithValue("@tt", trangThaiMoi);
                upd.Parameters.AddWithValue("@ng", phien.HoVaTen);
                upd.Parameters.AddWithValue("@yk", string.IsNullOrWhiteSpace(yKien)
                    ? (dongY ? "Nhất trí, kính trình Lãnh đạo PQLHV giải quyết." : "Không đồng ý.")
                    : yKien.Trim());
                upd.Parameters.AddWithValue("@ma", maDon);
                upd.ExecuteNonQuery();

                if (dongY)
                {
                    TaoThongBaoNoiBo(conn, tx,
                        $"Trình Lãnh đạo PQLHV duyệt đơn {maDon}",
                        $"GVCN {phien.HoVaTen} đã xét đơn nghỉ tranh thủ của {don.HoVaTen} ({don.MaTrungDoi}), trình Lãnh đạo PQLHV phê duyệt.",
                        "NghiTranhThu", maDon, "/nghi-tranh-thu", CapQuyenHangSo.LanhDaoPQLHV, don.MaTrungDoi, null);
                }
                else
                {
                    TaoThongBaoNoiBo(conn, tx,
                        $"Đơn nghỉ tranh thủ {maDon} không được duyệt",
                        $"GVCN {phien.HoVaTen} không giải quyết đơn nghỉ ngày {don.NgayNghi:dd/MM/yyyy}. Ý kiến: {yKien}",
                        "NghiTranhThu", maDon, "/nghi-tranh-thu", null, null, don.MaHocVien);
                }

                tx.Commit();
                return (true, dongY
                    ? $"GVCN đã xét duyệt và trình đơn {maDon} lên Lãnh đạo Phòng QLHV."
                    : $"Đã từ chối đơn {maDon}.");
            }

            // Trường hợp 2: Lãnh đạo PQLHV (hoặc Admin) giải quyết trực tiếp hoặc duyệt cấp 2 -> Đã giải quyết nghỉ tranh thủ!
            if (phien.LaLanhDaoPQLHV || phien.LaAdmin)
            {
                string trangThaiMoi = dongY ? "DaDuyet" : "TuChoi";
                using var upd = new SqlCommand("""
                    UPDATE NghiTranhThu
                    SET TrangThai = @tt, NguoiGiaiQuyetPQLHV = @ng, YKienPQLHV = @yk, ThoiGianPQLHV = GETDATE()
                    WHERE MaNghiTranhThu = @ma
                    """, conn, tx);
                upd.Parameters.AddWithValue("@tt", trangThaiMoi);
                upd.Parameters.AddWithValue("@ng", phien.HoVaTen);
                upd.Parameters.AddWithValue("@yk", string.IsNullOrWhiteSpace(yKien)
                    ? (dongY ? "Đồng ý giải quyết nghỉ tranh thủ trong ngày." : "Không giải quyết.")
                    : yKien.Trim());
                upd.Parameters.AddWithValue("@ma", maDon);
                upd.ExecuteNonQuery();

                TaoThongBaoNoiBo(conn, tx,
                    dongY ? $"Đã giải quyết nghỉ tranh thủ ({maDon})" : $"Từ chối nghỉ tranh thủ ({maDon})",
                    dongY
                        ? $"Lãnh đạo PQLHV ({phien.HoVaTen}) đã phê duyệt đơn {maDon} ngày {don.NgayNghi:dd/MM/yyyy} ({don.TuGio:hh\\:mm} - {don.DenGio:hh\\:mm})."
                        : $"Lãnh đạo PQLHV không phê duyệt đơn {maDon}. Ý kiến: {yKien}",
                    "NghiTranhThu", maDon, "/nghi-tranh-thu", null, null, don.MaHocVien);

                tx.Commit();
                return (true, dongY
                    ? $"Đã phê duyệt chính thức nghỉ tranh thủ {maDon} cho học viên {don.HoVaTen}."
                    : $"Đã từ chối đơn {maDon}.");
            }

            return (false, "Không xác định được cấp phê duyệt.");
        }
        catch (SqlException ex)
        {
            tx.Rollback();
            return (false, $"Lỗi giải quyết đơn: {ex.Message}");
        }
    }

    private static void TaoThongBaoNoiBo(
        SqlConnection conn, SqlTransaction tx, string tieuDe, string noiDung,
        string loai, string? thamChieu, string? duongDan,
        string? capQuyenNhan, string? maTrungDoiNhan, string? maNguoiNhan)
    {
        using var cmd = new SqlCommand("""
            INSERT INTO ThongBaoHeThong (TieuDe, NoiDung, LoaiThongBao, MaThamChieu, DuongDan, CapQuyenNhan, MaTrungDoiNhan, MaNguoiNhan)
            VALUES (@td, @nd, @l, @tc, @dd, @cq, @mtd, @mn)
            """, conn, tx);
        cmd.Parameters.AddWithValue("@td", tieuDe);
        cmd.Parameters.AddWithValue("@nd", noiDung);
        cmd.Parameters.AddWithValue("@l", loai);
        cmd.Parameters.AddWithValue("@tc", (object?)thamChieu ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@dd", (object?)duongDan ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cq", (object?)capQuyenNhan ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@mtd", (object?)maTrungDoiNhan ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@mn", (object?)maNguoiNhan ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public List<ThongBaoHeThong> LayThongBaoChoPhien(ThongTinPhienDangNhap phien, int gioiHan = 15)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT TOP (@top) MaThongBao, TieuDe, NoiDung, LoaiThongBao, MaThamChieu, DuongDan,
                   CapQuyenNhan, MaTrungDoiNhan, MaNguoiNhan, DaDoc, ThoiGianTao
            FROM ThongBaoHeThong
            WHERE (@isAdmin = 1)
               OR (MaNguoiNhan IS NOT NULL AND (MaNguoiNhan = @maHV OR MaNguoiNhan = @maCB OR MaNguoiNhan = @user))
               OR (CapQuyenNhan = @quyen AND (MaTrungDoiNhan IS NULL OR @maTD IS NULL OR MaTrungDoiNhan = @maTD))
            ORDER BY DaDoc ASC, ThoiGianTao DESC
            """, conn);
        cmd.Parameters.AddWithValue("@top", gioiHan);
        cmd.Parameters.AddWithValue("@isAdmin", phien.LaAdmin || phien.LaLanhDaoPQLHV ? 1 : 0);
        cmd.Parameters.AddWithValue("@maHV", (object?)phien.MaHocVien ?? "");
        cmd.Parameters.AddWithValue("@maCB", (object?)phien.MaCanBo ?? "");
        cmd.Parameters.AddWithValue("@user", phien.TenDangNhap);
        cmd.Parameters.AddWithValue("@quyen", phien.CapQuyen);
        cmd.Parameters.AddWithValue("@maTD", (object?)phien.MaTrungDoi ?? DBNull.Value);

        using var r = cmd.ExecuteReader();
        var ds = new List<ThongBaoHeThong>();
        while (r.Read())
            ds.Add(new ThongBaoHeThong
            {
                MaThongBao = r.GetInt32(0),
                TieuDe = r.GetString(1),
                NoiDung = r.GetString(2),
                LoaiThongBao = r.GetString(3),
                MaThamChieu = KetNoiCSDL.DocChuoiNull(r, 4),
                DuongDan = KetNoiCSDL.DocChuoiNull(r, 5),
                CapQuyenNhan = KetNoiCSDL.DocChuoiNull(r, 6),
                MaTrungDoiNhan = KetNoiCSDL.DocChuoiNull(r, 7),
                MaNguoiNhan = KetNoiCSDL.DocChuoiNull(r, 8),
                DaDoc = r.GetBoolean(9),
                ThoiGianTao = r.GetDateTime(10)
            });
        return ds;
    }

    public void DanhDauDaDocThongBao(int maThongBao)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("UPDATE ThongBaoHeThong SET DaDoc = 1 WHERE MaThongBao = @id", conn);
        cmd.Parameters.AddWithValue("@id", maThongBao);
        cmd.ExecuteNonQuery();
    }

    // ==================== TRỰC, NGHỈ CUỐI TUẦN / LỄ / TẾT (5 CẤP) ====================

    public List<DotTrucNghi> LayDanhSachDotTrucNghi()
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT MaDot, TenDot, LoaiDot, ThoiGianBatDau, ThoiGianKetThuc, GhiChu, NguoiTao, TrangThai
            FROM DotTrucNghi
            ORDER BY ThoiGianBatDau DESC, MaDot DESC
            """, conn);
        using var r = cmd.ExecuteReader();
        var ds = new List<DotTrucNghi>();
        while (r.Read())
            ds.Add(new DotTrucNghi
            {
                MaDot = r.GetInt32(0),
                TenDot = r.GetString(1),
                LoaiDot = r.GetString(2),
                ThoiGianBatDau = r.GetDateTime(3),
                ThoiGianKetThuc = r.GetDateTime(4),
                GhiChu = r.GetString(5),
                NguoiTao = r.GetString(6),
                TrangThai = r.GetString(7)
            });
        return ds;
    }

    // Bước 1: Lãnh đạo PQLHV (hoặc Admin) tạo đợt trực, nghỉ
    public (bool ThanhCong, string ThongBao) TaoDotTrucNghi(ThongTinPhienDangNhap phien, DotTrucNghi dot)
    {
        if (!phien.LaLanhDaoPQLHV && !phien.LaAdmin)
            return (false, "Chỉ Lãnh đạo Phòng QLHV (hoặc Admin) mới có thẩm quyền tạo đợt trực, nghỉ lễ/tết/cuối tuần.");
        if (string.IsNullOrWhiteSpace(dot.TenDot))
            return (false, "Vui lòng nhập Tên đợt trực, nghỉ.");
        if (dot.ThoiGianKetThuc <= dot.ThoiGianBatDau)
            return (false, "Thời gian kết thúc đợt trực, nghỉ phải sau thời gian bắt đầu.");

        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            INSERT INTO DotTrucNghi (TenDot, LoaiDot, ThoiGianBatDau, ThoiGianKetThuc, GhiChu, NguoiTao, TrangThai)
            VALUES (@t, @l, @bd, @kt, @gc, @ng, N'DangTrienKhai')
            """, conn);
        cmd.Parameters.AddWithValue("@t", dot.TenDot.Trim());
        cmd.Parameters.AddWithValue("@l", dot.LoaiDot);
        cmd.Parameters.AddWithValue("@bd", dot.ThoiGianBatDau);
        cmd.Parameters.AddWithValue("@kt", dot.ThoiGianKetThuc);
        cmd.Parameters.AddWithValue("@gc", dot.GhiChu.Trim());
        cmd.Parameters.AddWithValue("@ng", phien.HoVaTen);
        cmd.ExecuteNonQuery();
        return (true, $"Đã khởi tạo đợt '{dot.TenDot}'.");
    }

    public List<ChiTieuTrucTrungDoi> LayChiTieuTrungDoiTheoDot(int maDot)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT ISNULL(ct.MaChiTieuTrungDoi, 0), td.MaTrungDoi, td.TenTrungDoi,
                   (SELECT COUNT(1) FROM HocVien hv WHERE hv.MaTrungDoi = td.MaTrungDoi),
                   ISNULL(ct.SoLuongTruc, 0), ISNULL(ct.NguoiGiao, N''), ISNULL(ct.GhiChu, N'')
            FROM TrungDoi td
            LEFT JOIN ChiTieuTrucTrungDoi ct ON ct.MaTrungDoi = td.MaTrungDoi AND ct.MaDot = @dot
            ORDER BY td.MaTrungDoi
            """, conn);
        cmd.Parameters.AddWithValue("@dot", maDot);
        using var r = cmd.ExecuteReader();
        var ds = new List<ChiTieuTrucTrungDoi>();
        while (r.Read())
            ds.Add(new ChiTieuTrucTrungDoi
            {
                MaChiTieuTrungDoi = r.GetInt32(0),
                MaDot = maDot,
                MaTrungDoi = r.GetString(1),
                TenTrungDoi = r.GetString(2),
                TongQuanSoTrungDoi = r.GetInt32(3),
                SoLuongTruc = r.GetInt32(4),
                NguoiGiao = r.GetString(5),
                GhiChu = r.GetString(6)
            });
        return ds;
    }

    // Bước 2: GVCN đưa ra số lượng trực của trung đội
    public (bool ThanhCong, string ThongBao) GiaoChiTieuTrucTrungDoi(
        ThongTinPhienDangNhap phien, ChiTieuTrucTrungDoi ct)
    {
        if (!phien.LaCanBoHoacAdmin)
            return (false, "Chỉ GVCN (hoặc Lãnh đạo PQLHV/Admin) mới được định mức số lượng trực của trung đội.");
        if (ct.SoLuongTruc < 0 || ct.SoLuongTruc > ct.TongQuanSoTrungDoi)
            return (false, $"Số lượng trực phải nằm trong khoảng từ 0 đến {ct.TongQuanSoTrungDoi}.");

        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            IF EXISTS (SELECT 1 FROM ChiTieuTrucTrungDoi WHERE MaDot = @dot AND MaTrungDoi = @td)
                UPDATE ChiTieuTrucTrungDoi SET SoLuongTruc=@sl, NguoiGiao=@ng, GhiChu=@gc WHERE MaDot=@dot AND MaTrungDoi=@td
            ELSE
                INSERT INTO ChiTieuTrucTrungDoi (MaDot, MaTrungDoi, SoLuongTruc, NguoiGiao, GhiChu)
                VALUES (@dot, @td, @sl, @ng, @gc)
            """, conn);
        cmd.Parameters.AddWithValue("@dot", ct.MaDot);
        cmd.Parameters.AddWithValue("@td", ct.MaTrungDoi);
        cmd.Parameters.AddWithValue("@sl", ct.SoLuongTruc);
        cmd.Parameters.AddWithValue("@ng", phien.HoVaTen);
        cmd.Parameters.AddWithValue("@gc", ct.GhiChu.Trim());
        cmd.ExecuteNonQuery();
        return (true, $"GVCN đã giao định mức {ct.SoLuongTruc} quân số trực cho {ct.TenTrungDoi}.");
    }

    public List<ChiTieuTrucTieuDoi> LayChiTieuTieuDoiTheoDot(int maDot, string maTrungDoi)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT ISNULL(ct.MaChiTieuTieuDoi, 0), a.MaTieuDoi, a.TenTieuDoi,
                   (SELECT COUNT(1) FROM HocVien hv WHERE hv.MaTieuDoi = a.MaTieuDoi),
                   ISNULL(ct.SoLuongTrucGiao, 0),
                   (SELECT COUNT(1) FROM PhanCongTrucNghiHocVien pc
                    INNER JOIN HocVien hv2 ON hv2.MaHocVien = pc.MaHocVien
                    WHERE pc.MaDot = @dot AND hv2.MaTieuDoi = a.MaTieuDoi AND pc.NhiemVu = N'Truc'),
                   ISNULL(ct.NguoiGiao, N'')
            FROM TieuDoi a
            LEFT JOIN ChiTieuTrucTieuDoi ct ON ct.MaTieuDoi = a.MaTieuDoi AND ct.MaDot = @dot
            WHERE a.MaTrungDoi = @td
            ORDER BY a.ThuTu
            """, conn);
        cmd.Parameters.AddWithValue("@dot", maDot);
        cmd.Parameters.AddWithValue("@td", maTrungDoi);
        using var r = cmd.ExecuteReader();
        var ds = new List<ChiTieuTrucTieuDoi>();
        while (r.Read())
            ds.Add(new ChiTieuTrucTieuDoi
            {
                MaChiTieuTieuDoi = r.GetInt32(0),
                MaDot = maDot,
                MaTrungDoi = maTrungDoi,
                MaTieuDoi = r.GetString(1),
                TenTieuDoi = r.GetString(2),
                QuanSoTieuDoi = r.GetInt32(3),
                SoLuongTrucGiao = r.GetInt32(4),
                SoLuongDaLapDanhSach = r.GetInt32(5),
                NguoiGiao = r.GetString(6)
            });
        return ds;
    }

    // Bước 3: BT/BP giao chỉ tiêu trực cho từng tiểu đội
    public (bool ThanhCong, string ThongBao) GiaoChiTieuChoCacTieuDoi(
        ThongTinPhienDangNhap phien, int maDot, string maTrungDoi, List<ChiTieuTrucTieuDoi> danhSachChiTieu)
    {
        bool duQuyen = phien.LaCanBoHoacAdmin || (phien.LaBT_BP && phien.MaTrungDoi == maTrungDoi);
        if (!duQuyen)
            return (false, "Chỉ Trung đội trưởng/Trung đội phó (BT/BP) hoặc Cán bộ quản lý mới được giao chỉ tiêu trực cho tiểu đội.");

        var chiTieuTD = LayChiTieuTrungDoiTheoDot(maDot).FirstOrDefault(x => x.MaTrungDoi == maTrungDoi);
        int dinhMucTD = chiTieuTD?.SoLuongTruc ?? 0;
        int tongPhanBo = danhSachChiTieu.Sum(x => x.SoLuongTrucGiao);

        if (dinhMucTD > 0 && tongPhanBo != dinhMucTD)
            return (false, $"Tổng chỉ tiêu giao các tiểu đội ({tongPhanBo}) phải khớp với số lượng trực GVCN giao cho trung đội ({dinhMucTD}).");

        foreach (var item in danhSachChiTieu)
        {
            if (item.SoLuongTrucGiao < 0 || item.SoLuongTrucGiao > item.QuanSoTieuDoi)
                return (false, $"Chỉ tiêu của {item.TenTieuDoi} không hợp lệ (tối đa {item.QuanSoTieuDoi}).");
        }

        using var conn = db.MoKetNoi();
        using var tx = conn.BeginTransaction();
        try
        {
            foreach (var item in danhSachChiTieu)
            {
                using var cmd = new SqlCommand("""
                    IF EXISTS (SELECT 1 FROM ChiTieuTrucTieuDoi WHERE MaDot = @dot AND MaTieuDoi = @a)
                        UPDATE ChiTieuTrucTieuDoi SET SoLuongTrucGiao=@sl, NguoiGiao=@ng WHERE MaDot=@dot AND MaTieuDoi=@a
                    ELSE
                        INSERT INTO ChiTieuTrucTieuDoi (MaDot, MaTrungDoi, MaTieuDoi, SoLuongTrucGiao, NguoiGiao)
                        VALUES (@dot, @td, @a, @sl, @ng)
                    """, conn, tx);
                cmd.Parameters.AddWithValue("@dot", maDot);
                cmd.Parameters.AddWithValue("@td", maTrungDoi);
                cmd.Parameters.AddWithValue("@a", item.MaTieuDoi);
                cmd.Parameters.AddWithValue("@sl", item.SoLuongTrucGiao);
                cmd.Parameters.AddWithValue("@ng", phien.HoVaTen);
                cmd.ExecuteNonQuery();
            }
            tx.Commit();
            return (true, "Đã giao chỉ tiêu quân số trực cho các tiểu đội.");
        }
        catch (SqlException ex)
        {
            tx.Rollback();
            return (false, $"Lỗi phân bổ chỉ tiêu: {ex.Message}");
        }
    }

    public List<PhanCongTrucNghiHocVien> LayDanhSachPhanCongTheoDot(int maDot, string maTrungDoi, string? maTieuDoi = null)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT ISNULL(pc.MaPhanCong, 0), hv.MaHocVien, hv.HoVaTen, hv.MaTrungDoi, hv.MaTieuDoi, a.TenTieuDoi, hv.MaChucVu,
                   ISNULL(pc.NhiemVu, N'ChuaPhanCong'), ISNULL(pc.NguoiLapDanhSach, N''),
                   ISNULL(pc.NoiDangKyNghi, N''), ISNULL(pc.DiaChiNghiChiTiet, N''),
                   ISNULL(pc.SoDienThoaiLienHe, hv.SoDienThoai), ISNULL(pc.NguoiThanLienHe, N''), pc.ThoiGianKeKhai
            FROM HocVien hv
            INNER JOIN TieuDoi a ON a.MaTieuDoi = hv.MaTieuDoi
            LEFT JOIN PhanCongTrucNghiHocVien pc ON pc.MaHocVien = hv.MaHocVien AND pc.MaDot = @dot
            WHERE hv.MaTrungDoi = @td
              AND (@a IS NULL OR hv.MaTieuDoi = @a)
            ORDER BY a.ThuTu, hv.MaHocVien
            """, conn);
        cmd.Parameters.AddWithValue("@dot", maDot);
        cmd.Parameters.AddWithValue("@td", maTrungDoi);
        cmd.Parameters.AddWithValue("@a", string.IsNullOrWhiteSpace(maTieuDoi) ? DBNull.Value : maTieuDoi);

        using var r = cmd.ExecuteReader();
        var ds = new List<PhanCongTrucNghiHocVien>();
        while (r.Read())
            ds.Add(new PhanCongTrucNghiHocVien
            {
                MaPhanCong = r.GetInt32(0),
                MaDot = maDot,
                MaHocVien = r.GetString(1),
                HoVaTen = r.GetString(2),
                MaTrungDoi = r.GetString(3),
                MaTieuDoi = r.GetString(4),
                TenTieuDoi = r.GetString(5),
                MaChucVu = KetNoiCSDL.DocChuoiNull(r, 6),
                NhiemVu = r.GetString(7),
                NguoiLapDanhSach = r.GetString(8),
                NoiDangKyNghi = r.GetString(9),
                DiaChiNghiChiTiet = r.GetString(10),
                SoDienThoaiLienHe = r.GetString(11),
                NguoiThanLienHe = r.GetString(12),
                ThoiGianKeKhai = KetNoiCSDL.DocNgayNull(r, 13)
            });
        return ds;
    }

    // Bước 4: AT/AP dựa vào chỉ tiêu được giao để lập danh sách quân số trực của tiểu đội mình
    public (bool ThanhCong, string ThongBao) LapDanhSachTrucTieuDoi(
        ThongTinPhienDangNhap phien, int maDot, string maTrungDoi, string maTieuDoi, HashSet<string> maHocVienTruc)
    {
        bool duQuyen = phien.LaCanBoHoacAdmin
                       || (phien.LaBT_BP && phien.MaTrungDoi == maTrungDoi)
                       || (phien.LaAT_AP && phien.MaTieuDoi == maTieuDoi);
        if (!duQuyen)
            return (false, "Chỉ Tiểu đội trưởng/Tiểu đội phó (AT/AP) của tiểu đội này mới được lập danh sách quân số trực.");

        var chiTieuA = LayChiTieuTieuDoiTheoDot(maDot, maTrungDoi).FirstOrDefault(x => x.MaTieuDoi == maTieuDoi);
        if (chiTieuA is not null && chiTieuA.SoLuongTrucGiao > 0 && maHocVienTruc.Count != chiTieuA.SoLuongTrucGiao)
            return (false, $"Tiểu đội được giao chỉ tiêu {chiTieuA.SoLuongTrucGiao} đồng chí trực (hiện đang chọn {maHocVienTruc.Count}).");

        var dsTieuDoi = LayDanhSachPhanCongTheoDot(maDot, maTrungDoi, maTieuDoi);

        using var conn = db.MoKetNoi();
        using var tx = conn.BeginTransaction();
        try
        {
            foreach (var hv in dsTieuDoi)
            {
                string nhiemVu = maHocVienTruc.Contains(hv.MaHocVien) ? "Truc" : "DuocNghi";
                using var cmd = new SqlCommand("""
                    IF EXISTS (SELECT 1 FROM PhanCongTrucNghiHocVien WHERE MaDot = @dot AND MaHocVien = @hv)
                        UPDATE PhanCongTrucNghiHocVien
                        SET NhiemVu = @nv, NguoiLapDanhSach = @ng
                        WHERE MaDot = @dot AND MaHocVien = @hv
                    ELSE
                        INSERT INTO PhanCongTrucNghiHocVien (MaDot, MaHocVien, NhiemVu, NguoiLapDanhSach)
                        VALUES (@dot, @hv, @nv, @ng)
                    """, conn, tx);
                cmd.Parameters.AddWithValue("@dot", maDot);
                cmd.Parameters.AddWithValue("@hv", hv.MaHocVien);
                cmd.Parameters.AddWithValue("@nv", nhiemVu);
                cmd.Parameters.AddWithValue("@ng", phien.HoVaTen);
                cmd.ExecuteNonQuery();
            }
            tx.Commit();
            return (true, $"Đã chốt danh sách {maHocVienTruc.Count} đồng chí trực; số còn lại chuyển sang diện được đăng ký nơi nghỉ.");
        }
        catch (SqlException ex)
        {
            tx.Rollback();
            return (false, $"Lỗi lập danh sách trực: {ex.Message}");
        }
    }

    // Bước 5: Học viên được nghỉ điền thông tin nơi đăng ký nghỉ
    public (bool ThanhCong, string ThongBao) KeKhaiNoiDangKyNghi(
        ThongTinPhienDangNhap phien, PhanCongTrucNghiHocVien thongTin)
    {
        bool duQuyen = phien.LaCanBoHoacAdmin ||
                       (phien.LaHocVien && string.Equals(phien.MaHocVien, thongTin.MaHocVien, StringComparison.OrdinalIgnoreCase));
        if (!duQuyen)
            return (false, "Bạn chỉ được phép điền nơi đăng ký nghỉ cho chính mình.");

        if (thongTin.NhiemVu != "DuocNghi")
            return (false, "Học viên này thuộc diện Trực hoặc chưa được phân công nghỉ trong đợt này.");
        if (string.IsNullOrWhiteSpace(thongTin.NoiDangKyNghi) || string.IsNullOrWhiteSpace(thongTin.DiaChiNghiChiTiet))
            return (false, "Vui lòng điền đầy đủ Tỉnh/Thành phố và Địa chỉ chi tiết nơi nghỉ.");

        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            UPDATE PhanCongTrucNghiHocVien
            SET NoiDangKyNghi = @noi, DiaChiNghiChiTiet = @dc, SoDienThoaiLienHe = @sdt,
                NguoiThanLienHe = @nt, ThoiGianKeKhai = GETDATE()
            WHERE MaDot = @dot AND MaHocVien = @hv AND NhiemVu = N'DuocNghi'
            """, conn);
        cmd.Parameters.AddWithValue("@noi", thongTin.NoiDangKyNghi.Trim());
        cmd.Parameters.AddWithValue("@dc", thongTin.DiaChiNghiChiTiet.Trim());
        cmd.Parameters.AddWithValue("@sdt", thongTin.SoDienThoaiLienHe.Trim());
        cmd.Parameters.AddWithValue("@nt", thongTin.NguoiThanLienHe.Trim());
        cmd.Parameters.AddWithValue("@dot", thongTin.MaDot);
        cmd.Parameters.AddWithValue("@hv", thongTin.MaHocVien);
        int rows = cmd.ExecuteNonQuery();
        return rows > 0
            ? (true, $"Đã lưu thông tin nơi đăng ký nghỉ cho {thongTin.HoVaTen}.")
            : (false, "Không tìm thấy phân công nghỉ hợp lệ để cập nhật.");
    }

    // ==================== ĐIỂM DANH QUÂN SỐ HÀNG NGÀY / ĐỘT XUẤT ====================

    public List<PhienDiemDanh> LayDanhSachPhienDiemDanh(string? maTrungDoi = null)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT p.MaPhien, p.MaTrungDoi, td.TenTrungDoi, p.ThoiGianDiemDanh, p.LoaiDiemDanh, p.TenCaDiemDanh,
                   p.MaDotTrucNghi, d.TenDot, p.NguoiThucHien, p.GhiChu,
                   (SELECT COUNT(1) FROM ChiTietDiemDanh c WHERE c.MaPhien = p.MaPhien),
                   (SELECT COUNT(1) FROM ChiTietDiemDanh c WHERE c.MaPhien = p.MaPhien AND c.TrangThai = N'CoMat'),
                   (SELECT COUNT(1) FROM ChiTietDiemDanh c WHERE c.MaPhien = p.MaPhien AND c.TrangThai = N'NghiCoPhep'),
                   (SELECT COUNT(1) FROM ChiTietDiemDanh c WHERE c.MaPhien = p.MaPhien AND c.TrangThai = N'VangKhongPhep'),
                   (SELECT COUNT(1) FROM ChiTietDiemDanh c WHERE c.MaPhien = p.MaPhien AND c.TrangThai = N'CongTacBenhXa')
            FROM PhienDiemDanh p
            INNER JOIN TrungDoi td ON td.MaTrungDoi = p.MaTrungDoi
            LEFT JOIN DotTrucNghi d ON d.MaDot = p.MaDotTrucNghi
            WHERE (@td IS NULL OR p.MaTrungDoi = @td)
            ORDER BY p.ThoiGianDiemDanh DESC, p.MaPhien DESC
            """, conn);
        cmd.Parameters.AddWithValue("@td", string.IsNullOrWhiteSpace(maTrungDoi) ? DBNull.Value : maTrungDoi);

        using var r = cmd.ExecuteReader();
        var ds = new List<PhienDiemDanh>();
        while (r.Read())
            ds.Add(new PhienDiemDanh
            {
                MaPhien = r.GetInt32(0),
                MaTrungDoi = r.GetString(1),
                TenTrungDoi = r.GetString(2),
                ThoiGianDiemDanh = r.GetDateTime(3),
                LoaiDiemDanh = r.GetString(4),
                TenCaDiemDanh = r.GetString(5),
                MaDotTrucNghi = KetNoiCSDL.DocSoNguyenNull(r, 6),
                TenDotTrucNghi = KetNoiCSDL.DocChuoiNull(r, 7),
                NguoiThucHien = r.GetString(8),
                GhiChu = r.GetString(9),
                TongDienDiemDanh = r.GetInt32(10),
                SoCoMat = r.GetInt32(11),
                SoNghiCoPhep = r.GetInt32(12),
                SoVangKhongPhep = r.GetInt32(13),
                SoCongTacBenhXa = r.GetInt32(14)
            });
        return ds;
    }

    public List<ChiTietDiemDanh> LayChiTietPhienDiemDanh(int maPhien)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT c.MaChiTiet, c.MaPhien, c.MaHocVien, hv.HoVaTen, hv.MaTieuDoi, a.TenTieuDoi, hv.MaChucVu,
                   c.TrangThai, c.MaNghiTranhThu, c.GhiChu
            FROM ChiTietDiemDanh c
            INNER JOIN HocVien hv ON hv.MaHocVien = c.MaHocVien
            INNER JOIN TieuDoi a ON a.MaTieuDoi = hv.MaTieuDoi
            WHERE c.MaPhien = @id
            ORDER BY a.ThuTu, hv.MaHocVien
            """, conn);
        cmd.Parameters.AddWithValue("@id", maPhien);
        using var r = cmd.ExecuteReader();
        var ds = new List<ChiTietDiemDanh>();
        while (r.Read())
            ds.Add(new ChiTietDiemDanh
            {
                MaChiTiet = r.GetInt32(0),
                MaPhien = r.GetInt32(1),
                MaHocVien = r.GetString(2),
                HoVaTen = r.GetString(3),
                MaTieuDoi = r.GetString(4),
                TenTieuDoi = r.GetString(5),
                MaChucVu = KetNoiCSDL.DocChuoiNull(r, 6),
                TrangThai = r.GetString(7),
                MaNghiTranhThu = KetNoiCSDL.DocChuoiNull(r, 8),
                GhiChu = r.GetString(9)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao, int MaPhienMoi) TaoPhienDiemDanh(
        ThongTinPhienDangNhap phien, PhienDiemDanh phienMoi)
    {
        bool duQuyen = phien.LaCanBoHoacAdmin ||
                       (phien.LaBT_BP && phien.MaTrungDoi == phienMoi.MaTrungDoi);
        if (!duQuyen)
            return (false, "Chỉ Cán bộ quản lý hoặc Chỉ huy Trung đội (BT/BP) mới được mở phiên điểm danh.", 0);
        if (string.IsNullOrWhiteSpace(phienMoi.MaTrungDoi))
            return (false, "Vui lòng chọn Trung đội cần điểm danh.", 0);

        using var conn = db.MoKetNoi();
        using var tx = conn.BeginTransaction();
        try
        {
            // Tự động nhận diện nếu thời điểm điểm danh nằm trong một đợt trực, nghỉ đang triển khai (nếu chưa chỉ định tay)
            int? maDotApDung = phienMoi.MaDotTrucNghi;
            if (maDotApDung is null)
            {
                using var timDot = new SqlCommand("""
                    SELECT TOP 1 d.MaDot
                    FROM DotTrucNghi d
                    WHERE @tg BETWEEN d.ThoiGianBatDau AND d.ThoiGianKetThuc
                      AND EXISTS (
                          SELECT 1 FROM PhanCongTrucNghiHocVien pc
                          INNER JOIN HocVien hv ON hv.MaHocVien = pc.MaHocVien
                          WHERE pc.MaDot = d.MaDot AND hv.MaTrungDoi = @td AND pc.NhiemVu = N'Truc'
                      )
                    ORDER BY d.MaDot DESC
                    """, conn, tx);
                timDot.Parameters.AddWithValue("@tg", phienMoi.ThoiGianDiemDanh);
                timDot.Parameters.AddWithValue("@td", phienMoi.MaTrungDoi);
                var found = timDot.ExecuteScalar();
                if (found is int idDot) maDotApDung = idDot;
            }

            // Tạo PhienDiemDanh
            int maPhienTao;
            using (var insP = new SqlCommand("""
                INSERT INTO PhienDiemDanh (MaTrungDoi, ThoiGianDiemDanh, LoaiDiemDanh, TenCaDiemDanh, MaDotTrucNghi, NguoiThucHien, GhiChu)
                OUTPUT INSERTED.MaPhien
                VALUES (@td, @tg, @loai, @ca, @dot, @ng, @gc)
                """, conn, tx))
            {
                insP.Parameters.AddWithValue("@td", phienMoi.MaTrungDoi);
                insP.Parameters.AddWithValue("@tg", phienMoi.ThoiGianDiemDanh);
                insP.Parameters.AddWithValue("@loai", phienMoi.LoaiDiemDanh);
                insP.Parameters.AddWithValue("@ca", string.IsNullOrWhiteSpace(phienMoi.TenCaDiemDanh)
                    ? "Điểm danh quân số"
                    : phienMoi.TenCaDiemDanh.Trim());
                insP.Parameters.AddWithValue("@dot", (object?)maDotApDung ?? DBNull.Value);
                insP.Parameters.AddWithValue("@ng", phien.HoVaTen);
                insP.Parameters.AddWithValue("@gc", phienMoi.GhiChu.Trim());
                maPhienTao = (int)insP.ExecuteScalar()!;
            }

            // Xác định danh sách học viên thuộc diện điểm danh:
            // - Nếu thuộc đợt trực, nghỉ: CHỈ điểm danh số đang TRỰC!
            // - Nếu ngày thường: Toàn bộ học viên trung đội.
            var dsMaHV = new List<string>();
            string sqlLayHV = maDotApDung.HasValue
                ? """
                  SELECT hv.MaHocVien
                  FROM HocVien hv
                  INNER JOIN PhanCongTrucNghiHocVien pc ON pc.MaHocVien = hv.MaHocVien
                  WHERE hv.MaTrungDoi = @td AND pc.MaDot = @dot AND pc.NhiemVu = N'Truc'
                  """
                : "SELECT MaHocVien FROM HocVien WHERE MaTrungDoi = @td";

            using (var hvCmd = new SqlCommand(sqlLayHV, conn, tx))
            {
                hvCmd.Parameters.AddWithValue("@td", phienMoi.MaTrungDoi);
                if (maDotApDung.HasValue) hvCmd.Parameters.AddWithValue("@dot", maDotApDung.Value);
                using var hr = hvCmd.ExecuteReader();
                while (hr.Read()) dsMaHV.Add(hr.GetString(0));
            }

            // Tra cứu các đơn Nghỉ tranh thủ ĐÃ ĐƯỢC GIẢI QUYẾT (DaDuyet) khớp ngày & giờ điểm danh để tự động điền Nghỉ có phép + Link mã NTT
            int soTuDongLinkNTT = 0;
            foreach (var maHV in dsMaHV)
            {
                string? maNTT = null;
                using (var nttCmd = new SqlCommand("""
                    SELECT TOP 1 MaNghiTranhThu
                    FROM NghiTranhThu
                    WHERE MaHocVien = @hv
                      AND TrangThai = N'DaDuyet'
                      AND NgayNghi = @ngay
                      AND @gio BETWEEN TuGio AND DenGio
                    ORDER BY ThoiGianDangKy DESC
                    """, conn, tx))
                {
                    nttCmd.Parameters.AddWithValue("@hv", maHV);
                    nttCmd.Parameters.AddWithValue("@ngay", phienMoi.ThoiGianDiemDanh.Date);
                    nttCmd.Parameters.AddWithValue("@gio", phienMoi.ThoiGianDiemDanh.TimeOfDay);
                    maNTT = nttCmd.ExecuteScalar() as string;
                }

                string trangThai = maNTT is not null ? "NghiCoPhep" : "CoMat";
                string ghiChu = maNTT is not null ? $"Tự động đối chiếu nghỉ tranh thủ ({maNTT})" : "";
                if (maNTT is not null) soTuDongLinkNTT++;

                using var insCT = new SqlCommand("""
                    INSERT INTO ChiTietDiemDanh (MaPhien, MaHocVien, TrangThai, MaNghiTranhThu, GhiChu)
                    VALUES (@p, @hv, @tt, @ntt, @gc)
                    """, conn, tx);
                insCT.Parameters.AddWithValue("@p", maPhienTao);
                insCT.Parameters.AddWithValue("@hv", maHV);
                insCT.Parameters.AddWithValue("@tt", trangThai);
                insCT.Parameters.AddWithValue("@ntt", (object?)maNTT ?? DBNull.Value);
                insCT.Parameters.AddWithValue("@gc", ghiChu);
                insCT.ExecuteNonQuery();
            }

            tx.Commit();
            string moTaCheDo = maDotApDung.HasValue
                ? $"Chế độ Đợt trực/nghỉ (chỉ lọc {dsMaHV.Count} quân số trực)"
                : $"Quân số toàn trung đội ({dsMaHV.Count} học viên)";
            return (true, $"Đã tạo phiên điểm danh ({moTaCheDo}; tự động liên kết {soTuDongLinkNTT} phiếu nghỉ tranh thủ).", maPhienTao);
        }
        catch (SqlException ex)
        {
            tx.Rollback();
            return (false, $"Lỗi khởi tạo phiên điểm danh: {ex.Message}", 0);
        }
    }

    public (bool ThanhCong, string ThongBao) CapNhatChiTietDiemDanh(
        ThongTinPhienDangNhap phien, ChiTietDiemDanh ct)
    {
        if (!phien.LaCanBoHoacAdmin && !phien.LaBT_BP && !phien.LaAT_AP)
            return (false, "Bạn không có quyền cập nhật điểm danh quân số.");

        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            UPDATE ChiTietDiemDanh
            SET TrangThai = @tt, GhiChu = @gc
            WHERE MaChiTiet = @id
            """, conn);
        cmd.Parameters.AddWithValue("@tt", ct.TrangThai);
        cmd.Parameters.AddWithValue("@gc", ct.GhiChu.Trim());
        cmd.Parameters.AddWithValue("@id", ct.MaChiTiet);
        cmd.ExecuteNonQuery();
        return (true, "Đã lưu trạng thái điểm danh.");
    }

    // ==================== TỔNG QUAN CHỈ HUY (DASHBOARD) ====================

    public ThongKeTongQuan LayThongKeTongQuan(string namHocHienTai, string? maTrungDoiLoc = null)
    {
        var tk = new ThongKeTongQuan();
        using var conn = db.MoKetNoi();

        using (var cmd = new SqlCommand("""
            SELECT
                (SELECT COUNT(1) FROM HocVien WHERE (@td IS NULL OR MaTrungDoi = @td)),
                (SELECT COUNT(1) FROM TrungDoi WHERE (@td IS NULL OR MaTrungDoi = @td)),
                (SELECT COUNT(1) FROM CanBoPQLHV),
                (SELECT COUNT(1) FROM NghiTranhThu n INNER JOIN HocVien hv ON hv.MaHocVien = n.MaHocVien
                 WHERE n.TrangThai IN (N'ChoGVCNDuyet', N'ChoPQLHVDuyet') AND (@td IS NULL OR hv.MaTrungDoi = @td)),
                (SELECT COUNT(1) FROM NghiTranhThu n INNER JOIN HocVien hv ON hv.MaHocVien = n.MaHocVien
                 WHERE n.TrangThai = N'DaDuyet' AND n.NgayNghi = CAST(GETDATE() AS DATE) AND (@td IS NULL OR hv.MaTrungDoi = @td)),
                (SELECT COUNT(1) FROM DiemRenLuyenThang d INNER JOIN HocVien hv ON hv.MaHocVien = d.MaHocVien
                 WHERE d.TrangThai IN (N'ChoTrungDoiXet', N'ChoGVCNXacNhan') AND (@td IS NULL OR hv.MaTrungDoi = @td)),
                (SELECT COUNT(1) FROM KhenThuongKyLuat k INNER JOIN HocVien hv ON hv.MaHocVien = k.MaHocVien
                 WHERE k.LoaiHoSo = N'KhenThuong' AND (@td IS NULL OR hv.MaTrungDoi = @td)),
                (SELECT COUNT(1) FROM KhenThuongKyLuat k INNER JOIN HocVien hv ON hv.MaHocVien = k.MaHocVien
                 WHERE k.LoaiHoSo = N'KyLuat' AND (@td IS NULL OR hv.MaTrungDoi = @td))
            """, conn))
        {
            cmd.Parameters.AddWithValue("@td", string.IsNullOrWhiteSpace(maTrungDoiLoc) ? DBNull.Value : maTrungDoiLoc);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                tk.TongHocVien = r.GetInt32(0);
                tk.TongTrungDoi = r.GetInt32(1);
                tk.TongCanBoPQLHV = r.GetInt32(2);
                tk.DonNghiTranhThuChoDuyet = r.GetInt32(3);
                tk.NghiTranhThuHomNay = r.GetInt32(4);
                tk.PhieuRenLuyenChoXet = r.GetInt32(5);
                tk.SoKhenThuong = r.GetInt32(6);
                tk.SoKyLuat = r.GetInt32(7);
            }
        }

        var bangRL = hocTapRepo.LayBangTongHopRenLuyen(maTrungDoiLoc, namHocHienTai);
        string[] cacBac = ["Xuất sắc", "Tốt", "Khá", "Trung bình", "Yếu", "Kém", "Chưa xếp loại"];
        foreach (var bac in cacBac)
            tk.PhanBoXepLoaiRenLuyen[bac] = bangRL.Count(x => x.XepLoaiToanKhoa == bac);

        tk.DonNghiCanGiaiQuyet = LayDanhSachNghiTranhThu(maTrungDoiLoc)
            .Where(x => x.TrangThai is "ChoGVCNDuyet" or "ChoPQLHVDuyet")
            .Take(6)
            .ToList();

        tk.DiemDanhGanNhat = LayDanhSachPhienDiemDanh(maTrungDoiLoc).Take(5).ToList();
        return tk;
    }
}
