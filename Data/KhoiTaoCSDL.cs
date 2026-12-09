using Microsoft.Data.SqlClient;

namespace SchoolDashboard.Data;

public class KhoiTaoCSDL(IConfiguration config, IWebHostEnvironment env, ILogger<KhoiTaoCSDL> logger)
{
    public void KhoiTao()
    {
        var chuoiKetNoi = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Thiếu chuỗi kết nối Default trong appsettings.json.");

        DamBaoDatabaseTonTai(chuoiKetNoi);
        ChayKichBanBang(chuoiKetNoi);
        NapDuLieuMauNeuChuaCo(chuoiKetNoi);
    }

    private void DamBaoDatabaseTonTai(string chuoiKetNoi)
    {
        var builder = new SqlConnectionStringBuilder(chuoiKetNoi);
        var tenDb = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(tenDb)) return;

        builder.InitialCatalog = "master";
        using var conn = new SqlConnection(builder.ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand(
            $"IF DB_ID(@db) IS NULL EXEC('CREATE DATABASE [' + @db + ']')", conn);
        cmd.Parameters.AddWithValue("@db", tenDb);
        cmd.ExecuteNonQuery();
    }

    private void ChayKichBanBang(string chuoiKetNoi)
    {
        var duongDanSql = Path.Combine(env.ContentRootPath, "database.sql");
        if (!File.Exists(duongDanSql)) return;

        var kichBan = File.ReadAllText(duongDanSql);
        var cacLo = System.Text.RegularExpressions.Regex.Split(
            kichBan, @"^\s*GO\s*$",
            System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        using var conn = new SqlConnection(chuoiKetNoi);
        conn.Open();
        foreach (var lo in cacLo)
        {
            var sql = lo.Trim();
            if (string.IsNullOrWhiteSpace(sql) || sql.StartsWith("USE ", StringComparison.OrdinalIgnoreCase) ||
                sql.Contains("CREATE DATABASE", StringComparison.OrdinalIgnoreCase))
                continue;

            using var cmd = new SqlCommand(sql, conn);
            cmd.ExecuteNonQuery();
        }
    }

    private void NapDuLieuMauNeuChuaCo(string chuoiKetNoi)
    {
        using var conn = new SqlConnection(chuoiKetNoi);
        conn.Open();

        // Xóa 2 bảng tiếng Anh cũ (Users, Students) nếu còn sót từ phiên bản Razor Pages cũ
        using (var cleanCmd = new SqlCommand("""
            IF OBJECT_ID(N'dbo.Students', N'U') IS NOT NULL DROP TABLE dbo.Students;
            IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
            """, conn))
        {
            cleanCmd.ExecuteNonQuery();
        }

        // Kiểm tra đã nạp danh mục chức vụ chưa
        using (var checkCmd = new SqlCommand("SELECT COUNT(1) FROM DanhMucChucVu", conn))
        {
            if ((int)checkCmd.ExecuteScalar()! > 0) return;
        }

        logger.LogInformation("Đang nạp dữ liệu mẫu nghiệp vụ Học viện CAND vào cơ sở dữ liệu...");

        using var tx = conn.BeginTransaction();
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = """
                -- 1. 16 Chức vụ học viên theo đúng chuẩn quy định
                INSERT INTO DanhMucChucVu (MaChucVu, TenChucVu, NhomChucVu, ThuTu) VALUES
                (N'BT', N'Trung đội trưởng (BT)', N'Trung đội / Học viện', 1),
                (N'BP', N'Trung đội phó (BP)', N'Trung đội / Học viện', 2),
                (N'BTCĐ', N'Bí thư chi đoàn (BTCĐ)', N'Trung đội / Học viện', 3),
                (N'PBTCĐ', N'Phó bí thư chi đoàn (PBTCĐ)', N'Trung đội / Học viện', 4),
                (N'BTLCĐ', N'Bí thư liên chi đoàn (BTLCĐ)', N'Trung đội / Học viện', 5),
                (N'PBTLCĐ', N'Phó bí thư liên chi đoàn (PBTLCĐ)', N'Trung đội / Học viện', 6),
                (N'CHTHPN', N'Chi hội trưởng hội phụ nữ (CHTHPN)', N'Trung đội / Học viện', 7),
                (N'PCHTHPN', N'Phó chi hội trưởng hội phụ nữ (PCHTHPN)', N'Trung đội / Học viện', 8),
                (N'UVĐHV', N'Ủy viên BCH Đoàn Học viện (UVĐHV)', N'Trung đội / Học viện', 9),
                (N'UVHPNHV', N'Ủy viên BCH Hội phụ nữ Học viện (UVHPNHV)', N'Trung đội / Học viện', 10),
                (N'AT', N'Tiểu đội trưởng (AT)', N'Tiểu đội / Chi bộ', 11),
                (N'AP', N'Tiểu đội phó (AP)', N'Tiểu đội / Chi bộ', 12),
                (N'CUVCB', N'Chi ủy viên chi bộ (CUVCB)', N'Tiểu đội / Chi bộ', 13),
                (N'UVĐ', N'Ủy viên BCH Liên chi đoàn, Chi đoàn (UVĐ)', N'Tiểu đội / Chi bộ', 14),
                (N'TTTPN', N'Tổ trưởng tổ phụ nữ (TTTPN)', N'Tiểu đội / Chi bộ', 15),
                (N'PTTTPN', N'Phó tổ trưởng tổ phụ nữ (PTTTPN)', N'Tiểu đội / Chi bộ', 16);

                -- 2. Danh mục mối quan hệ gia đình
                INSERT INTO DanhMucQuanHeGiaDinh (MaQuanHe, TenQuanHe, ThuTu) VALUES
                (N'BO', N'Bố đẻ', 1),
                (N'ME', N'Mẹ đẻ', 2),
                (N'ANH', N'Anh ruột', 3),
                (N'CHI', N'Chị ruột', 4),
                (N'EM', N'Em ruột', 5),
                (N'VO', N'Vợ', 6),
                (N'CHONG', N'Chồng', 7),
                (N'CON', N'Con', 8);

                -- 3. Danh mục đối tượng tuyển sinh
                INSERT INTO DanhMucDoiTuongTuyenSinh (MaDoiTuong, TenDoiTuong, ThuTu) VALUES
                (N'HSPT', N'Học sinh phổ thông', 1),
                (N'CBDH', N'Cán bộ đi học', 2),
                (N'CSNV', N'Chiến sĩ nghĩa vụ', 3),
                (N'QD', N'Quân đội', 4);

                -- 4. Cán bộ Phòng Quản lý học viên (không thuộc biên chế trung đội)
                INSERT INTO CanBoPQLHV (MaCanBo, HoVaTen, CapBac, LoaiCanBo, ChucVuCongTac, DonVi, SoDienThoai) VALUES
                (N'CB01', N'Trần Quốc Bảo', N'Thượng tá', N'LanhDaoPQLHV', N'Trưởng phòng Quản lý học viên', N'Phòng Quản lý học viên', N'0912345111'),
                (N'CB02', N'Nguyễn Minh Tuấn', N'Trung tá', N'LanhDaoPQLHV', N'Phó Trưởng phòng Quản lý học viên', N'Phòng Quản lý học viên', N'0912345222'),
                (N'CB03', N'Lê Hoàng Nam', N'Thiếu tá', N'GVCN', N'Giáo viên chủ nhiệm (Chủ nhiệm trung đội)', N'Phòng Quản lý học viên', N'0988112233'),
                (N'CB04', N'Phạm Thu Hương', N'Đại úy', N'GVCN', N'Giáo viên chủ nhiệm (Chủ nhiệm trung đội)', N'Phòng Quản lý học viên', N'0988445566');

                -- 5. Trung đội & Tiểu đội
                INSERT INTO TrungDoi (MaTrungDoi, TenTrungDoi, TenKhoaHoc, CacNamHoc, MaGVCN) VALUES
                (N'B9D56', N'Trung đội B9D56', N'Khóa D56', N'2024 - 2025; 2025 - 2026; 2026 - 2027; 2027 - 2028', N'CB03'),
                (N'B10D56', N'Trung đội B10D56', N'Khóa D56', N'2024 - 2025; 2025 - 2026; 2026 - 2027; 2027 - 2028', N'CB04');

                INSERT INTO TieuDoi (MaTieuDoi, TenTieuDoi, MaTrungDoi, ThuTu) VALUES
                (N'B9D56-A1', N'Tiểu đội 1', N'B9D56', 1),
                (N'B9D56-A2', N'Tiểu đội 2', N'B9D56', 2),
                (N'B9D56-A3', N'Tiểu đội 3', N'B9D56', 3),
                (N'B10D56-A1', N'Tiểu đội 1', N'B10D56', 1),
                (N'B10D56-A2', N'Tiểu đội 2', N'B10D56', 2);

                -- 6. Hồ sơ Học viên (BT, BP vẫn thuộc biên chế của một tiểu đội)
                INSERT INTO HocVien (MaHocVien, HoVaTen, NgaySinh, GioiTinh, DanToc, QueQuan, DiaChiThuongTru, SoCCCD, SoDienThoai,
                    MaTieuDoi, MaTrungDoi, MaChucVu, NgayVaoDangDuBi, NgayVaoDangChinhThuc, DiaPhuongTuyenSinh, MaDoiTuongTuyenSinh, NgayVaoNganh, HeSoLuong) VALUES
                (N'B9D56001', N'Nguyễn Đức Anh', '2005-03-14', N'Nam', N'Kinh', N'Nam Trực, Nam Định', N'Số 18 Trần Hưng Đạo, TP. Nam Định', N'036205001234', N'0971001101',
                    N'B9D56-A1', N'B9D56', N'BT', '2023-05-19', '2024-05-19', N'Công an tỉnh Nam Định', N'HSPT', '2024-09-05', 0.50),
                (N'B9D56002', N'Vũ Minh Quân', '2003-08-22', N'Nam', N'Kinh', N'Đông Hưng, Thái Bình', N'Xã Đông Hợp, Đông Hưng, Thái Bình', N'034203004512', N'0971001102',
                    N'B9D56-A2', N'B9D56', N'BP', '2023-02-03', '2024-02-03', N'Công an tỉnh Thái Bình', N'CSNV', '2022-02-15', 1.50),
                (N'B9D56003', N'Hoàng Gia Huy', '2006-01-19', N'Nam', N'Tày', N'Hòa An, Cao Bằng', N'Phường Sông Bằng, TP. Cao Bằng', N'004206002381', N'0971001103',
                    N'B9D56-A1', N'B9D56', N'AT', '2025-05-19', NULL, N'Công an tỉnh Cao Bằng', N'HSPT', '2024-09-05', 0.40),
                (N'B9D56004', N'Đặng Tuấn Kiệt', '2006-06-10', N'Nam', N'Kinh', N'Thanh Chương, Nghệ An', N'Phường Hưng Dũng, TP. Vinh, Nghệ An', N'040206008819', N'0971001104',
                    N'B9D56-A1', N'B9D56', N'AP', NULL, NULL, N'Công an tỉnh Nghệ An', N'HSPT', '2024-09-05', 0.40),
                (N'B9D56005', N'Lương Thùy Linh', '2006-09-02', N'Nữ', N'Kinh', N'Yên Phong, Bắc Ninh', N'Phường Suối Hoa, TP. Bắc Ninh', N'027306005112', N'0971001105',
                    N'B9D56-A1', N'B9D56', N'CHTHPN', '2025-03-26', NULL, N'Công an tỉnh Bắc Ninh', N'HSPT', '2024-09-05', 0.40),
                (N'B9D56006', N'Bùi Khánh Duy', '2001-11-28', N'Nam', N'Kinh', N'Hoằng Hóa, Thanh Hóa', N'Phường Đông Vệ, TP. Thanh Hóa', N'038201009124', N'0971001106',
                    N'B9D56-A2', N'B9D56', N'AT', '2021-12-22', '2022-12-22', N'Công an tỉnh Thanh Hóa', N'CBDH', '2020-10-01', 4.20),
                (N'B9D56007', N'Phan Thanh Tùng', '2006-04-15', N'Nam', N'Kinh', N'Cẩm Xuyên, Hà Tĩnh', N'Thị trấn Cẩm Xuyên, Hà Tĩnh', N'042206003390', N'0971001107',
                    N'B9D56-A2', N'B9D56', NULL, NULL, NULL, N'Công an tỉnh Hà Tĩnh', N'HSPT', '2024-09-05', 0.40),
                (N'B9D56008', N'Trịnh Bảo Ngọc', '2006-07-21', N'Nữ', N'Kinh', N'Vĩnh Tường, Vĩnh Phúc', N'Phường Liên Bảo, Vĩnh Yên, Vĩnh Phúc', N'026306007741', N'0971001108',
                    N'B9D56-A3', N'B9D56', N'AT', NULL, NULL, N'Công an tỉnh Vĩnh Phúc', N'HSPT', '2024-09-05', 0.40),
                (N'B9D56009', N'Ngô Quốc Khánh', '2004-09-02', N'Nam', N'Mường', N'Lương Sơn, Hòa Bình', N'Thị trấn Lương Sơn, Hòa Bình', N'017204006215', N'0971001109',
                    N'B9D56-A3', N'B9D56', N'BTCĐ', '2024-03-26', '2025-03-26', N'Bộ Tư lệnh Cảnh vệ', N'QD', '2023-03-01', 1.35),
                (N'B10D56001', N'Đỗ Hải Đăng', '2005-12-05', N'Nam', N'Kinh', N'Hà Đông, Hà Nội', N'Phường Văn Quán, Hà Đông, Hà Nội', N'001205019928', N'0971001110',
                    N'B10D56-A1', N'B10D56', N'BT', '2024-05-19', '2025-05-19', N'Công an TP. Hà Nội', N'HSPT', '2024-09-05', 0.50);

                -- 7. Quân trang học viên
                INSERT INTO QuanTrangHocVien (MaHocVien, CoQuanAo, CoGiay, CoMu) VALUES
                (N'B9D56001', N'Số 4 (L)', N'41', N'57'),
                (N'B9D56002', N'Số 4 (L)', N'42', N'58'),
                (N'B9D56003', N'Số 3 (M)', N'40', N'56'),
                (N'B9D56004', N'Số 4 (L)', N'41', N'57'),
                (N'B9D56005', N'Số 2 (S - Nữ)', N'37', N'54'),
                (N'B9D56006', N'Số 5 (XL)', N'42', N'58'),
                (N'B9D56007', N'Số 3 (M)', N'40', N'56'),
                (N'B9D56008', N'Số 2 (S - Nữ)', N'38', N'55'),
                (N'B9D56009', N'Số 4 (L)', N'41', N'57'),
                (N'B10D56001', N'Số 4 (L)', N'41', N'57');

                -- 8. Thông tin gia đình học viên
                INSERT INTO GiaDinhHocVien (MaHocVien, HoVaTen, MaQuanHe, NamSinh, NgheNghiep, DonViCongTac, ChucVu) VALUES
                (N'B9D56001', N'Nguyễn Văn Hùng', N'BO', 1977, N'Cán bộ Công an', N'Công an tỉnh Nam Định', N'Phó Đội trưởng'),
                (N'B9D56001', N'Trần Thị Mai', N'ME', 1980, N'Giáo viên THPT', N'Trường THPT Lê Hồng Phong', N'Tổ trưởng bộ môn'),
                (N'B9D56001', N'Nguyễn Minh Thư', N'EM', 2010, N'Học sinh', N'Trường THCS Trần Đăng Ninh', N'Học sinh'),
                (N'B9D56002', N'Vũ Trọng Nghĩa', N'BO', 1975, N'Làm ruộng', N'Xã Đông Hợp, Đông Hưng', N'Không'),
                (N'B9D56002', N'Phạm Thị Lan', N'ME', 1978, N'Kế toán', N'UBND xã Đông Hợp', N'Kế toán viên'),
                (N'B9D56006', N'Bùi Văn Sơn', N'BO', 1972, N'Quân nhân nghỉ hưu', N'Bộ CHQS tỉnh Thanh Hóa', N'Thiếu tá'),
                (N'B9D56006', N'Lê Thị Hồng Nhung', N'VO', 2002, N'Dược sĩ', N'Bệnh viện Đa khoa tỉnh Thanh Hóa', N'Nhân viên khoa Dược');

                -- 9. Môn học & Lịch thi theo lớp
                INSERT INTO MonHoc (MaMonHoc, TenMonHoc, SoTinChi, CoDiemTH) VALUES
                (N'NV01', N'Nghiệp vụ cơ bản Công an nhân dân', 4, 1),
                (N'PL02', N'Luật Hình sự và Tố tụng hình sự', 3, 0),
                (N'DL03', N'Điều lệnh, Quân sự, Võ thuật CAND', 3, 1),
                (N'CN04', N'An toàn thông tin & Phòng chống tội phạm mạng', 3, 1);

                INSERT INTO LopHocPhanTrungDoi (MaMonHoc, MaTrungDoi, NamHoc, HocKy, HinhThucThiCuoiHocPhan, NgayThiCuoiHocPhan) VALUES
                (N'NV01', N'B9D56', N'2025 - 2026', 2, N'Vấn đáp nghiệp vụ', '2026-12-20'),
                (N'PL02', N'B9D56', N'2025 - 2026', 2, N'Tự luận (120 phút)', '2026-12-26'),
                (N'DL03', N'B9D56', N'2025 - 2026', 2, N'Thực hành Điều lệnh & Võ thuật', '2027-01-05'),
                (N'PL02', N'B10D56', N'2025 - 2026', 2, N'Tự luận (120 phút)', '2026-12-27');

                -- 10. Điểm học tập mẫu (tất cả điểm thành phần đều là bội số của 0,5; một số học phần chưa thi CP = NULL)
                INSERT INTO DiemHocTap (MaLopHocPhan, MaHocVien, DiemKTTX, DiemTH, DiemGHP, DiemCP) VALUES
                (1, N'B9D56001', 8.5, 9.0, 8.5, 9.0),
                (1, N'B9D56002', 8.0, 8.5, 8.0, 8.5),
                (1, N'B9D56003', 7.5, 8.0, 7.5, 8.0),
                (1, N'B9D56004', 7.0, 7.5, 7.0, 7.5),
                (1, N'B9D56005', 9.0, 8.5, 9.0, 9.5),
                (1, N'B9D56006', 8.5, 9.0, 8.5, 8.5),
                (1, N'B9D56007', 6.0, 6.5, 5.5, 6.0),
                (2, N'B9D56001', 8.5, NULL, 9.0, 8.5),
                (2, N'B9D56002', 7.5, NULL, 8.0, 8.0),
                (2, N'B9D56003', 7.0, NULL, 7.5, NULL), -- Chưa có điểm CP -> hệ thống ẩn điểm HP
                (2, N'B9D56005', 9.0, NULL, 9.0, NULL); -- Chưa có điểm CP -> hệ thống ẩn điểm HP

                -- 11. Điểm rèn luyện mẫu qua 2 năm học (2024-2025 hệ số 1.0 & 2025-2026 hệ số 1.1)
                INSERT INTO DiemRenLuyenThang (MaHocVien, NamHoc, HocKy, Thang, Nam, DiemTieuDoiDeXuat, NhanXetTieuDoi, DiemTrungDoiXet, NhanXetTrungDoi, DiemGVCNXacNhan, NhanXetGVCN, TrangThai, NguoiCapNhat) VALUES
                (N'B9D56001', N'2024 - 2025', 1, 10, 2024, 9.0, N'Gương mẫu chấp hành điều lệnh', 9.0, N'Nhất trí đề xuất', 9.0, N'Hoàn thành xuất sắc', N'DaXacNhan', N'Thiếu tá Lê Hoàng Nam'),
                (N'B9D56001', N'2024 - 2025', 2, 3, 2025, 9.2, N'Chỉ huy trung đội sâu sát', 9.2, N'Nhất trí', 9.2, N'Xuất sắc', N'DaXacNhan', N'Thiếu tá Lê Hoàng Nam'),
                (N'B9D56001', N'2025 - 2026', 1, 10, 2025, 9.4, N'Duy trì tốt nền nếp nội vụ', 9.4, N'Tốt', 9.4, N'Xác nhận', N'DaXacNhan', N'Thiếu tá Lê Hoàng Nam'),
                (N'B9D56001', N'2025 - 2026', 2, 11, 2026, 9.5, N'Tích cực tham gia phong trào', 9.5, N'Nhất trí', 9.5, N'Xuất sắc', N'DaXacNhan', N'Thiếu tá Lê Hoàng Nam'),
                (N'B9D56002', N'2024 - 2025', 1, 10, 2024, 8.4, N'Chấp hành nghiêm kỷ luật', 8.5, N'Bổ sung điểm trực', 8.5, N'Tốt', N'DaXacNhan', N'Thiếu tá Lê Hoàng Nam'),
                (N'B9D56002', N'2025 - 2026', 2, 11, 2026, 8.8, N'Tác phong nhanh nhẹn', 8.8, N'Nhất trí', 8.8, N'Tốt', N'DaXacNhan', N'Thiếu tá Lê Hoàng Nam'),
                (N'B9D56003', N'2025 - 2026', 2, 12, 2026, 8.5, N'Hoàn thành tốt nhiệm vụ AT', 8.6, N'Đề nghị GVCN xác nhận', NULL, N'', N'ChoGVCNXacNhan', N'Nguyễn Đức Anh (BT)'),
                (N'B9D56004', N'2025 - 2026', 2, 12, 2026, 8.2, N'Thực hiện đúng giờ giấc', NULL, N'', NULL, N'', N'ChoTrungDoiXet', N'Hoàng Gia Huy (AT)'),
                (N'B9D56007', N'2025 - 2026', 2, 11, 2026, 6.5, N'Còn chậm giờ nội vụ 1 buổi', 6.5, N'Nhắc nhở khắc phục', 6.5, N'Xếp loại Trung bình', N'DaXacNhan', N'Thiếu tá Lê Hoàng Nam');

                -- 12. Khen thưởng & Kỷ luật
                INSERT INTO KhenThuongKyLuat (MaHocVien, LoaiHoSo, HinhThuc, SoQuyetDinh, NgayQuyetDinh, CapQuyetDinh, NoiDung) VALUES
                (N'B9D56001', N'KhenThuong', N'Giấy khen Giám đốc Học viện', N'418/QĐ-T01-PQLHV', '2026-05-19', N'Giám đốc Học viện', N'Thành tích xuất sắc trong phong trào thi đua Học tập tốt - Rèn luyện nghiêm năm học 2025 - 2026'),
                (N'B9D56005', N'KhenThuong', N'Biểu dương cấp Phòng QLHV', N'102/QĐ-PQLHV', '2026-10-20', N'Trưởng phòng Quản lý học viên', N'Tổ chức xuất sắc hoạt động Chi hội Phụ nữ khối học viên D56'),
                (N'B9D56007', N'KyLuat', N'Nhắc nhở / Phê bình trước trung đội', N'19/TB-PQLHV', '2026-11-12', N'Phòng Quản lý học viên', N'Sắp xếp nội vụ vệ sinh cá nhân chưa đúng quy định kiểm tra đột xuất sáng thứ Tư');

                -- 13. Đăng ký nghỉ tranh thủ trong ngày (có đơn đã duyệt hôm nay để test liên kết Điểm danh tự động!)
                INSERT INTO NghiTranhThu (MaNghiTranhThu, MaHocVien, NgayNghi, TuGio, DenGio, LyDo, DiaDiemNghi, SoDienThoaiLienHe, TrangThai,
                    NguoiGiaiQuyetGVCN, YKienGVCN, ThoiGianGVCN, NguoiGiaiQuyetPQLHV, YKienPQLHV, ThoiGianPQLHV) VALUES
                (N'NTT-20261208-01', N'B9D56005', CAST(GETDATE() AS DATE), '07:30:00', '21:00:00', N'Thăm bố mẹ lên khám bệnh tại Bệnh viện Quân y 103', N'Số 261 Phùng Hưng, Hà Đông, Hà Nội', N'0971001105', N'DaDuyet',
                    N'Thiếu tá Lê Hoàng Nam', N'Học viên chấp hành tốt, đề nghị Lãnh đạo Phòng giải quyết', DATEADD(HOUR, -3, GETDATE()),
                    N'Thượng tá Trần Quốc Bảo', N'Đồng ý giải quyết nghỉ tranh thủ trong ngày, đảm bảo giờ có mặt', DATEADD(HOUR, -2, GETDATE())),
                (N'NTT-20261209-02', N'B9D56004', DATEADD(DAY, 1, CAST(GETDATE() AS DATE)), '08:00:00', '17:30:00', N'Giải quyết thủ tục cấp đổi thẻ BHYT thân nhân', N'Quận Thanh Xuân, Hà Nội', N'0971001104', N'ChoPQLHVDuyet',
                    N'Thiếu tá Lê Hoàng Nam', N'Đã kiểm tra lịch học buổi chiều trống, kính trình Lãnh đạo PQLHV', DATEADD(HOUR, -1, GETDATE()),
                    NULL, N'', NULL),
                (N'NTT-20261210-03', N'B9D56007', DATEADD(DAY, 2, CAST(GETDATE() AS DATE)), '13:30:00', '18:00:00', N'Nhận tài liệu học tập gia đình gửi tại bến xe Mỹ Đình', N'Phường Mỹ Đình 2, Nam Từ Liêm, Hà Nội', N'0971001107', N'ChoGVCNDuyet',
                    NULL, N'', NULL, NULL, N'', NULL);

                -- 14. Thông báo hệ thống tương ứng
                INSERT INTO ThongBaoHeThong (TieuDe, NoiDung, LoaiThongBao, MaThamChieu, DuongDan, CapQuyenNhan, MaTrungDoiNhan, MaNguoiNhan) VALUES
                (N'Trình Lãnh đạo PQLHV duyệt nghỉ tranh thủ', N'GVCN Trung đội B9D56 trình đơn NTT-20261209-02 của học viên Đặng Tuấn Kiệt.', N'NghiTranhThu', N'NTT-20261209-02', N'/nghi-tranh-thu', N'LanhDaoPQLHV', N'B9D56', NULL),
                (N'Đơn xin nghỉ tranh thủ mới chờ GVCN giải quyết', N'Học viên Phan Thanh Tùng (B9D56) đăng ký nghỉ tranh thủ mã NTT-20261210-03.', N'NghiTranhThu', N'NTT-20261210-03', N'/nghi-tranh-thu', N'GVCN', N'B9D56', NULL);

                -- 15. Đợt trực - nghỉ cuối tuần (5 bước mẫu)
                INSERT INTO DotTrucNghi (TenDot, LoaiDot, ThoiGianBatDau, ThoiGianKetThuc, GhiChu, NguoiTao, TrangThai) VALUES
                (N'Trực - Nghỉ cuối tuần Tuần 2 Tháng 12', N'Cuối tuần',
                    DATEADD(HOUR, 17, CAST(DATEADD(DAY, 4, CAST(GETDATE() AS DATE)) AS DATETIME)),
                    DATEADD(HOUR, 21, CAST(DATEADD(DAY, 6, CAST(GETDATE() AS DATE)) AS DATETIME)),
                    N'Đảm bảo tối thiểu 40% quân số trực sẵn sàng chiến đấu tại Học viện', N'Thượng tá Trần Quốc Bảo', N'DangTrienKhai');

                INSERT INTO ChiTieuTrucTrungDoi (MaDot, MaTrungDoi, SoLuongTruc, NguoiGiao, GhiChu) VALUES
                (1, N'B9D56', 4, N'Thiếu tá Lê Hoàng Nam', N'Phân bổ đều cho 3 tiểu đội trực nội vụ và tuần tra');

                INSERT INTO ChiTieuTrucTieuDoi (MaDot, MaTrungDoi, MaTieuDoi, SoLuongTrucGiao, NguoiGiao) VALUES
                (1, N'B9D56', N'B9D56-A1', 2, N'Nguyễn Đức Anh (BT)'),
                (1, N'B9D56', N'B9D56-A2', 1, N'Nguyễn Đức Anh (BT)'),
                (1, N'B9D56', N'B9D56-A3', 1, N'Nguyễn Đức Anh (BT)');

                INSERT INTO PhanCongTrucNghiHocVien (MaDot, MaHocVien, NhiemVu, NguoiLapDanhSach, NoiDangKyNghi, DiaChiNghiChiTiet, SoDienThoaiLienHe, NguoiThanLienHe, ThoiGianKeKhai) VALUES
                (1, N'B9D56001', N'Truc', N'Hoàng Gia Huy (AT)', N'', N'', N'', N'', NULL),
                (1, N'B9D56003', N'Truc', N'Hoàng Gia Huy (AT)', N'', N'', N'', N'', NULL),
                (1, N'B9D56004', N'DuocNghi', N'Hoàng Gia Huy (AT)', N'Hà Nội', N'Số 45 Nguyễn Trãi, Thanh Xuân, Hà Nội', N'0971001104', N'Chú ruột Đặng Văn Hòa - 0913224455', GETDATE()),
                (1, N'B9D56005', N'DuocNghi', N'Hoàng Gia Huy (AT)', N'Bắc Ninh', N'Phường Suối Hoa, TP. Bắc Ninh', N'0971001105', N'Mẹ đẻ Nguyễn Thị Hạnh - 0982334455', GETDATE()),
                (1, N'B9D56002', N'Truc', N'Bùi Khánh Duy (AT)', N'', N'', N'', N'', NULL),
                (1, N'B9D56006', N'DuocNghi', N'Bùi Khánh Duy (AT)', N'', N'', N'', N'', NULL),
                (1, N'B9D56007', N'DuocNghi', N'Bùi Khánh Duy (AT)', N'', N'', N'', N'', NULL),
                (1, N'B9D56008', N'Truc', N'Trịnh Bảo Ngọc (AT)', N'', N'', N'', N'', NULL),
                (1, N'B9D56009', N'DuocNghi', N'Trịnh Bảo Ngọc (AT)', N'Hòa Bình', N'Thị trấn Lương Sơn, Hòa Bình', N'0971001109', N'Bố đẻ Ngô Văn Bình - 0915667788', GETDATE());
                """;
            cmd.ExecuteNonQuery();
            tx.Commit();
            logger.LogInformation("Đã nạp hoàn tất dữ liệu mẫu Học viện CAND (bảng TaiKhoan để trống Admin chờ khởi tạo lần đầu).");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}
