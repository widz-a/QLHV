using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using SchoolDashboard.Models;

namespace SchoolDashboard.Data;

public class TaiKhoanRepository(KetNoiCSDL db)
{
    private readonly object khoaKhoiTaoAdmin = new();

    public static bool LaEmailHopLe(string? email, out string? emailChuanHoa)
    {
        emailChuanHoa = null;
        if (string.IsNullOrWhiteSpace(email)) return false;
        var trimmed = email.Trim();
        try
        {
            var addr = new MailAddress(trimmed);
            if (!string.Equals(addr.Address, trimmed, StringComparison.OrdinalIgnoreCase))
                return false;
            emailChuanHoa = trimmed.ToLowerInvariant();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool LaMatKhauManh(string? matKhau, out string thongBao)
    {
        thongBao = "";
        if (string.IsNullOrWhiteSpace(matKhau) || matKhau.Length < 6)
        {
            thongBao = "Mật khẩu phải có ít nhất 6 ký tự.";
            return false;
        }
        return true;
    }

    public bool DaCoTaiKhoanAdmin()
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand(
            "SELECT COUNT(1) FROM TaiKhoan WHERE CapQuyen = @q", conn);
        cmd.Parameters.AddWithValue("@q", CapQuyenHangSo.Admin);
        return (int)cmd.ExecuteScalar()! > 0;
    }

    public (bool ThanhCong, string ThongBao) KhoiTaoAdminLanDau(YeuCauKhoiTaoAdmin yeuCau)
    {
        if (string.IsNullOrWhiteSpace(yeuCau.TenDangNhap) || yeuCau.TenDangNhap.Trim().Length < 3)
            return (false, "Tên đăng nhập Admin phải có ít nhất 3 ký tự.");
        if (!LaEmailHopLe(yeuCau.Email, out var emailChuan))
            return (false, "Vui lòng nhập địa chỉ Gmail hợp lệ để phục vụ khôi phục mật khẩu.");
        if (!LaMatKhauManh(yeuCau.MatKhau, out var loiMK))
            return (false, loiMK);
        if (yeuCau.MatKhau != yeuCau.XacNhanMatKhau)
            return (false, "Mật khẩu xác nhận không trùng khớp.");

        lock (khoaKhoiTaoAdmin)
        {
            if (DaCoTaiKhoanAdmin())
                return (false, "Hệ thống đã có tài khoản Admin. Không thể khởi tạo lại.");

            var tenTK = yeuCau.TenDangNhap.Trim();
            var bam = db.BoBamMatKhau.HashPassword(tenTK, yeuCau.MatKhau);

            using var conn = db.MoKetNoi();
            using var cmd = new SqlCommand("""
                INSERT INTO TaiKhoan (TenDangNhap, MatKhauBam, CapQuyen, Email, HoTenHienThi)
                VALUES (@u, @p, @q, @e, @ht)
                """, conn);
            cmd.Parameters.AddWithValue("@u", tenTK);
            cmd.Parameters.AddWithValue("@p", bam);
            cmd.Parameters.AddWithValue("@q", CapQuyenHangSo.Admin);
            cmd.Parameters.AddWithValue("@e", emailChuan!);
            cmd.Parameters.AddWithValue("@ht", string.IsNullOrWhiteSpace(yeuCau.HoVaTenHienThi)
                ? "Quản trị viên Hệ thống"
                : yeuCau.HoVaTenHienThi.Trim());
            cmd.ExecuteNonQuery();
            return (true, "Đã khởi tạo tài khoản Admin hệ thống thành công.");
        }
    }

    public ThongTinPhienDangNhap? KiemTraDangNhap(string tenDangNhap, string matKhau)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrEmpty(matKhau))
            return null;

        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT tk.TenDangNhap, tk.MatKhauBam, tk.CapQuyen, tk.HoTenHienThi, tk.Email,
                   tk.MaHocVien, tk.MaCanBo,
                   hv.HoVaTen AS TenHV, hv.MaTrungDoi AS TrungDoiHV, hv.MaTieuDoi, hv.MaChucVu,
                   cb.HoVaTen AS TenCB, cb.CapBac,
                   (SELECT TOP 1 td.MaTrungDoi FROM TrungDoi td WHERE td.MaGVCN = tk.MaCanBo ORDER BY td.MaTrungDoi) AS TrungDoiGVCN
            FROM TaiKhoan tk
            LEFT JOIN HocVien hv ON hv.MaHocVien = tk.MaHocVien
            LEFT JOIN CanBoPQLHV cb ON cb.MaCanBo = tk.MaCanBo
            WHERE tk.TenDangNhap = @u
            """, conn);
        cmd.Parameters.AddWithValue("@u", tenDangNhap.Trim());

        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;

        var userDb = r.GetString(0);
        var hashDb = r.GetString(1);
        var kq = db.BoBamMatKhau.VerifyHashedPassword(userDb, hashDb, matKhau);
        if (kq == PasswordVerificationResult.Failed) return null;

        var capQuyen = r.GetString(2);
        var hoTenHienThi = KetNoiCSDL.DocChuoiNull(r, 3);
        var email = KetNoiCSDL.DocChuoiNull(r, 4);
        var maHocVien = KetNoiCSDL.DocChuoiNull(r, 5);
        var maCanBo = KetNoiCSDL.DocChuoiNull(r, 6);
        var tenHV = KetNoiCSDL.DocChuoiNull(r, 7);
        var trungDoiHV = KetNoiCSDL.DocChuoiNull(r, 8);
        var maTieuDoi = KetNoiCSDL.DocSoNguyenNull(r, 9);
        var maChucVu = KetNoiCSDL.DocChuoiNull(r, 10);
        var tenCB = KetNoiCSDL.DocChuoiNull(r, 11);
        var capBac = KetNoiCSDL.DocChuoiNull(r, 12);
        var trungDoiGVCN = KetNoiCSDL.DocChuoiNull(r, 13);

        string hoTen = tenHV
            ?? (tenCB is not null ? $"{capBac} {tenCB}".Trim() : null)
            ?? hoTenHienThi
            ?? userDb;

        return new ThongTinPhienDangNhap
        {
            TenDangNhap = userDb,
            HoVaTen = hoTen,
            CapQuyen = capQuyen,
            Email = email,
            MaHocVien = maHocVien,
            MaCanBo = maCanBo,
            MaTrungDoi = trungDoiHV ?? trungDoiGVCN,
            MaTieuDoi = maTieuDoi,
            MaChucVuHocVien = maChucVu
        };
    }

    public bool DuocQuyenQuanLyTaiKhoan(ThongTinPhienDangNhap nguoiThaoTac, string loaiDoiTuong)
    {
        if (nguoiThaoTac.LaAdmin)
            return loaiDoiTuong is "HocVien" or "CanBo";

        if (CapQuyenHangSo.LaCanBoGiaoVien(nguoiThaoTac.CapQuyen))
            return loaiDoiTuong == "HocVien";

        return false;
    }

    public (bool ThanhCong, string ThongBao) TaoTaiKhoanChoDoiTuong(
        ThongTinPhienDangNhap nguoiThaoTac, YeuCauCapTaiKhoan yeuCau)
    {
        if (!DuocQuyenQuanLyTaiKhoan(nguoiThaoTac, yeuCau.LoaiDoiTuong))
            return (false, "Bạn không đủ thẩm quyền cấp tài khoản cho đối tượng này.");

        if (string.IsNullOrWhiteSpace(yeuCau.TenDangNhap) || yeuCau.TenDangNhap.Trim().Length < 3)
            return (false, "Tên đăng nhập phải từ 3 ký tự trở lên.");
        if (!LaMatKhauManh(yeuCau.MatKhauMoi, out var loiMK))
            return (false, loiMK);

        string? emailLuu = null;
        if (!string.IsNullOrWhiteSpace(yeuCau.Email))
        {
            if (!LaEmailHopLe(yeuCau.Email, out emailLuu))
                return (false, "Địa chỉ Email (Gmail) không đúng định dạng.");
        }

        using var conn = db.MoKetNoi();

        using (var chk = new SqlCommand("SELECT COUNT(1) FROM TaiKhoan WHERE TenDangNhap = @u", conn))
        {
            chk.Parameters.AddWithValue("@u", yeuCau.TenDangNhap.Trim());
            if ((int)chk.ExecuteScalar()! > 0)
                return (false, "Tên đăng nhập này đã tồn tại trong hệ thống.");
        }

        string capQuyenGan = CapQuyenHangSo.HocVien;
        string? maHV = null;
        string? maCB = null;

        if (yeuCau.LoaiDoiTuong == "HocVien")
        {
            using var chkHV = new SqlCommand("SELECT COUNT(1) FROM TaiKhoan WHERE MaHocVien = @m", conn);
            chkHV.Parameters.AddWithValue("@m", yeuCau.MaDoiTuong);
            if ((int)chkHV.ExecuteScalar()! > 0)
                return (false, "Học viên này đã được cấp tài khoản.");
            maHV = yeuCau.MaDoiTuong;
            capQuyenGan = CapQuyenHangSo.HocVien;
        }
        else if (yeuCau.LoaiDoiTuong == "CanBo")
        {
            using var chkCB = new SqlCommand("SELECT COUNT(1) FROM TaiKhoan WHERE MaCanBo = @m", conn);
            chkCB.Parameters.AddWithValue("@m", yeuCau.MaDoiTuong);
            if ((int)chkCB.ExecuteScalar()! > 0)
                return (false, "Cán bộ này đã được cấp tài khoản.");

            using var layLoai = new SqlCommand("SELECT LoaiCanBo FROM CanBoPQLHV WHERE MaCanBo = @m", conn);
            layLoai.Parameters.AddWithValue("@m", yeuCau.MaDoiTuong);
            var loai = layLoai.ExecuteScalar() as string;
            if (loai is null) return (false, "Không tìm thấy hồ sơ cán bộ PQLHV.");

            maCB = yeuCau.MaDoiTuong;
            capQuyenGan = loai == CapQuyenHangSo.LanhDaoPQLHV
                ? CapQuyenHangSo.LanhDaoPQLHV
                : CapQuyenHangSo.GVCN;
        }
        else
        {
            return (false, "Loại đối tượng không hợp lệ.");
        }

        var tenTK = yeuCau.TenDangNhap.Trim();
        var bam = db.BoBamMatKhau.HashPassword(tenTK, yeuCau.MatKhauMoi);

        using var ins = new SqlCommand("""
            INSERT INTO TaiKhoan (TenDangNhap, MatKhauBam, CapQuyen, Email, MaHocVien, MaCanBo)
            VALUES (@u, @p, @q, @e, @hv, @cb)
            """, conn);
        ins.Parameters.AddWithValue("@u", tenTK);
        ins.Parameters.AddWithValue("@p", bam);
        ins.Parameters.AddWithValue("@q", capQuyenGan);
        ins.Parameters.AddWithValue("@e", (object?)emailLuu ?? DBNull.Value);
        ins.Parameters.AddWithValue("@hv", (object?)maHV ?? DBNull.Value);
        ins.Parameters.AddWithValue("@cb", (object?)maCB ?? DBNull.Value);
        ins.ExecuteNonQuery();

        return (true, $"Đã tạo tài khoản '{tenTK}' thành công.");
    }

    public (bool ThanhCong, string ThongBao) DoiMatKhauChoDoiTuong(
        ThongTinPhienDangNhap nguoiThaoTac, YeuCauCapTaiKhoan yeuCau)
    {
        if (!DuocQuyenQuanLyTaiKhoan(nguoiThaoTac, yeuCau.LoaiDoiTuong))
            return (false, "Bạn không đủ thẩm quyền đổi mật khẩu cho đối tượng này.");

        if (!LaMatKhauManh(yeuCau.MatKhauMoi, out var loiMK))
            return (false, loiMK);

        string? emailLuu = null;
        if (!string.IsNullOrWhiteSpace(yeuCau.Email))
        {
            if (!LaEmailHopLe(yeuCau.Email, out emailLuu))
                return (false, "Địa chỉ Email (Gmail) không đúng định dạng.");
        }

        using var conn = db.MoKetNoi();
        string cotKhoa = yeuCau.LoaiDoiTuong == "CanBo" ? "MaCanBo" : "MaHocVien";

        using var tim = new SqlCommand($"SELECT TenDangNhap FROM TaiKhoan WHERE {cotKhoa} = @m", conn);
        tim.Parameters.AddWithValue("@m", yeuCau.MaDoiTuong);
        var tenTK = tim.ExecuteScalar() as string;
        if (tenTK is null)
            return (false, "Đối tượng này chưa có tài khoản.");

        var bamMoi = db.BoBamMatKhau.HashPassword(tenTK, yeuCau.MatKhauMoi);
        using var upd = new SqlCommand("""
            UPDATE TaiKhoan
            SET MatKhauBam = @p,
                Email = CASE WHEN @e IS NOT NULL THEN @e ELSE Email END
            WHERE TenDangNhap = @u
            """, conn);
        upd.Parameters.AddWithValue("@p", bamMoi);
        upd.Parameters.AddWithValue("@e", (object?)emailLuu ?? DBNull.Value);
        upd.Parameters.AddWithValue("@u", tenTK);
        upd.ExecuteNonQuery();

        return (true, $"Đã cập nhật mật khẩu mới cho tài khoản '{tenTK}'.");
    }

    public (bool HopLe, string ThongBao, string? TenDangNhapChuan, string? EmailChuan) KiemTraTaiKhoanVaGmailKhoiPhuc(
        string tenDangNhap, string email)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap))
            return (false, "Vui lòng nhập Tên đăng nhập.", null, null);
        if (!LaEmailHopLe(email, out var emailChuan))
            return (false, "Vui lòng nhập địa chỉ Gmail hợp lệ.", null, null);

        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand(
            "SELECT TenDangNhap, Email FROM TaiKhoan WHERE TenDangNhap = @u", conn);
        cmd.Parameters.AddWithValue("@u", tenDangNhap.Trim());

        using var r = cmd.ExecuteReader();
        if (!r.Read())
            return (false, "Tên đăng nhập không tồn tại trong hệ thống.", null, null);

        var userDb = r.GetString(0);
        var emailDb = KetNoiCSDL.DocChuoiNull(r, 1);

        if (string.IsNullOrWhiteSpace(emailDb))
            return (false, "Tài khoản này chưa đăng ký Gmail khôi phục. Vui lòng liên hệ cấp trên hoặc Admin để cấp lại mật khẩu.", null, null);

        if (!string.Equals(emailDb.Trim(), emailChuan, StringComparison.OrdinalIgnoreCase))
            return (false, "Địa chỉ Gmail nhập vào không khớp với Gmail đã đăng ký cho tài khoản này.", null, null);

        return (true, "Thông tin tài khoản và Gmail hợp lệ.", userDb, emailDb.Trim().ToLowerInvariant());
    }

    public (bool ThanhCong, string ThongBao) DatLaiMatKhauBangOtp(string tenDangNhap, string matKhauMoi, string xacNhanMatKhau)
    {
        if (!LaMatKhauManh(matKhauMoi, out var loiMK))
            return (false, loiMK);
        if (matKhauMoi != xacNhanMatKhau)
            return (false, "Mật khẩu mới và xác nhận mật khẩu không trùng khớp.");

        using var conn = db.MoKetNoi();
        using var tim = new SqlCommand("SELECT TenDangNhap FROM TaiKhoan WHERE TenDangNhap = @u", conn);
        tim.Parameters.AddWithValue("@u", tenDangNhap.Trim());
        var userDb = tim.ExecuteScalar() as string;
        if (userDb is null)
            return (false, "Không tìm thấy tài khoản.");

        var bamMoi = db.BoBamMatKhau.HashPassword(userDb, matKhauMoi);
        using var upd = new SqlCommand("UPDATE TaiKhoan SET MatKhauBam = @p WHERE TenDangNhap = @u", conn);
        upd.Parameters.AddWithValue("@p", bamMoi);
        upd.Parameters.AddWithValue("@u", userDb);
        upd.ExecuteNonQuery();

        return (true, $"Đã đặt lại mật khẩu mới cho tài khoản '{userDb}'. Bạn có thể đăng nhập ngay bây giờ.");
    }

    public string? LayEmailTheoTenDangNhap(string tenDangNhap)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("SELECT Email FROM TaiKhoan WHERE TenDangNhap = @u", conn);
        cmd.Parameters.AddWithValue("@u", tenDangNhap);
        return cmd.ExecuteScalar() as string;
    }

    public (bool ThanhCong, string ThongBao) CapNhatTaiKhoanCaNhan(
        ThongTinPhienDangNhap phien, YeuCauCapNhatTaiKhoanCaNhan yeuCau)
    {
        if (!LaEmailHopLe(yeuCau.Email, out var emailChuan))
            return (false, "Địa chỉ Gmail không hợp lệ.");

        bool doiMK = !string.IsNullOrEmpty(yeuCau.MatKhauMoi) || !string.IsNullOrEmpty(yeuCau.XacNhanMatKhau);
        if (doiMK)
        {
            if (string.IsNullOrEmpty(yeuCau.MatKhauHienTai))
                return (false, "Vui lòng nhập mật khẩu hiện tại để đổi mật khẩu.");
            if (!LaMatKhauManh(yeuCau.MatKhauMoi, out var loiMK))
                return (false, loiMK);
            if (yeuCau.MatKhauMoi != yeuCau.XacNhanMatKhau)
                return (false, "Mật khẩu mới và xác nhận không trùng khớp.");
        }

        using var conn = db.MoKetNoi();
        if (doiMK)
        {
            using var tim = new SqlCommand("SELECT MatKhauBam FROM TaiKhoan WHERE TenDangNhap = @u", conn);
            tim.Parameters.AddWithValue("@u", phien.TenDangNhap);
            var bamCu = tim.ExecuteScalar() as string;
            if (bamCu is null || db.BoBamMatKhau.VerifyHashedPassword(phien.TenDangNhap, bamCu, yeuCau.MatKhauHienTai!) == PasswordVerificationResult.Failed)
                return (false, "Mật khẩu hiện tại không chính xác.");

            var bamMoi = db.BoBamMatKhau.HashPassword(phien.TenDangNhap, yeuCau.MatKhauMoi!);
            using var upd = new SqlCommand("UPDATE TaiKhoan SET Email = @e, MatKhauBam = @p WHERE TenDangNhap = @u", conn);
            upd.Parameters.AddWithValue("@e", emailChuan!);
            upd.Parameters.AddWithValue("@p", bamMoi);
            upd.Parameters.AddWithValue("@u", phien.TenDangNhap);
            upd.ExecuteNonQuery();
            return (true, "Đã cập nhật Gmail khôi phục và mật khẩu cá nhân thành công.");
        }
        else
        {
            using var upd = new SqlCommand("UPDATE TaiKhoan SET Email = @e WHERE TenDangNhap = @u", conn);
            upd.Parameters.AddWithValue("@e", emailChuan!);
            upd.Parameters.AddWithValue("@u", phien.TenDangNhap);
            upd.ExecuteNonQuery();
            return (true, "Đã cập nhật Gmail khôi phục tài khoản thành công.");
        }
    }
}
