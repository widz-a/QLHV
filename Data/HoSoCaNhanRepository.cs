using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;
using SchoolDashboard.Models;

namespace SchoolDashboard.Data;

public sealed class HoSoCaNhanRepository(KetNoiCSDL db)
{
    public void KhoiTao()
    {
        using var script = typeof(HoSoCaNhanRepository).Assembly.GetManifestResourceStream("SchoolDashboard.ProfileMigration")
            ?? throw new InvalidOperationException("Thiếu migration hồ sơ cá nhân.");
        using var reader = new StreamReader(script);
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand(reader.ReadToEnd(), conn);
        cmd.ExecuteNonQuery();
    }

    public HoSoCaNhan? Doc(string dangNhap)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT tk.MaTaiKhoan, p.AnhDaiDien, p.CapNhatLuc,
                   COALESCE(h.HoVaTen, c.HoVaTen, tk.HoTenHienThi, tk.TenDangNhap),
                   COALESCE(h.NgaySinh, p.NgaySinh), COALESCE(h.GioiTinh, p.GioiTinh),
                   COALESCE(h.DanToc, p.DanToc), COALESCE(h.QueQuan, p.QueQuan),
                   COALESCE(h.DiaChiThuongTru, p.ThuongTru),
                   COALESCE(h.SoDienThoai, c.SoDienThoai, p.DienThoai),
                   p.TamTru, p.LienHeTen, p.LienHeQuanHe, p.LienHeDienThoai, p.LienHeDiaChi,
                   CASE WHEN LEN(h.SoCCCD) > 4 THEN N'••••••' + RIGHT(h.SoCCCD, 4)
                        WHEN LEN(h.SoCCCD) > 0 THEN N'••••••' END
            FROM dbo.TaiKhoan tk
            LEFT JOIN dbo.HocVien h ON h.MaHocVien = tk.MaHocVien
            LEFT JOIN dbo.CanBoPQLHV c ON c.MaCanBo = tk.MaCanBo
            LEFT JOIN dbo.HoSoCaNhan p ON p.MaTaiKhoan = tk.MaTaiKhoan
            WHERE tk.TenDangNhap = @u
            """, conn);
        cmd.Parameters.AddWithValue("@u", dangNhap);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        string? Text(int i) => KetNoiCSDL.DocChuoiNull(r, i);
        return new HoSoCaNhan
        {
            MaTaiKhoan = r.GetInt32(0), AnhDaiDien = Text(1), CapNhatLuc = KetNoiCSDL.DocNgayNull(r, 2),
            HoTen = r.GetString(3), NgaySinh = KetNoiCSDL.DocNgayNull(r, 4), GioiTinh = Text(5),
            DanToc = Text(6), QueQuan = Text(7), ThuongTru = Text(8), DienThoai = Text(9),
            TamTru = Text(10), LienHeTen = Text(11), LienHeQuanHe = Text(12), LienHeDienThoai = Text(13),
            LienHeDiaChi = Text(14), CccdDaChe = Text(15)
        };
    }

    public string? XemCccdCuaToi(string dangNhap)
    {
        using var conn = db.MoKetNoi();
        using var cmd = new SqlCommand("""
            SELECT h.SoCCCD FROM dbo.TaiKhoan tk
            JOIN dbo.HocVien h ON tk.MaHocVien = h.MaHocVien
            WHERE tk.TenDangNhap = @u AND tk.CapQuyen = N'HocVien'
            """, conn);
        cmd.Parameters.AddWithValue("@u", dangNhap);
        return cmd.ExecuteScalar() as string;
    }

    public string? Luu(string dangNhap, HoSoCaNhan model, bool doiAnh, string? anhMoi)
    {
        Validator.ValidateObject(model, new ValidationContext(model), true);
        if (model.NgaySinh?.Date > DateTime.Today)
            throw new ValidationException("Ngày sinh không được ở tương lai.");

        using var conn = db.MoKetNoi();
        using var tx = conn.BeginTransaction();
        using var cmd = new SqlCommand("""
            DECLARE @id int, @hv nvarchar(20), @cb nvarchar(20), @anhCu varchar(37);
            SELECT @id = MaTaiKhoan, @hv = MaHocVien, @cb = MaCanBo
                FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK) WHERE TenDangNhap = @u;
            IF @id IS NULL THROW 51001, N'Không tìm thấy tài khoản.', 1;

            IF @hv IS NOT NULL
            BEGIN
                IF @ngay IS NULL OR @gioi IS NULL OR @toc IS NULL
                    THROW 51002, N'Hồ sơ học viên cần ngày sinh, giới tính và dân tộc.', 1;
                UPDATE dbo.HocVien SET HoVaTen = @ten, NgaySinh = @ngay, GioiTinh = @gioi,
                    DanToc = @toc, QueQuan = COALESCE(@que, N''), DiaChiThuongTru = COALESCE(@tru, N''),
                    SoDienThoai = COALESCE(@dt, N'') WHERE MaHocVien = @hv;
            END
            ELSE IF @cb IS NOT NULL
                UPDATE dbo.CanBoPQLHV SET HoVaTen = @ten, SoDienThoai = COALESCE(@dt, N'') WHERE MaCanBo = @cb;
            ELSE
                UPDATE dbo.TaiKhoan SET HoTenHienThi = @ten WHERE MaTaiKhoan = @id;

            IF NOT EXISTS (SELECT 1 FROM dbo.HoSoCaNhan WHERE MaTaiKhoan = @id)
                INSERT dbo.HoSoCaNhan (MaTaiKhoan) VALUES (@id);

            SELECT @anhCu = AnhDaiDien FROM dbo.HoSoCaNhan WHERE MaTaiKhoan = @id;
            UPDATE dbo.HoSoCaNhan SET
                AnhDaiDien = CASE WHEN @doiAnh = 1 THEN @anh ELSE AnhDaiDien END,
                NgaySinh = CASE WHEN @hv IS NULL THEN @ngay END,
                GioiTinh = CASE WHEN @hv IS NULL THEN @gioi END,
                DanToc = CASE WHEN @hv IS NULL THEN @toc END,
                QueQuan = CASE WHEN @hv IS NULL THEN @que END,
                ThuongTru = CASE WHEN @hv IS NULL THEN @tru END,
                DienThoai = CASE WHEN @hv IS NULL AND @cb IS NULL THEN @dt END,
                TamTru = @tam, LienHeTen = @lh, LienHeQuanHe = @qh, LienHeDienThoai = @lhdt,
                LienHeDiaChi = @lhdc, CapNhatLuc = SYSUTCDATETIME() WHERE MaTaiKhoan = @id;
            SELECT @anhCu;
            """, conn, tx);

        void Add(string ten, object? value) => cmd.Parameters.AddWithValue(ten, value ?? DBNull.Value);
        static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        Add("@u", dangNhap); Add("@ten", model.HoTen.Trim()); Add("@ngay", model.NgaySinh?.Date);
        Add("@gioi", Clean(model.GioiTinh)); Add("@toc", Clean(model.DanToc)); Add("@que", Clean(model.QueQuan));
        Add("@tru", Clean(model.ThuongTru)); Add("@dt", Clean(model.DienThoai)); Add("@tam", Clean(model.TamTru));
        Add("@lh", Clean(model.LienHeTen)); Add("@qh", Clean(model.LienHeQuanHe));
        Add("@lhdt", Clean(model.LienHeDienThoai)); Add("@lhdc", Clean(model.LienHeDiaChi));
        Add("@doiAnh", doiAnh); Add("@anh", anhMoi);
        var cu = cmd.ExecuteScalar() as string;
        tx.Commit();
        return cu;
    }
}
