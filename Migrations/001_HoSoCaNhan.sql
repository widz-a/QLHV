SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @khoa int;
EXEC @khoa = sys.sp_getapplock @Resource = N'SchoolDashboard.HoSoCaNhan.001',
    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
IF @khoa < 0 THROW 51000, N'Không khóa được migration hồ sơ cá nhân.', 1;

IF OBJECT_ID(N'dbo.HoSoCaNhan', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HoSoCaNhan (
        MaTaiKhoan int NOT NULL PRIMARY KEY
            REFERENCES dbo.TaiKhoan(MaTaiKhoan) ON DELETE CASCADE,
        AnhDaiDien varchar(37) NULL,
        NgaySinh date NULL,
        GioiTinh nvarchar(10) NULL,
        DanToc nvarchar(40) NULL,
        QueQuan nvarchar(200) NULL,
        ThuongTru nvarchar(250) NULL,
        DienThoai nvarchar(10) NULL,
        TamTru nvarchar(250) NULL,
        LienHeTen nvarchar(100) NULL,
        LienHeQuanHe nvarchar(20) NULL REFERENCES dbo.DanhMucQuanHeGiaDinh(MaQuanHe),
        LienHeDienThoai nvarchar(10) NULL,
        LienHeDiaChi nvarchar(250) NULL,
        CapNhatLuc datetime2 NULL
    );
END;
COMMIT;
