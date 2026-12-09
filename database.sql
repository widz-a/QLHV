-- =====================================================================
-- CƠ SỞ DỮ LIỆU QUẢN LÝ HỌC VIÊN HỌC VIỆN, TRƯỜNG CÔNG AN NHÂN DÂN
-- Hệ quản trị: Microsoft SQL Server (Tên bảng và cột Tiếng Việt)
-- =====================================================================
IF DB_ID(N'SchoolDashboard') IS NULL
    CREATE DATABASE SchoolDashboard;
GO
USE SchoolDashboard;
GO

-- 1. CÁC BẢNG DANH MỤC (CHỈ ADMIN ĐƯỢC CHỈNH SỬA)
IF OBJECT_ID(N'dbo.DanhMucChucVu', N'U') IS NULL
CREATE TABLE DanhMucChucVu (
    MaChucVu NVARCHAR(20) PRIMARY KEY,
    TenChucVu NVARCHAR(120) NOT NULL,
    NhomChucVu NVARCHAR(60) NOT NULL,
    ThuTu INT NOT NULL DEFAULT 0
);

IF OBJECT_ID(N'dbo.DanhMucQuanHeGiaDinh', N'U') IS NULL
CREATE TABLE DanhMucQuanHeGiaDinh (
    MaQuanHe NVARCHAR(20) PRIMARY KEY,
    TenQuanHe NVARCHAR(80) NOT NULL,
    ThuTu INT NOT NULL DEFAULT 0
);

IF OBJECT_ID(N'dbo.DanhMucDoiTuongTuyenSinh', N'U') IS NULL
CREATE TABLE DanhMucDoiTuongTuyenSinh (
    MaDoiTuong NVARCHAR(30) PRIMARY KEY,
    TenDoiTuong NVARCHAR(100) NOT NULL,
    ThuTu INT NOT NULL DEFAULT 0
);

-- 2. CÁN BỘ PHÒNG QUẢN LÝ HỌC VIÊN (KHÔNG THUỘC BIÊN CHẾ TRUNG ĐỘI)
IF OBJECT_ID(N'dbo.CanBoPQLHV', N'U') IS NULL
CREATE TABLE CanBoPQLHV (
    MaCanBo NVARCHAR(20) PRIMARY KEY,
    HoVaTen NVARCHAR(100) NOT NULL,
    CapBac NVARCHAR(40) NOT NULL,
    LoaiCanBo NVARCHAR(30) NOT NULL, -- 'GVCN' hoặc 'LanhDaoPQLHV'
    ChucVuCongTac NVARCHAR(120) NOT NULL,
    DonVi NVARCHAR(120) NOT NULL DEFAULT N'Phòng Quản lý học viên',
    SoDienThoai NVARCHAR(20) NOT NULL DEFAULT ''
);

-- 3. TRUNG ĐỘI & TIỂU ĐỘI
IF OBJECT_ID(N'dbo.TrungDoi', N'U') IS NULL
CREATE TABLE TrungDoi (
    MaTrungDoi NVARCHAR(20) PRIMARY KEY,
    TenKhoaHoc NVARCHAR(50) NOT NULL,
    CacNamHoc NVARCHAR(300) NOT NULL,
    MaGVCN NVARCHAR(20) NULL REFERENCES CanBoPQLHV(MaCanBo)
);

IF OBJECT_ID(N'dbo.TieuDoi', N'U') IS NULL
CREATE TABLE TieuDoi (
    MaTieuDoi INT NOT NULL,
    MaTrungDoi NVARCHAR(20) NOT NULL REFERENCES TrungDoi(MaTrungDoi),
    ThuTu INT NOT NULL DEFAULT 1,
    CONSTRAINT PK_TieuDoi PRIMARY KEY (MaTrungDoi, MaTieuDoi)
);

-- Cập nhật CSDL hiện có bằng cách xóa các cột tên đơn vị đã bỏ.
IF COL_LENGTH(N'dbo.TrungDoi', N'TenTrungDoi') IS NOT NULL
    ALTER TABLE dbo.TrungDoi DROP COLUMN TenTrungDoi;
IF COL_LENGTH(N'dbo.TieuDoi', N'TenTieuDoi') IS NOT NULL
    ALTER TABLE dbo.TieuDoi DROP COLUMN TenTieuDoi;

-- 4. HỒ SƠ HỌC VIÊN, GIA ĐÌNH, QUÂN TRANG
IF OBJECT_ID(N'dbo.HocVien', N'U') IS NULL
CREATE TABLE HocVien (
    MaHocVien NVARCHAR(20) PRIMARY KEY,
    HoVaTen NVARCHAR(100) NOT NULL,
    NgaySinh DATE NOT NULL,
    GioiTinh NVARCHAR(10) NOT NULL,
    DanToc NVARCHAR(40) NOT NULL,
    QueQuan NVARCHAR(200) NOT NULL,
    DiaChiThuongTru NVARCHAR(250) NOT NULL,
    SoCCCD NVARCHAR(20) NOT NULL,
    SoDienThoai NVARCHAR(20) NOT NULL,
    MaTieuDoi INT NOT NULL,
    MaTrungDoi NVARCHAR(20) NOT NULL REFERENCES TrungDoi(MaTrungDoi),
    MaChucVu NVARCHAR(20) NULL REFERENCES DanhMucChucVu(MaChucVu),
    NgayVaoDangDuBi DATE NULL,
    NgayVaoDangChinhThuc DATE NULL,
    DiaPhuongTuyenSinh NVARCHAR(120) NOT NULL,
    MaDoiTuongTuyenSinh NVARCHAR(30) NOT NULL REFERENCES DanhMucDoiTuongTuyenSinh(MaDoiTuong),
    NgayVaoNganh DATE NOT NULL,
    HeSoLuong DECIMAL(5,2) NOT NULL DEFAULT 0.40,
    CONSTRAINT FK_HocVien_TieuDoi FOREIGN KEY (MaTrungDoi, MaTieuDoi)
        REFERENCES TieuDoi(MaTrungDoi, MaTieuDoi)
);

IF OBJECT_ID(N'dbo.GiaDinhHocVien', N'U') IS NULL
CREATE TABLE GiaDinhHocVien (
    MaGiaDinh INT IDENTITY(1,1) PRIMARY KEY,
    MaHocVien NVARCHAR(20) NOT NULL REFERENCES HocVien(MaHocVien) ON DELETE CASCADE,
    HoVaTen NVARCHAR(100) NOT NULL,
    MaQuanHe NVARCHAR(20) NOT NULL REFERENCES DanhMucQuanHeGiaDinh(MaQuanHe),
    NamSinh INT NOT NULL,
    NgheNghiep NVARCHAR(120) NOT NULL DEFAULT '',
    DonViCongTac NVARCHAR(180) NOT NULL DEFAULT '',
    ChucVu NVARCHAR(100) NOT NULL DEFAULT ''
);

IF OBJECT_ID(N'dbo.QuanTrangHocVien', N'U') IS NULL
CREATE TABLE QuanTrangHocVien (
    MaHocVien NVARCHAR(20) PRIMARY KEY REFERENCES HocVien(MaHocVien) ON DELETE CASCADE,
    CoQuanAo NVARCHAR(30) NOT NULL DEFAULT N'Số 4',
    CoGiay NVARCHAR(20) NOT NULL DEFAULT N'41',
    CoMu NVARCHAR(20) NOT NULL DEFAULT N'57'
);

-- 5. TÀI KHOẢN & PHÂN QUYỀN
IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NULL
CREATE TABLE TaiKhoan (
    MaTaiKhoan INT IDENTITY(1,1) PRIMARY KEY,
    TenDangNhap NVARCHAR(50) NOT NULL UNIQUE,
    MatKhauBam NVARCHAR(350) NOT NULL,
    CapQuyen NVARCHAR(30) NOT NULL, -- 'Admin', 'LanhDaoPQLHV', 'GVCN', 'HocVien'
    Email NVARCHAR(150) NULL,
    HoTenHienThi NVARCHAR(100) NULL,
    MaHocVien NVARCHAR(20) NULL REFERENCES HocVien(MaHocVien),
    MaCanBo NVARCHAR(20) NULL REFERENCES CanBoPQLHV(MaCanBo),
    NgayTao DATETIME NOT NULL DEFAULT GETDATE()
);
GO
IF COL_LENGTH(N'dbo.TaiKhoan', N'Email') IS NULL
    ALTER TABLE dbo.TaiKhoan ADD Email NVARCHAR(150) NULL;
GO

-- 6. MÔN HỌC, LỊCH THI THEO LỚP & ĐIỂM HỌC TẬP
IF OBJECT_ID(N'dbo.MonHoc', N'U') IS NULL
CREATE TABLE MonHoc (
    MaMonHoc NVARCHAR(20) PRIMARY KEY,
    TenMonHoc NVARCHAR(150) NOT NULL,
    SoTinChi INT NOT NULL,
    CoDiemTH BIT NOT NULL DEFAULT 0
);

IF OBJECT_ID(N'dbo.LopHocPhanTrungDoi', N'U') IS NULL
CREATE TABLE LopHocPhanTrungDoi (
    MaLopHocPhan INT IDENTITY(1,1) PRIMARY KEY,
    MaMonHoc NVARCHAR(20) NOT NULL REFERENCES MonHoc(MaMonHoc),
    MaTrungDoi NVARCHAR(20) NOT NULL REFERENCES TrungDoi(MaTrungDoi),
    NamHoc NVARCHAR(30) NOT NULL,
    HocKy INT NOT NULL,
    HinhThucThiCuoiHocPhan NVARCHAR(80) NOT NULL,
    NgayThiCuoiHocPhan DATE NULL
);

IF OBJECT_ID(N'dbo.DiemHocTap', N'U') IS NULL
CREATE TABLE DiemHocTap (
    MaDiem INT IDENTITY(1,1) PRIMARY KEY,
    MaLopHocPhan INT NOT NULL REFERENCES LopHocPhanTrungDoi(MaLopHocPhan) ON DELETE CASCADE,
    MaHocVien NVARCHAR(20) NOT NULL REFERENCES HocVien(MaHocVien) ON DELETE CASCADE,
    DiemKTTX DECIMAL(4,1) NULL,
    DiemTH DECIMAL(4,1) NULL,
    DiemGHP DECIMAL(4,1) NULL,
    DiemCP DECIMAL(4,1) NULL,
    CONSTRAINT UQ_DiemHocTap UNIQUE(MaLopHocPhan, MaHocVien)
);

-- 7. ĐIỂM RÈN LUYỆN HÀNG THÁNG (AT/AP -> BT/BP -> GVCN)
IF OBJECT_ID(N'dbo.DiemRenLuyenThang', N'U') IS NULL
CREATE TABLE DiemRenLuyenThang (
    MaDRL INT IDENTITY(1,1) PRIMARY KEY,
    MaHocVien NVARCHAR(20) NOT NULL REFERENCES HocVien(MaHocVien) ON DELETE CASCADE,
    NamHoc NVARCHAR(30) NOT NULL,
    HocKy INT NOT NULL,
    Thang INT NOT NULL,
    Nam INT NOT NULL,
    DiemTieuDoiDeXuat DECIMAL(4,2) NULL,
    NhanXetTieuDoi NVARCHAR(250) NOT NULL DEFAULT '',
    DiemTrungDoiXet DECIMAL(4,2) NULL,
    NhanXetTrungDoi NVARCHAR(250) NOT NULL DEFAULT '',
    DiemGVCNXacNhan DECIMAL(4,2) NULL,
    NhanXetGVCN NVARCHAR(250) NOT NULL DEFAULT '',
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'ChoTrungDoiXet',
    NguoiCapNhat NVARCHAR(80) NOT NULL DEFAULT '',
    NgayCapNhat DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT UQ_DRL_Thang UNIQUE(MaHocVien, NamHoc, HocKy, Thang)
);

-- 8. KHEN THƯỞNG & KỶ LUẬT
IF OBJECT_ID(N'dbo.KhenThuongKyLuat', N'U') IS NULL
CREATE TABLE KhenThuongKyLuat (
    MaHoSo INT IDENTITY(1,1) PRIMARY KEY,
    MaHocVien NVARCHAR(20) NOT NULL REFERENCES HocVien(MaHocVien) ON DELETE CASCADE,
    LoaiHoSo NVARCHAR(20) NOT NULL, -- 'KhenThuong' hoặc 'KyLuat'
    HinhThuc NVARCHAR(120) NOT NULL,
    SoQuyetDinh NVARCHAR(50) NOT NULL,
    NgayQuyetDinh DATE NOT NULL,
    CapQuyetDinh NVARCHAR(120) NOT NULL,
    NoiDung NVARCHAR(400) NOT NULL
);

-- 9. ĐĂNG KÝ NGHỈ TRANH THỦ TRONG NGÀY & THÔNG BÁO
IF OBJECT_ID(N'dbo.NghiTranhThu', N'U') IS NULL
CREATE TABLE NghiTranhThu (
    MaNghiTranhThu NVARCHAR(30) PRIMARY KEY,
    MaHocVien NVARCHAR(20) NOT NULL REFERENCES HocVien(MaHocVien) ON DELETE CASCADE,
    NgayNghi DATE NOT NULL,
    TuGio TIME NOT NULL,
    DenGio TIME NOT NULL,
    LyDo NVARCHAR(300) NOT NULL,
    DiaDiemNghi NVARCHAR(250) NOT NULL,
    SoDienThoaiLienHe NVARCHAR(20) NOT NULL,
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'ChoGVCNDuyet',
    NguoiGiaiQuyetGVCN NVARCHAR(100) NULL,
    YKienGVCN NVARCHAR(250) NOT NULL DEFAULT '',
    ThoiGianGVCN DATETIME NULL,
    NguoiGiaiQuyetPQLHV NVARCHAR(100) NULL,
    YKienPQLHV NVARCHAR(250) NOT NULL DEFAULT '',
    ThoiGianPQLHV DATETIME NULL,
    ThoiGianDangKy DATETIME NOT NULL DEFAULT GETDATE()
);

IF OBJECT_ID(N'dbo.ThongBaoHeThong', N'U') IS NULL
CREATE TABLE ThongBaoHeThong (
    MaThongBao INT IDENTITY(1,1) PRIMARY KEY,
    TieuDe NVARCHAR(160) NOT NULL,
    NoiDung NVARCHAR(400) NOT NULL,
    LoaiThongBao NVARCHAR(40) NOT NULL,
    MaThamChieu NVARCHAR(40) NULL,
    DuongDan NVARCHAR(120) NULL,
    CapQuyenNhan NVARCHAR(30) NULL,
    MaTrungDoiNhan NVARCHAR(20) NULL,
    MaNguoiNhan NVARCHAR(40) NULL,
    DaDoc BIT NOT NULL DEFAULT 0,
    ThoiGianTao DATETIME NOT NULL DEFAULT GETDATE()
);

-- 10. TRỰC, NGHỈ CUỐI TUẦN / LỄ / TẾT (5 CẤP)
IF OBJECT_ID(N'dbo.DotTrucNghi', N'U') IS NULL
CREATE TABLE DotTrucNghi (
    MaDot INT IDENTITY(1,1) PRIMARY KEY,
    TenDot NVARCHAR(160) NOT NULL,
    LoaiDot NVARCHAR(40) NOT NULL,
    ThoiGianBatDau DATETIME NOT NULL,
    ThoiGianKetThuc DATETIME NOT NULL,
    GhiChu NVARCHAR(300) NOT NULL DEFAULT '',
    NguoiTao NVARCHAR(100) NOT NULL DEFAULT '',
    TrangThai NVARCHAR(30) NOT NULL DEFAULT N'DangTrienKhai'
);

IF OBJECT_ID(N'dbo.ChiTieuTrucTrungDoi', N'U') IS NULL
CREATE TABLE ChiTieuTrucTrungDoi (
    MaChiTieuTrungDoi INT IDENTITY(1,1) PRIMARY KEY,
    MaDot INT NOT NULL REFERENCES DotTrucNghi(MaDot) ON DELETE CASCADE,
    MaTrungDoi NVARCHAR(20) NOT NULL REFERENCES TrungDoi(MaTrungDoi),
    SoLuongTruc INT NOT NULL,
    NguoiGiao NVARCHAR(100) NOT NULL DEFAULT '',
    GhiChu NVARCHAR(200) NOT NULL DEFAULT '',
    CONSTRAINT UQ_ChiTieuTD UNIQUE(MaDot, MaTrungDoi)
);

IF OBJECT_ID(N'dbo.ChiTieuTrucTieuDoi', N'U') IS NULL
CREATE TABLE ChiTieuTrucTieuDoi (
    MaChiTieuTieuDoi INT IDENTITY(1,1) PRIMARY KEY,
    MaDot INT NOT NULL REFERENCES DotTrucNghi(MaDot) ON DELETE CASCADE,
    MaTrungDoi NVARCHAR(20) NOT NULL REFERENCES TrungDoi(MaTrungDoi),
    MaTieuDoi INT NOT NULL,
    SoLuongTrucGiao INT NOT NULL,
    NguoiGiao NVARCHAR(100) NOT NULL DEFAULT '',
    CONSTRAINT UQ_ChiTieuTieuDoi UNIQUE(MaDot, MaTrungDoi, MaTieuDoi),
    CONSTRAINT FK_ChiTieuTrucTieuDoi_TieuDoi FOREIGN KEY (MaTrungDoi, MaTieuDoi)
        REFERENCES TieuDoi(MaTrungDoi, MaTieuDoi)
);

IF OBJECT_ID(N'dbo.PhanCongTrucNghiHocVien', N'U') IS NULL
CREATE TABLE PhanCongTrucNghiHocVien (
    MaPhanCong INT IDENTITY(1,1) PRIMARY KEY,
    MaDot INT NOT NULL REFERENCES DotTrucNghi(MaDot) ON DELETE CASCADE,
    MaHocVien NVARCHAR(20) NOT NULL REFERENCES HocVien(MaHocVien) ON DELETE CASCADE,
    NhiemVu NVARCHAR(20) NOT NULL, -- 'Truc' hoặc 'DuocNghi'
    NguoiLapDanhSach NVARCHAR(100) NOT NULL DEFAULT '',
    NoiDangKyNghi NVARCHAR(150) NOT NULL DEFAULT '',
    DiaChiNghiChiTiet NVARCHAR(250) NOT NULL DEFAULT '',
    SoDienThoaiLienHe NVARCHAR(20) NOT NULL DEFAULT '',
    NguoiThanLienHe NVARCHAR(120) NOT NULL DEFAULT '',
    ThoiGianKeKhai DATETIME NULL,
    CONSTRAINT UQ_PhanCongDotHV UNIQUE(MaDot, MaHocVien)
);

-- 11. ĐIỂM DANH QUÂN SỐ HÀNG NGÀY / ĐỘT XUẤT
IF OBJECT_ID(N'dbo.PhienDiemDanh', N'U') IS NULL
CREATE TABLE PhienDiemDanh (
    MaPhien INT IDENTITY(1,1) PRIMARY KEY,
    MaTrungDoi NVARCHAR(20) NOT NULL REFERENCES TrungDoi(MaTrungDoi),
    ThoiGianDiemDanh DATETIME NOT NULL,
    LoaiDiemDanh NVARCHAR(30) NOT NULL, -- 'TheoGio' hoặc 'DotXuat'
    TenCaDiemDanh NVARCHAR(120) NOT NULL,
    MaDotTrucNghi INT NULL REFERENCES DotTrucNghi(MaDot),
    NguoiThucHien NVARCHAR(100) NOT NULL DEFAULT '',
    GhiChu NVARCHAR(250) NOT NULL DEFAULT ''
);

IF OBJECT_ID(N'dbo.ChiTietDiemDanh', N'U') IS NULL
CREATE TABLE ChiTietDiemDanh (
    MaChiTiet INT IDENTITY(1,1) PRIMARY KEY,
    MaPhien INT NOT NULL REFERENCES PhienDiemDanh(MaPhien) ON DELETE CASCADE,
    MaHocVien NVARCHAR(20) NOT NULL REFERENCES HocVien(MaHocVien),
    TrangThai NVARCHAR(30) NOT NULL, -- 'CoMat', 'NghiCoPhep', 'VangKhongPhep', 'CongTacBenhXa'
    MaNghiTranhThu NVARCHAR(30) NULL REFERENCES NghiTranhThu(MaNghiTranhThu),
    GhiChu NVARCHAR(200) NOT NULL DEFAULT '',
    CONSTRAINT UQ_ChiTietDiemDanh UNIQUE(MaPhien, MaHocVien)
);
-- Migrate existing string codes (for example B9D56-A1) to a number scoped to the platoon.
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.TieuDoi') AND name = N'MaTieuDoi'
      AND system_type_id IN (231, 239)
)
BEGIN
BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @fkTable nvarchar(256), @fkName sysname, @sql nvarchar(max);
    DECLARE fk_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(parent_object_id)),
               QUOTENAME(name)
        FROM sys.foreign_keys
        WHERE referenced_object_id = OBJECT_ID(N'dbo.TieuDoi');
    OPEN fk_cursor;
    FETCH NEXT FROM fk_cursor INTO @fkTable, @fkName;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @sql = N'ALTER TABLE ' + @fkTable + N' DROP CONSTRAINT ' + @fkName;
        EXEC sp_executesql @sql;
        FETCH NEXT FROM fk_cursor INTO @fkTable, @fkName;
    END;
    CLOSE fk_cursor;
    DEALLOCATE fk_cursor;

    IF OBJECT_ID(N'dbo.UQ_ChiTieuTieuDoi', N'UQ') IS NOT NULL
        ALTER TABLE dbo.ChiTieuTrucTieuDoi DROP CONSTRAINT UQ_ChiTieuTieuDoi;

    SELECT @fkName = QUOTENAME(name)
    FROM sys.key_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.TieuDoi') AND type = N'PK';
    IF @fkName IS NOT NULL
    BEGIN
        SET @sql = N'ALTER TABLE dbo.TieuDoi DROP CONSTRAINT ' + @fkName;
        EXEC sp_executesql @sql;
    END;

    CREATE TABLE #MaTieuDoiMoi (
        MaTrungDoi NVARCHAR(20) NOT NULL,
        MaTieuDoiCu NVARCHAR(25) NOT NULL,
        MaTieuDoi INT NOT NULL,
        PRIMARY KEY (MaTrungDoi, MaTieuDoiCu)
    );

    ;WITH MaTieuDoiDanhSo AS (
        SELECT MaTrungDoi, MaTieuDoi,
               COALESCE(
                   TRY_CONVERT(INT, CASE WHEN CHARINDEX(N'A-', REVERSE(MaTieuDoi)) > 0
                       THEN RIGHT(MaTieuDoi, CHARINDEX(N'A-', REVERSE(MaTieuDoi)) - 1) END),
                   ROW_NUMBER() OVER (PARTITION BY MaTrungDoi ORDER BY ThuTu, MaTieuDoi)
               ) AS MaMoi
        FROM dbo.TieuDoi
    )
    INSERT INTO #MaTieuDoiMoi (MaTrungDoi, MaTieuDoiCu, MaTieuDoi)
    SELECT MaTrungDoi, MaTieuDoi, MaMoi FROM MaTieuDoiDanhSo;

    UPDATE td SET MaTieuDoi = CONVERT(NVARCHAR(25), m.MaTieuDoi)
    FROM dbo.TieuDoi td
    INNER JOIN #MaTieuDoiMoi m ON m.MaTrungDoi = td.MaTrungDoi AND m.MaTieuDoiCu = td.MaTieuDoi;

    UPDATE hv SET MaTieuDoi = CONVERT(NVARCHAR(25), m.MaTieuDoi)
    FROM dbo.HocVien hv
    INNER JOIN #MaTieuDoiMoi m ON m.MaTrungDoi = hv.MaTrungDoi AND m.MaTieuDoiCu = hv.MaTieuDoi;

    UPDATE ct SET MaTieuDoi = CONVERT(NVARCHAR(25), m.MaTieuDoi)
    FROM dbo.ChiTieuTrucTieuDoi ct
    INNER JOIN #MaTieuDoiMoi m ON m.MaTrungDoi = ct.MaTrungDoi AND m.MaTieuDoiCu = ct.MaTieuDoi;

    IF EXISTS (SELECT 1 FROM dbo.HocVien hv WHERE NOT EXISTS (
            SELECT 1 FROM #MaTieuDoiMoi m WHERE m.MaTrungDoi = hv.MaTrungDoi AND m.MaTieuDoi = TRY_CONVERT(INT, hv.MaTieuDoi)))
       OR EXISTS (SELECT 1 FROM dbo.ChiTieuTrucTieuDoi ct WHERE NOT EXISTS (
            SELECT 1 FROM #MaTieuDoiMoi m WHERE m.MaTrungDoi = ct.MaTrungDoi AND m.MaTieuDoi = TRY_CONVERT(INT, ct.MaTieuDoi)))
        THROW 51000, 'Could not map an existing platoon code to its numeric value.', 1;

    ALTER TABLE dbo.TieuDoi ALTER COLUMN MaTieuDoi INT NOT NULL;
    ALTER TABLE dbo.HocVien ALTER COLUMN MaTieuDoi INT NOT NULL;
    ALTER TABLE dbo.ChiTieuTrucTieuDoi ALTER COLUMN MaTieuDoi INT NOT NULL;
    ALTER TABLE dbo.TieuDoi ADD CONSTRAINT PK_TieuDoi PRIMARY KEY (MaTrungDoi, MaTieuDoi);
    ALTER TABLE dbo.HocVien ADD CONSTRAINT FK_HocVien_TieuDoi FOREIGN KEY (MaTrungDoi, MaTieuDoi)
        REFERENCES dbo.TieuDoi(MaTrungDoi, MaTieuDoi);
    ALTER TABLE dbo.ChiTieuTrucTieuDoi ADD CONSTRAINT UQ_ChiTieuTieuDoi UNIQUE (MaDot, MaTrungDoi, MaTieuDoi);
    ALTER TABLE dbo.ChiTieuTrucTieuDoi ADD CONSTRAINT FK_ChiTieuTrucTieuDoi_TieuDoi
        FOREIGN KEY (MaTrungDoi, MaTieuDoi) REFERENCES dbo.TieuDoi(MaTrungDoi, MaTieuDoi);
    DROP TABLE #MaTieuDoiMoi;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF CURSOR_STATUS('local', 'fk_cursor') >= 0
        CLOSE fk_cursor;
    IF CURSOR_STATUS('local', 'fk_cursor') > -3
        DEALLOCATE fk_cursor;
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
END;
GO
