using Microsoft.Data.SqlClient;
using SchoolDashboard.Models;

namespace SchoolDashboard.Data;

public class HoSoDonViRepository(KetNoiCSDL db)
{
    // ==================== BẢNG DANH MỤC (CHỈ ADMIN ĐƯỢC SỬA) ====================

    public List<DanhMucChucVu> LayDanhMucChucVu()
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand(
            "SELECT MaChucVu, TenChucVu, NhomChucVu, ThuTu FROM DanhMucChucVu ORDER BY ThuTu, MaChucVu", conn);
        using var r = cmd.ExecuteReader();
        var ds = new List<DanhMucChucVu>();
        while (r.Read())
            ds.Add(new DanhMucChucVu
            {
                MaChucVu = r.GetString(0),
                TenChucVu = r.GetString(1),
                NhomChucVu = r.GetString(2),
                ThuTu = r.GetInt32(3)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuDanhMucChucVu(ThongTinPhienDangNhap phien, DanhMucChucVu muc, bool laThemMoi)
    {
        if (!phien.LaAdmin) return (false, "Chỉ Admin mới có quyền chỉnh sửa danh mục Chức vụ.");
        if (string.IsNullOrWhiteSpace(muc.MaChucVu) || string.IsNullOrWhiteSpace(muc.TenChucVu))
            return (false, "Mã chức vụ và Tên chức vụ không được để trống.");

        using var conn = db.MoKetNoi();
        string sql = laThemMoi
            ? "INSERT INTO DanhMucChucVu (MaChucVu, TenChucVu, NhomChucVu, ThuTu) VALUES (@m, @t, @n, @tt)"
            : "UPDATE DanhMucChucVu SET TenChucVu = @t, NhomChucVu = @n, ThuTu = @tt WHERE MaChucVu = @m";
        try
        {
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@m", muc.MaChucVu.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@t", muc.TenChucVu.Trim());
            cmd.Parameters.AddWithValue("@n", muc.NhomChucVu.Trim());
            cmd.Parameters.AddWithValue("@tt", muc.ThuTu);
            cmd.ExecuteNonQuery();
            return (true, "Đã lưu danh mục chức vụ.");
        }
        catch (SqlException ex)
        {
            return (false, $"Không thể lưu danh mục chức vụ: {ex.Message}");
        }
    }

    public (bool ThanhCong, string ThongBao) XoaDanhMucChucVu(ThongTinPhienDangNhap phien, string maChucVu)
    {
        if (!phien.LaAdmin) return (false, "Chỉ Admin mới có quyền xóa danh mục Chức vụ.");
        try
        {
            using var conn = db.MoKetNoi();
            using var cmd = new SqlCommand("DELETE FROM DanhMucChucVu WHERE MaChucVu = @m", conn);
            cmd.Parameters.AddWithValue("@m", maChucVu);
            cmd.ExecuteNonQuery();
            return (true, "Đã xóa chức vụ khỏi danh mục.");
        }
        catch
        {
            return (false, "Chức vụ này đang được gán cho học viên, không thể xóa.");
        }
    }

    public List<DanhMucQuanHeGiaDinh> LayDanhMucQuanHe()
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand(
            "SELECT MaQuanHe, TenQuanHe, ThuTu FROM DanhMucQuanHeGiaDinh ORDER BY ThuTu, MaQuanHe", conn);
        using var r = cmd.ExecuteReader();
        var ds = new List<DanhMucQuanHeGiaDinh>();
        while (r.Read())
            ds.Add(new DanhMucQuanHeGiaDinh
            {
                MaQuanHe = r.GetString(0),
                TenQuanHe = r.GetString(1),
                ThuTu = r.GetInt32(2)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuDanhMucQuanHe(ThongTinPhienDangNhap phien, DanhMucQuanHeGiaDinh muc, bool laThemMoi)
    {
        if (!phien.LaAdmin) return (false, "Chỉ Admin mới có quyền chỉnh sửa danh mục Quan hệ gia đình.");
        if (string.IsNullOrWhiteSpace(muc.MaQuanHe) || string.IsNullOrWhiteSpace(muc.TenQuanHe))
            return (false, "Mã và Tên mối quan hệ không được để trống.");

        using var conn = db.MoKetNoi();
        string sql = laThemMoi
            ? "INSERT INTO DanhMucQuanHeGiaDinh (MaQuanHe, TenQuanHe, ThuTu) VALUES (@m, @t, @tt)"
            : "UPDATE DanhMucQuanHeGiaDinh SET TenQuanHe = @t, ThuTu = @tt WHERE MaQuanHe = @m";
        try
        {
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@m", muc.MaQuanHe.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@t", muc.TenQuanHe.Trim());
            cmd.Parameters.AddWithValue("@tt", muc.ThuTu);
            cmd.ExecuteNonQuery();
            return (true, "Đã lưu danh mục mối quan hệ gia đình.");
        }
        catch (SqlException ex)
        {
            return (false, $"Lỗi lưu danh mục: {ex.Message}");
        }
    }

    public (bool ThanhCong, string ThongBao) XoaDanhMucQuanHe(ThongTinPhienDangNhap phien, string maQuanHe)
    {
        if (!phien.LaAdmin) return (false, "Chỉ Admin mới có quyền xóa danh mục.");
        try
        {
            using var conn = db.MoKetNoi();
            using var cmd = new SqlCommand("DELETE FROM DanhMucQuanHeGiaDinh WHERE MaQuanHe = @m", conn);
            cmd.Parameters.AddWithValue("@m", maQuanHe);
            cmd.ExecuteNonQuery();
            return (true, "Đã xóa mối quan hệ khỏi danh mục.");
        }
        catch
        {
            return (false, "Mối quan hệ này đang được sử dụng trong hồ sơ thân nhân.");
        }
    }

    public List<DanhMucDoiTuongTuyenSinh> LayDanhMucDoiTuongTuyenSinh()
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand(
            "SELECT MaDoiTuong, TenDoiTuong, ThuTu FROM DanhMucDoiTuongTuyenSinh ORDER BY ThuTu, MaDoiTuong", conn);
        using var r = cmd.ExecuteReader();
        var ds = new List<DanhMucDoiTuongTuyenSinh>();
        while (r.Read())
            ds.Add(new DanhMucDoiTuongTuyenSinh
            {
                MaDoiTuong = r.GetString(0),
                TenDoiTuong = r.GetString(1),
                ThuTu = r.GetInt32(2)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuDanhMucDoiTuongTuyenSinh(ThongTinPhienDangNhap phien, DanhMucDoiTuongTuyenSinh muc, bool laThemMoi)
    {
        if (!phien.LaAdmin) return (false, "Chỉ Admin mới có quyền chỉnh sửa danh mục Đối tượng tuyển sinh.");
        if (string.IsNullOrWhiteSpace(muc.MaDoiTuong) || string.IsNullOrWhiteSpace(muc.TenDoiTuong))
            return (false, "Mã và Tên đối tượng tuyển sinh không được để trống.");

        using var conn = db.MoKetNoi();
        string sql = laThemMoi
            ? "INSERT INTO DanhMucDoiTuongTuyenSinh (MaDoiTuong, TenDoiTuong, ThuTu) VALUES (@m, @t, @tt)"
            : "UPDATE DanhMucDoiTuongTuyenSinh SET TenDoiTuong = @t, ThuTu = @tt WHERE MaDoiTuong = @m";
        try
        {
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@m", muc.MaDoiTuong.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@t", muc.TenDoiTuong.Trim());
            cmd.Parameters.AddWithValue("@tt", muc.ThuTu);
            cmd.ExecuteNonQuery();
            return (true, "Đã lưu danh mục đối tượng tuyển sinh.");
        }
        catch (SqlException ex)
        {
            return (false, $"Lỗi lưu danh mục: {ex.Message}");
        }
    }

    public (bool ThanhCong, string ThongBao) XoaDanhMucDoiTuongTuyenSinh(ThongTinPhienDangNhap phien, string maDoiTuong)
    {
        if (!phien.LaAdmin) return (false, "Chỉ Admin mới có quyền xóa danh mục.");
        try
        {
            using var conn = db.MoKetNoi();
            using var cmd = new SqlCommand("DELETE FROM DanhMucDoiTuongTuyenSinh WHERE MaDoiTuong = @m", conn);
            cmd.Parameters.AddWithValue("@m", maDoiTuong);
            cmd.ExecuteNonQuery();
            return (true, "Đã xóa đối tượng tuyển sinh.");
        }
        catch
        {
            return (false, "Đối tượng tuyển sinh này đang gắn với hồ sơ học viên.");
        }
    }

    // ==================== CÁN BỘ PHÒNG QUẢN LÝ HỌC VIÊN ====================

    public List<CanBoPQLHV> LayDanhSachCanBo()
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT cb.MaCanBo, cb.HoVaTen, cb.CapBac, cb.LoaiCanBo, cb.ChucVuCongTac, cb.DonVi, cb.SoDienThoai,
                   tk.TenDangNhap, tk.Email,
                   ISNULL((SELECT STRING_AGG(td.TenTrungDoi, N', ') FROM TrungDoi td WHERE td.MaGVCN = cb.MaCanBo), N'')
            FROM CanBoPQLHV cb
            LEFT JOIN TaiKhoan tk ON tk.MaCanBo = cb.MaCanBo
            ORDER BY CASE WHEN cb.LoaiCanBo = N'LanhDaoPQLHV' THEN 0 ELSE 1 END, cb.MaCanBo
            """, conn);
        using var r = cmd.ExecuteReader();
        var ds = new List<CanBoPQLHV>();
        while (r.Read())
            ds.Add(new CanBoPQLHV
            {
                MaCanBo = r.GetString(0),
                HoVaTen = r.GetString(1),
                CapBac = r.GetString(2),
                LoaiCanBo = r.GetString(3),
                ChucVuCongTac = r.GetString(4),
                DonVi = r.GetString(5),
                SoDienThoai = r.GetString(6),
                TenDangNhap = KetNoiCSDL.DocChuoiNull(r, 7),
                EmailTaiKhoan = KetNoiCSDL.DocChuoiNull(r, 8),
                CacTrungDoiChuNhiem = r.GetString(9)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuCanBo(ThongTinPhienDangNhap phien, CanBoPQLHV cb, bool laThemMoi)
    {
        if (!phien.LaAdmin && !phien.LaLanhDaoPQLHV)
            return (false, "Chỉ Admin hoặc Lãnh đạo PQLHV được cập nhật hồ sơ cán bộ.");
        if (string.IsNullOrWhiteSpace(cb.MaCanBo) || string.IsNullOrWhiteSpace(cb.HoVaTen))
            return (false, "Mã cán bộ và Họ và tên là bắt buộc.");

        using var conn = db.MoKetNoi();
        string sql = laThemMoi
            ? """
              INSERT INTO CanBoPQLHV (MaCanBo, HoVaTen, CapBac, LoaiCanBo, ChucVuCongTac, DonVi, SoDienThoai)
              VALUES (@m, @ht, @cb, @l, @cv, @dv, @sdt)
              """
            : """
              UPDATE CanBoPQLHV
              SET HoVaTen=@ht, CapBac=@cb, LoaiCanBo=@l, ChucVuCongTac=@cv, DonVi=@dv, SoDienThoai=@sdt
              WHERE MaCanBo=@m
              """;
        try
        {
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@m", cb.MaCanBo.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@ht", cb.HoVaTen.Trim());
            cmd.Parameters.AddWithValue("@cb", cb.CapBac.Trim());
            cmd.Parameters.AddWithValue("@l", cb.LoaiCanBo);
            cmd.Parameters.AddWithValue("@cv", cb.ChucVuCongTac.Trim());
            cmd.Parameters.AddWithValue("@dv", string.IsNullOrWhiteSpace(cb.DonVi) ? "Phòng Quản lý học viên" : cb.DonVi.Trim());
            cmd.Parameters.AddWithValue("@sdt", cb.SoDienThoai.Trim());
            cmd.ExecuteNonQuery();

            // Đồng bộ CapQuyen nếu tài khoản đã tồn tại
            if (!laThemMoi)
            {
                using var sync = new SqlCommand("UPDATE TaiKhoan SET CapQuyen = @q WHERE MaCanBo = @m", conn);
                sync.Parameters.AddWithValue("@q", cb.LoaiCanBo == CapQuyenHangSo.LanhDaoPQLHV ? CapQuyenHangSo.LanhDaoPQLHV : CapQuyenHangSo.GVCN);
                sync.Parameters.AddWithValue("@m", cb.MaCanBo.Trim().ToUpperInvariant());
                sync.ExecuteNonQuery();
            }

            return (true, "Đã lưu thông tin cán bộ Phòng Quản lý học viên.");
        }
        catch (SqlException ex)
        {
            return (false, $"Lỗi lưu cán bộ: {ex.Message}");
        }
    }

    // ==================== TRUNG ĐỘI & TIỂU ĐỘI ====================

    public List<TrungDoi> LayDanhSachTrungDoi()
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT td.MaTrungDoi, td.TenTrungDoi, td.TenKhoaHoc, td.CacNamHoc, td.MaGVCN,
                   CASE WHEN cb.MaCanBo IS NOT NULL THEN cb.CapBac + N' ' + cb.HoVaTen ELSE NULL END,
                   (SELECT COUNT(1) FROM HocVien hv WHERE hv.MaTrungDoi = td.MaTrungDoi),
                   (SELECT COUNT(1) FROM TieuDoi a WHERE a.MaTrungDoi = td.MaTrungDoi)
            FROM TrungDoi td
            LEFT JOIN CanBoPQLHV cb ON cb.MaCanBo = td.MaGVCN
            ORDER BY td.MaTrungDoi
            """, conn);
        using var r = cmd.ExecuteReader();
        var ds = new List<TrungDoi>();
        while (r.Read())
            ds.Add(new TrungDoi
            {
                MaTrungDoi = r.GetString(0),
                TenTrungDoi = r.GetString(1),
                TenKhoaHoc = r.GetString(2),
                CacNamHoc = r.GetString(3),
                MaGVCN = KetNoiCSDL.DocChuoiNull(r, 4),
                TenGVCN = KetNoiCSDL.DocChuoiNull(r, 5),
                TongQuanSo = r.GetInt32(6),
                SoTieuDoi = r.GetInt32(7)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuTrungDoi(ThongTinPhienDangNhap phien, TrungDoi td, bool laThemMoi)
    {
        if (!phien.LaCanBoHoacAdmin)
            return (false, "Bạn không có quyền chỉnh sửa Trung đội.");
        if (string.IsNullOrWhiteSpace(td.MaTrungDoi) || string.IsNullOrWhiteSpace(td.TenTrungDoi))
            return (false, "Mã trung đội và Tên trung đội không được để trống.");

        using var conn = db.MoKetNoi();
        string sql = laThemMoi
            ? "INSERT INTO TrungDoi (MaTrungDoi, TenTrungDoi, TenKhoaHoc, CacNamHoc, MaGVCN) VALUES (@m, @t, @k, @nh, @gv)"
            : "UPDATE TrungDoi SET TenTrungDoi=@t, TenKhoaHoc=@k, CacNamHoc=@nh, MaGVCN=@gv WHERE MaTrungDoi=@m";
        try
        {
            using var cmd = new SqlCommand(sql, conn);
            var maTD = td.MaTrungDoi.Trim().ToUpperInvariant();
            cmd.Parameters.AddWithValue("@m", maTD);
            cmd.Parameters.AddWithValue("@t", td.TenTrungDoi.Trim());
            cmd.Parameters.AddWithValue("@k", td.TenKhoaHoc.Trim());
            cmd.Parameters.AddWithValue("@nh", td.CacNamHoc.Trim());
            cmd.Parameters.AddWithValue("@gv", string.IsNullOrWhiteSpace(td.MaGVCN) ? DBNull.Value : td.MaGVCN);
            cmd.ExecuteNonQuery();

            // Tự tạo 3 tiểu đội mặc định nếu thêm mới trung đội
            if (laThemMoi)
            {
                for (int i = 1; i <= 3; i++)
                {
                    using var insTD = new SqlCommand(
                        "INSERT INTO TieuDoi (MaTieuDoi, TenTieuDoi, MaTrungDoi, ThuTu) VALUES (@ma, @ten, @td, @tt)", conn);
                    insTD.Parameters.AddWithValue("@ma", $"{maTD}-A{i}");
                    insTD.Parameters.AddWithValue("@ten", $"Tiểu đội {i}");
                    insTD.Parameters.AddWithValue("@td", maTD);
                    insTD.Parameters.AddWithValue("@tt", i);
                    insTD.ExecuteNonQuery();
                }
            }

            return (true, "Đã lưu thông tin Trung đội.");
        }
        catch (SqlException ex)
        {
            return (false, $"Lỗi lưu Trung đội: {ex.Message}");
        }
    }

    public List<TieuDoi> LayDanhSachTieuDoi(string? maTrungDoi = null)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT a.MaTieuDoi, a.TenTieuDoi, a.MaTrungDoi, td.TenTrungDoi, a.ThuTu,
                   (SELECT COUNT(1) FROM HocVien hv WHERE hv.MaTieuDoi = a.MaTieuDoi)
            FROM TieuDoi a
            INNER JOIN TrungDoi td ON td.MaTrungDoi = a.MaTrungDoi
            WHERE (@td IS NULL OR a.MaTrungDoi = @td)
            ORDER BY a.MaTrungDoi, a.ThuTu, a.MaTieuDoi
            """, conn);
        cmd.Parameters.AddWithValue("@td", string.IsNullOrWhiteSpace(maTrungDoi) ? DBNull.Value : maTrungDoi);
        using var r = cmd.ExecuteReader();
        var ds = new List<TieuDoi>();
        while (r.Read())
            ds.Add(new TieuDoi
            {
                MaTieuDoi = r.GetString(0),
                TenTieuDoi = r.GetString(1),
                MaTrungDoi = r.GetString(2),
                TenTrungDoi = r.GetString(3),
                ThuTu = r.GetInt32(4),
                QuanSo = r.GetInt32(5)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) ThemTieuDoi(ThongTinPhienDangNhap phien, TieuDoi a)
    {
        if (!phien.LaCanBoHoacAdmin) return (false, "Không đủ quyền thêm Tiểu đội.");
        if (string.IsNullOrWhiteSpace(a.MaTieuDoi) || string.IsNullOrWhiteSpace(a.TenTieuDoi) || string.IsNullOrWhiteSpace(a.MaTrungDoi))
            return (false, "Vui lòng điền đầy đủ Mã tiểu đội, Tên tiểu đội và Trung đội.");

        try
        {
            using var conn = db.MoKetNoi();
            using var cmd = new SqlCommand(
                "INSERT INTO TieuDoi (MaTieuDoi, TenTieuDoi, MaTrungDoi, ThuTu) VALUES (@m, @t, @td, @tt)", conn);
            cmd.Parameters.AddWithValue("@m", a.MaTieuDoi.Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@t", a.TenTieuDoi.Trim());
            cmd.Parameters.AddWithValue("@td", a.MaTrungDoi);
            cmd.Parameters.AddWithValue("@tt", a.ThuTu <= 0 ? 1 : a.ThuTu);
            cmd.ExecuteNonQuery();
            return (true, "Đã thêm Tiểu đội mới.");
        }
        catch (SqlException ex)
        {
            return (false, $"Lỗi thêm Tiểu đội: {ex.Message}");
        }
    }

    // ==================== HỒ SƠ HỌC VIÊN, THÂN NHÂN GIA ĐÌNH & QUÂN TRANG ====================

    public List<HocVien> LayDanhSachHocVien(string? maTrungDoi = null, string? maTieuDoi = null, string? tuKhoa = null)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT hv.MaHocVien, hv.HoVaTen, hv.NgaySinh, hv.GioiTinh, hv.DanToc, hv.QueQuan, hv.DiaChiThuongTru,
                   hv.SoCCCD, hv.SoDienThoai, hv.MaTieuDoi, a.TenTieuDoi, hv.MaTrungDoi, td.TenTrungDoi, td.TenKhoaHoc,
                   hv.MaChucVu, cv.TenChucVu, hv.NgayVaoDangDuBi, hv.NgayVaoDangChinhThuc,
                   hv.DiaPhuongTuyenSinh, hv.MaDoiTuongTuyenSinh, dt.TenDoiTuong, hv.NgayVaoNganh, hv.HeSoLuong,
                   tk.TenDangNhap, tk.Email,
                   ISNULL(qt.CoQuanAo, N'Số 4'), ISNULL(qt.CoGiay, N'41'), ISNULL(qt.CoMu, N'57')
            FROM HocVien hv
            INNER JOIN TieuDoi a ON a.MaTieuDoi = hv.MaTieuDoi
            INNER JOIN TrungDoi td ON td.MaTrungDoi = hv.MaTrungDoi
            INNER JOIN DanhMucDoiTuongTuyenSinh dt ON dt.MaDoiTuong = hv.MaDoiTuongTuyenSinh
            LEFT JOIN DanhMucChucVu cv ON cv.MaChucVu = hv.MaChucVu
            LEFT JOIN TaiKhoan tk ON tk.MaHocVien = hv.MaHocVien
            LEFT JOIN QuanTrangHocVien qt ON qt.MaHocVien = hv.MaHocVien
            WHERE (@td IS NULL OR hv.MaTrungDoi = @td)
              AND (@a IS NULL OR hv.MaTieuDoi = @a)
              AND (@kw IS NULL OR hv.HoVaTen LIKE N'%' + @kw + N'%' OR hv.MaHocVien LIKE N'%' + @kw + N'%' OR hv.SoCCCD LIKE N'%' + @kw + N'%')
            ORDER BY hv.MaTrungDoi, a.ThuTu, hv.MaHocVien
            """, conn);
        cmd.Parameters.AddWithValue("@td", string.IsNullOrWhiteSpace(maTrungDoi) ? DBNull.Value : maTrungDoi);
        cmd.Parameters.AddWithValue("@a", string.IsNullOrWhiteSpace(maTieuDoi) ? DBNull.Value : maTieuDoi);
        cmd.Parameters.AddWithValue("@kw", string.IsNullOrWhiteSpace(tuKhoa) ? DBNull.Value : tuKhoa.Trim());

        var ds = new List<HocVien>();
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                var maHV = r.GetString(0);
                ds.Add(new HocVien
                {
                    MaHocVien = maHV,
                    HoVaTen = r.GetString(1),
                    NgaySinh = r.GetDateTime(2),
                    GioiTinh = r.GetString(3),
                    DanToc = r.GetString(4),
                    QueQuan = r.GetString(5),
                    DiaChiThuongTru = r.GetString(6),
                    SoCCCD = r.GetString(7),
                    SoDienThoai = r.GetString(8),
                    MaTieuDoi = r.GetString(9),
                    TenTieuDoi = r.GetString(10),
                    MaTrungDoi = r.GetString(11),
                    TenTrungDoi = r.GetString(12),
                    TenKhoaHoc = r.GetString(13),
                    MaChucVu = KetNoiCSDL.DocChuoiNull(r, 14),
                    TenChucVu = KetNoiCSDL.DocChuoiNull(r, 15),
                    NgayVaoDangDuBi = KetNoiCSDL.DocNgayNull(r, 16),
                    NgayVaoDangChinhThuc = KetNoiCSDL.DocNgayNull(r, 17),
                    DiaPhuongTuyenSinh = r.GetString(18),
                    MaDoiTuongTuyenSinh = r.GetString(19),
                    TenDoiTuongTuyenSinh = r.GetString(20),
                    NgayVaoNganh = r.GetDateTime(21),
                    HeSoLuong = r.GetDecimal(22),
                    TenDangNhap = KetNoiCSDL.DocChuoiNull(r, 23),
                    EmailTaiKhoan = KetNoiCSDL.DocChuoiNull(r, 24),
                    QuanTrang = new QuanTrangHocVien
                    {
                        MaHocVien = maHV,
                        CoQuanAo = r.GetString(25),
                        CoGiay = r.GetString(26),
                        CoMu = r.GetString(27)
                    }
                });
            }
        }

        return ds;
    }

    public HocVien? LayChiTietHocVien(string maHocVien)
    {
        var hv = LayDanhSachHocVien().FirstOrDefault(x =>
            string.Equals(x.MaHocVien, maHocVien, StringComparison.OrdinalIgnoreCase));
        if (hv is null) return null;

        hv.ThanhVienGiaDinh = LayGiaDinhCuaHocVien(hv.MaHocVien);
        return hv;
    }

    public List<GiaDinhHocVien> LayGiaDinhCuaHocVien(string maHocVien)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT gd.MaGiaDinh, gd.MaHocVien, gd.HoVaTen, gd.MaQuanHe, qh.TenQuanHe,
                   gd.NamSinh, gd.NgheNghiep, gd.DonViCongTac, gd.ChucVu
            FROM GiaDinhHocVien gd
            INNER JOIN DanhMucQuanHeGiaDinh qh ON qh.MaQuanHe = gd.MaQuanHe
            WHERE gd.MaHocVien = @m
            ORDER BY qh.ThuTu, gd.NamSinh
            """, conn);
        cmd.Parameters.AddWithValue("@m", maHocVien);
        using var r = cmd.ExecuteReader();
        var ds = new List<GiaDinhHocVien>();
        while (r.Read())
            ds.Add(new GiaDinhHocVien
            {
                MaGiaDinh = r.GetInt32(0),
                MaHocVien = r.GetString(1),
                HoVaTen = r.GetString(2),
                MaQuanHe = r.GetString(3),
                TenQuanHe = r.GetString(4),
                NamSinh = r.GetInt32(5),
                NgheNghiep = r.GetString(6),
                DonViCongTac = r.GetString(7),
                ChucVu = r.GetString(8)
            });
        return ds;
    }

    public (bool ThanhCong, string ThongBao) LuuHoSoHocVien(
        ThongTinPhienDangNhap phien, HocVien hv, bool laThemMoi)
    {
        // Cán bộ/Admin được thêm/sửa mọi học viên; Học viên chỉ được cập nhật SĐT/Quân trang/Gia đình của chính mình khi cần, nhưng quản lý hồ sơ chuẩn thuộc Cán bộ/Admin
        bool laChinhMinh = phien.LaHocVien && !laThemMoi &&
                           string.Equals(phien.MaHocVien, hv.MaHocVien, StringComparison.OrdinalIgnoreCase);

        if (!phien.LaCanBoHoacAdmin && !laChinhMinh)
            return (false, "Bạn không có quyền chỉnh sửa hồ sơ học viên này.");

        if (string.IsNullOrWhiteSpace(hv.MaHocVien) || string.IsNullOrWhiteSpace(hv.HoVaTen))
            return (false, "Mã học viên và Họ và tên là bắt buộc.");
        if (string.IsNullOrWhiteSpace(hv.MaTrungDoi) || string.IsNullOrWhiteSpace(hv.MaTieuDoi))
            return (false, "Học viên (bao gồm cả BT, BP) bắt buộc phải thuộc một Trung đội và một Tiểu đội.");

        using var conn = db.MoKetNoi();
        using var tx = conn.BeginTransaction();
        try
        {
            var maHV = hv.MaHocVien.Trim().ToUpperInvariant();

            if (laThemMoi)
            {
                using var ins = new SqlCommand("""
                    INSERT INTO HocVien (MaHocVien, HoVaTen, NgaySinh, GioiTinh, DanToc, QueQuan, DiaChiThuongTru,
                        SoCCCD, SoDienThoai, MaTieuDoi, MaTrungDoi, MaChucVu, NgayVaoDangDuBi, NgayVaoDangChinhThuc,
                        DiaPhuongTuyenSinh, MaDoiTuongTuyenSinh, NgayVaoNganh, HeSoLuong)
                    VALUES (@ma, @ht, @ns, @gt, @dt, @qq, @dc, @cccd, @sdt, @a, @td, @cv, @ddb, @dct, @dp, @dtts, @nvn, @hsl)
                    """, conn, tx);
                GanThamSoHocVien(ins, maHV, hv);
                ins.ExecuteNonQuery();
            }
            else if (phien.LaCanBoHoacAdmin)
            {
                using var upd = new SqlCommand("""
                    UPDATE HocVien SET
                        HoVaTen=@ht, NgaySinh=@ns, GioiTinh=@gt, DanToc=@dt, QueQuan=@qq, DiaChiThuongTru=@dc,
                        SoCCCD=@cccd, SoDienThoai=@sdt, MaTieuDoi=@a, MaTrungDoi=@td, MaChucVu=@cv,
                        NgayVaoDangDuBi=@ddb, NgayVaoDangChinhThuc=@dct, DiaPhuongTuyenSinh=@dp,
                        MaDoiTuongTuyenSinh=@dtts, NgayVaoNganh=@nvn, HeSoLuong=@hsl
                    WHERE MaHocVien=@ma
                    """, conn, tx);
                GanThamSoHocVien(upd, maHV, hv);
                upd.ExecuteNonQuery();
            }
            else
            {
                // Học viên tự cập nhật thông tin liên hệ cá nhân
                using var updCaNhan = new SqlCommand("""
                    UPDATE HocVien SET SoDienThoai=@sdt, DiaChiThuongTru=@dc WHERE MaHocVien=@ma
                    """, conn, tx);
                updCaNhan.Parameters.AddWithValue("@sdt", hv.SoDienThoai.Trim());
                updCaNhan.Parameters.AddWithValue("@dc", hv.DiaChiThuongTru.Trim());
                updCaNhan.Parameters.AddWithValue("@ma", maHV);
                updCaNhan.ExecuteNonQuery();
            }

            // Lưu Quân trang (UPSERT)
            using (var qtCmd = new SqlCommand("""
                IF EXISTS (SELECT 1 FROM QuanTrangHocVien WHERE MaHocVien = @ma)
                    UPDATE QuanTrangHocVien SET CoQuanAo=@qa, CoGiay=@g, CoMu=@m WHERE MaHocVien=@ma
                ELSE
                    INSERT INTO QuanTrangHocVien (MaHocVien, CoQuanAo, CoGiay, CoMu) VALUES (@ma, @qa, @g, @m)
                """, conn, tx))
            {
                qtCmd.Parameters.AddWithValue("@ma", maHV);
                qtCmd.Parameters.AddWithValue("@qa", hv.QuanTrang.CoQuanAo.Trim());
                qtCmd.Parameters.AddWithValue("@g", hv.QuanTrang.CoGiay.Trim());
                qtCmd.Parameters.AddWithValue("@m", hv.QuanTrang.CoMu.Trim());
                qtCmd.ExecuteNonQuery();
            }

            // Đồng bộ danh sách Gia đình học viên
            using (var delGD = new SqlCommand("DELETE FROM GiaDinhHocVien WHERE MaHocVien = @ma", conn, tx))
            {
                delGD.Parameters.AddWithValue("@ma", maHV);
                delGD.ExecuteNonQuery();
            }

            foreach (var tv in hv.ThanhVienGiaDinh.Where(x => !string.IsNullOrWhiteSpace(x.HoVaTen)))
            {
                using var insGD = new SqlCommand("""
                    INSERT INTO GiaDinhHocVien (MaHocVien, HoVaTen, MaQuanHe, NamSinh, NgheNghiep, DonViCongTac, ChucVu)
                    VALUES (@ma, @ht, @qh, @ns, @nn, @dv, @cv)
                    """, conn, tx);
                insGD.Parameters.AddWithValue("@ma", maHV);
                insGD.Parameters.AddWithValue("@ht", tv.HoVaTen.Trim());
                insGD.Parameters.AddWithValue("@qh", tv.MaQuanHe);
                insGD.Parameters.AddWithValue("@ns", tv.NamSinh);
                insGD.Parameters.AddWithValue("@nn", tv.NgheNghiep.Trim());
                insGD.Parameters.AddWithValue("@dv", tv.DonViCongTac.Trim());
                insGD.Parameters.AddWithValue("@cv", tv.ChucVu.Trim());
                insGD.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, $"Đã lưu hoàn chỉnh hồ sơ học viên {hv.HoVaTen} ({maHV}).");
        }
        catch (SqlException ex)
        {
            tx.Rollback();
            return (false, $"Lỗi lưu hồ sơ học viên: {ex.Message}");
        }
    }

    public (bool ThanhCong, string ThongBao) XoaHocVien(ThongTinPhienDangNhap phien, string maHocVien)
    {
        if (!phien.LaAdmin && !phien.LaLanhDaoPQLHV)
            return (false, "Chỉ Admin hoặc Lãnh đạo PQLHV mới có quyền xóa hồ sơ học viên.");

        using var conn = db.MoKetNoi();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var delTK = new SqlCommand("DELETE FROM TaiKhoan WHERE MaHocVien = @m", conn, tx))
            {
                delTK.Parameters.AddWithValue("@m", maHocVien);
                delTK.ExecuteNonQuery();
            }
            using (var delDD = new SqlCommand("DELETE FROM ChiTietDiemDanh WHERE MaHocVien = @m", conn, tx))
            {
                delDD.Parameters.AddWithValue("@m", maHocVien);
                delDD.ExecuteNonQuery();
            }
            using (var delHV = new SqlCommand("DELETE FROM HocVien WHERE MaHocVien = @m", conn, tx))
            {
                delHV.Parameters.AddWithValue("@m", maHocVien);
                delHV.ExecuteNonQuery();
            }
            tx.Commit();
            return (true, $"Đã xóa hồ sơ học viên {maHocVien}.");
        }
        catch (SqlException ex)
        {
            tx.Rollback();
            return (false, $"Không thể xóa học viên: {ex.Message}");
        }
    }

    private static void GanThamSoHocVien(SqlCommand cmd, string maHV, HocVien hv)
    {
        cmd.Parameters.AddWithValue("@ma", maHV);
        cmd.Parameters.AddWithValue("@ht", hv.HoVaTen.Trim());
        cmd.Parameters.AddWithValue("@ns", hv.NgaySinh.Date);
        cmd.Parameters.AddWithValue("@gt", hv.GioiTinh);
        cmd.Parameters.AddWithValue("@dt", hv.DanToc.Trim());
        cmd.Parameters.AddWithValue("@qq", hv.QueQuan.Trim());
        cmd.Parameters.AddWithValue("@dc", hv.DiaChiThuongTru.Trim());
        cmd.Parameters.AddWithValue("@cccd", hv.SoCCCD.Trim());
        cmd.Parameters.AddWithValue("@sdt", hv.SoDienThoai.Trim());
        cmd.Parameters.AddWithValue("@a", hv.MaTieuDoi);
        cmd.Parameters.AddWithValue("@td", hv.MaTrungDoi);
        cmd.Parameters.AddWithValue("@cv", string.IsNullOrWhiteSpace(hv.MaChucVu) ? DBNull.Value : hv.MaChucVu);
        cmd.Parameters.AddWithValue("@ddb", (object?)hv.NgayVaoDangDuBi?.Date ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@dct", (object?)hv.NgayVaoDangChinhThuc?.Date ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@dp", hv.DiaPhuongTuyenSinh.Trim());
        cmd.Parameters.AddWithValue("@dtts", hv.MaDoiTuongTuyenSinh);
        cmd.Parameters.AddWithValue("@nvn", hv.NgayVaoNganh.Date);
        cmd.Parameters.AddWithValue("@hsl", hv.HeSoLuong);
    }
}
