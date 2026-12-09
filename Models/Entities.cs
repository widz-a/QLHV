using System.Text.Json.Serialization;

namespace SchoolDashboard.Models;

public static class FormatMaTieuDoi
{
    public static string DinhDang(int maTieuDoi, string? maTrungDoi) => $"A{maTieuDoi}-{maTrungDoi}";
}

public class CauHinhTruong
{
    public string TenTruong { get; set; } = "HỌC VIỆN KỸ THUẬT VÀ CÔNG NGHỆ AN NINH";
    public string TenPhongQuanLy { get; set; } = "PHÒNG QUẢN LÝ HỌC VIÊN";
    public string TenHeThong { get; set; } = "Hệ thống Quản lý Học viên";
    public string NamHocHienTai { get; set; } = "2025 - 2026";
    public int HocKyHienTai { get; set; } = 2;
    public string AnhNenDangNhap { get; set; } = "/Images/truong.jpg";
    public string LogoTruong { get; set; } = "/Images/logo.png";
}

public static class CapQuyenHangSo
{
    public const string Admin = "Admin";
    public const string LanhDaoPQLHV = "LanhDaoPQLHV";
    public const string GVCN = "GVCN";
    public const string HocVien = "HocVien";

    public static string TenHienThi(string? capQuyen) => capQuyen switch
    {
        Admin => "Quản trị hệ thống (Admin)",
        LanhDaoPQLHV => "Lãnh đạo Phòng QLHV",
        GVCN => "Giáo viên chủ nhiệm (GVCN)",
        HocVien => "Học viên",
        _ => "Chưa phân quyền"
    };

    public static bool LaCanBoGiaoVien(string? capQuyen) =>
        capQuyen is LanhDaoPQLHV or GVCN;

    public static bool LaCanBoHoacAdmin(string? capQuyen) =>
        capQuyen is Admin or LanhDaoPQLHV or GVCN;
}

public class ThongTinPhienDangNhap
{
    public string TenDangNhap { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public string CapQuyen { get; set; } = "";
    public string? MaHocVien { get; set; }
    public string? MaCanBo { get; set; }
    public string? MaTrungDoi { get; set; }
    public int? MaTieuDoi { get; set; }
    public string? MaChucVuHocVien { get; set; }
    public string? Email { get; set; }

    public bool LaAdmin => CapQuyen == CapQuyenHangSo.Admin;
    public bool LaLanhDaoPQLHV => CapQuyen == CapQuyenHangSo.LanhDaoPQLHV;
    public bool LaGVCN => CapQuyen == CapQuyenHangSo.GVCN;
    public bool LaHocVien => CapQuyen == CapQuyenHangSo.HocVien;
    public bool LaCanBoHoacAdmin => CapQuyenHangSo.LaCanBoHoacAdmin(CapQuyen);
    public bool LaAT_AP => LaHocVien && (MaChucVuHocVien is "AT" or "AP");
    public bool LaBT_BP => LaHocVien && (MaChucVuHocVien is "BT" or "BP");
}

// ==================== BẢNG DANH MỤC (ADMIN QUẢN LÝ) ====================

public class DanhMucChucVu
{
    public string MaChucVu { get; set; } = "";
    public string TenChucVu { get; set; } = "";
    public string NhomChucVu { get; set; } = "Tiểu đội / Chi bộ";
    public int ThuTu { get; set; }
}

public class DanhMucQuanHeGiaDinh
{
    public string MaQuanHe { get; set; } = "";
    public string TenQuanHe { get; set; } = "";
    public int ThuTu { get; set; }
}

public class DanhMucDoiTuongTuyenSinh
{
    public string MaDoiTuong { get; set; } = "";
    public string TenDoiTuong { get; set; } = "";
    public int ThuTu { get; set; }
}

// ==================== ĐƠN VỊ & CÁN BỘ PHÒNG QLHV ====================

public class CanBoPQLHV
{
    public string MaCanBo { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public string CapBac { get; set; } = "";
    public string LoaiCanBo { get; set; } = CapQuyenHangSo.GVCN; // GVCN hoặc LanhDaoPQLHV
    public string ChucVuCongTac { get; set; } = "";
    public string DonVi { get; set; } = "Phòng Quản lý học viên";
    public string SoDienThoai { get; set; } = "";
    public string? TenDangNhap { get; set; }
    public string? EmailTaiKhoan { get; set; }
    public string MaCacTrungDoiChuNhiem { get; set; } = "";
}

public class TrungDoi
{
    public string MaTrungDoi { get; set; } = "";
    public string TenKhoaHoc { get; set; } = "";
    public string CacNamHoc { get; set; } = ""; // VD: "2024 - 2025; 2025 - 2026; 2026 - 2027; 2027 - 2028"
    public string? MaGVCN { get; set; }
    public string? TenGVCN { get; set; }
    public int TongQuanSo { get; set; }
    public int SoTieuDoi { get; set; }

    public List<string> TachDanhSachNamHoc() =>
        CacNamHoc.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                 .ToList();
}

public class TieuDoi
{
    public int MaTieuDoi { get; set; } = 1;
    public string MaTrungDoi { get; set; } = "";
    public int ThuTu { get; set; }
    public int QuanSo { get; set; }
    [JsonIgnore]
    public string MaHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    [JsonIgnore]
    public string MaTieuDoiHienThi => MaHienThi;
}

// ==================== HỒ SƠ HỌC VIÊN, GIA ĐÌNH, QUÂN TRANG ====================

public class HocVien
{
    public string MaHocVien { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public DateTime NgaySinh { get; set; } = new(2005, 1, 1);
    public string GioiTinh { get; set; } = "Nam";
    public string DanToc { get; set; } = "Kinh";
    public string QueQuan { get; set; } = "";
    public string DiaChiThuongTru { get; set; } = "";
    public string SoCCCD { get; set; } = "";
    public string SoDienThoai { get; set; } = "";
    public int MaTieuDoi { get; set; } = 1;
    public string MaTrungDoi { get; set; } = "";
    [JsonIgnore]
    public string MaTieuDoiHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    public string TenKhoaHoc { get; set; } = "";
    public string? MaChucVu { get; set; }
    public string? TenChucVu { get; set; }
    public DateTime? NgayVaoDangDuBi { get; set; }
    public DateTime? NgayVaoDangChinhThuc { get; set; }
    public string DiaPhuongTuyenSinh { get; set; } = "";
    public string MaDoiTuongTuyenSinh { get; set; } = "HSPT";
    public string TenDoiTuongTuyenSinh { get; set; } = "";
    public DateTime NgayVaoNganh { get; set; } = new(2024, 9, 5);
    public decimal HeSoLuong { get; set; } = 0.40m;
    public string? TenDangNhap { get; set; }
    public string? EmailTaiKhoan { get; set; }

    public QuanTrangHocVien QuanTrang { get; set; } = new();
    public List<GiaDinhHocVien> ThanhVienGiaDinh { get; set; } = [];
}

public class GiaDinhHocVien
{
    public int MaGiaDinh { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public string MaQuanHe { get; set; } = "BO";
    public string TenQuanHe { get; set; } = "";
    public int NamSinh { get; set; } = 1975;
    public string NgheNghiep { get; set; } = "";
    public string DonViCongTac { get; set; } = "";
    public string ChucVu { get; set; } = "";
}

public class QuanTrangHocVien
{
    public string MaHocVien { get; set; } = "";
    public string CoQuanAo { get; set; } = "Số 4";
    public string CoGiay { get; set; } = "41";
    public string CoMu { get; set; } = "57";
}

// ==================== TÀI KHOẢN ====================

public class TaiKhoan
{
    public int MaTaiKhoan { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string MatKhauBam { get; set; } = "";
    public string CapQuyen { get; set; } = CapQuyenHangSo.HocVien;
    public string? Email { get; set; }
    public string? MaHocVien { get; set; }
    public string? MaCanBo { get; set; }
    public DateTime NgayTao { get; set; }
}

public class YeuCauDangNhap
{
    public string TenDangNhap { get; set; } = "";
    public string MatKhau { get; set; } = "";
}

public class YeuCauKhoiTaoAdmin
{
    public string TenDangNhap { get; set; } = "admin";
    public string HoVaTenHienThi { get; set; } = "Quản trị viên Hệ thống";
    public string Email { get; set; } = "";
    public string MatKhau { get; set; } = "";
    public string XacNhanMatKhau { get; set; } = "";
}

public class YeuCauCapTaiKhoan
{
    public string LoaiDoiTuong { get; set; } = "HocVien"; // HocVien hoặc CanBo
    public string MaDoiTuong { get; set; } = "";
    public string TenDangNhap { get; set; } = "";
    public string? Email { get; set; }
    public string MatKhauMoi { get; set; } = "";
}

public class YeuCauGuiOtpQuenMatKhau
{
    public string TenDangNhap { get; set; } = "";
    public string Email { get; set; } = "";
}

public class YeuCauXacMinhOtp
{
    public string TenDangNhap { get; set; } = "";
    public string Email { get; set; } = "";
    public string MaOtp { get; set; } = "";
}

public class YeuCauDatLaiMatKhauOtp
{
    public string TenDangNhap { get; set; } = "";
    public string Email { get; set; } = "";
    public string MaOtp { get; set; } = "";
    public string MatKhauMoi { get; set; } = "";
    public string XacNhanMatKhau { get; set; } = "";
}

public class YeuCauCapNhatTaiKhoanCaNhan
{
    public string Email { get; set; } = "";
    public string? MatKhauHienTai { get; set; }
    public string? MatKhauMoi { get; set; }
    public string? XacNhanMatKhau { get; set; }
}

// ==================== ĐIỂM HỌC TẬP ====================

public class MonHoc
{
    public string MaMonHoc { get; set; } = "";
    public string TenMonHoc { get; set; } = "";
    public int SoTinChi { get; set; } = 3;
    public bool CoDiemTH { get; set; }
}

public class LopHocPhanTrungDoi
{
    public int MaLopHocPhan { get; set; }
    public string MaMonHoc { get; set; } = "";
    public string TenMonHoc { get; set; } = "";
    public int SoTinChi { get; set; }
    public bool CoDiemTH { get; set; }
    public string MaTrungDoi { get; set; } = "";
    public string NamHoc { get; set; } = "";
    public int HocKy { get; set; } = 1;
    public string HinhThucThiCuoiHocPhan { get; set; } = "Tự luận";
    public DateTime? NgayThiCuoiHocPhan { get; set; }
}

public class DiemHocTap
{
    public int MaDiem { get; set; }
    public int MaLopHocPhan { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public string MaTrungDoi { get; set; } = "";
    public int MaTieuDoi { get; set; }
    [JsonIgnore]
    public string MaTieuDoiHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    public string MaMonHoc { get; set; } = "";
    public string TenMonHoc { get; set; } = "";
    public int SoTinChi { get; set; }
    public bool CoDiemTH { get; set; }
    public string NamHoc { get; set; } = "";
    public int HocKy { get; set; }
    public string HinhThucThiCuoiHocPhan { get; set; } = "";
    public DateTime? NgayThiCuoiHocPhan { get; set; }

    public decimal? DiemKTTX { get; set; }
    public decimal? DiemTH { get; set; }
    public decimal? DiemGHP { get; set; }
    public decimal? DiemCP { get; set; }

    public decimal? DiemBP { get; set; }
    public decimal? DiemHP { get; set; }
}

// ==================== ĐIỂM RÈN LUYỆN ====================

public class DiemRenLuyenThang
{
    public int MaDRL { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public string MaTrungDoi { get; set; } = "";
    public int MaTieuDoi { get; set; }
    [JsonIgnore]
    public string MaTieuDoiHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    public string? MaChucVu { get; set; }
    public string NamHoc { get; set; } = "";
    public int HocKy { get; set; } = 1;
    public int Thang { get; set; }
    public int Nam { get; set; }

    public decimal? DiemTieuDoiDeXuat { get; set; }
    public string NhanXetTieuDoi { get; set; } = "";
    public decimal? DiemTrungDoiXet { get; set; }
    public string NhanXetTrungDoi { get; set; } = "";
    public decimal? DiemGVCNXacNhan { get; set; }
    public string NhanXetGVCN { get; set; } = "";

    // ChoTrungDoiXet -> ChoGVCNXacNhan -> DaXacNhan
    public string TrangThai { get; set; } = "ChoTrungDoiXet";
    public string NguoiCapNhat { get; set; } = "";
    public DateTime NgayCapNhat { get; set; } = DateTime.Now;

    public decimal? DiemHieuLuc => DiemGVCNXacNhan ?? DiemTrungDoiXet ?? DiemTieuDoiDeXuat;
}

public class TongHopRenLuyenHocVien
{
    public string MaHocVien { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public string MaTrungDoi { get; set; } = "";
    public int MaTieuDoi { get; set; }
    [JsonIgnore]
    public string MaTieuDoiHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    public string? MaChucVu { get; set; }
    public string NamHocDangXem { get; set; } = "";

    public decimal? DiemHocKy1 { get; set; }
    public decimal? DiemHocKy2 { get; set; }
    public decimal? DiemNamHoc { get; set; }
    public string XepLoaiNamHoc { get; set; } = "Chưa đủ dữ liệu";

    public decimal? DiemToanKhoa { get; set; }
    public string XepLoaiToanKhoa { get; set; } = "Chưa đủ dữ liệu";
    public string ChiTietHeSoNam { get; set; } = "";
}

// ==================== KỶ LUẬT & KHEN THƯỞNG ====================

public class KhenThuongKyLuat
{
    public int MaHoSo { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public string MaTrungDoi { get; set; } = "";
    public int MaTieuDoi { get; set; }
    [JsonIgnore]
    public string MaTieuDoiHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    public string LoaiHoSo { get; set; } = "KhenThuong"; // KhenThuong hoặc KyLuat
    public string HinhThuc { get; set; } = "";
    public string SoQuyetDinh { get; set; } = "";
    public DateTime NgayQuyetDinh { get; set; } = DateTime.Today;
    public string CapQuyetDinh { get; set; } = "Giám đốc Học viện";
    public string NoiDung { get; set; } = "";
}

// ==================== NGHỈ TRANH THỦ & THÔNG BÁO ====================

public class NghiTranhThu
{
    public string MaNghiTranhThu { get; set; } = "";
    public string MaHocVien { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public string MaTrungDoi { get; set; } = "";
    public int MaTieuDoi { get; set; }
    [JsonIgnore]
    public string MaTieuDoiHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    public DateTime NgayNghi { get; set; } = DateTime.Today;
    public TimeSpan TuGio { get; set; } = new(7, 30, 0);
    public TimeSpan DenGio { get; set; } = new(17, 0, 0);
    public string LyDo { get; set; } = "";
    public string DiaDiemNghi { get; set; } = "";
    public string SoDienThoaiLienHe { get; set; } = "";

    // ChoGVCNDuyet -> ChoPQLHVDuyet -> DaDuyet | TuChoi
    public string TrangThai { get; set; } = "ChoGVCNDuyet";
    public string? NguoiGiaiQuyetGVCN { get; set; }
    public string YKienGVCN { get; set; } = "";
    public DateTime? ThoiGianGVCN { get; set; }

    public string? NguoiGiaiQuyetPQLHV { get; set; }
    public string YKienPQLHV { get; set; } = "";
    public DateTime? ThoiGianPQLHV { get; set; }

    public DateTime ThoiGianDangKy { get; set; } = DateTime.Now;
}

public class ThongBaoHeThong
{
    public int MaThongBao { get; set; }
    public string TieuDe { get; set; } = "";
    public string NoiDung { get; set; } = "";
    public string LoaiThongBao { get; set; } = "NghiTranhThu";
    public string? MaThamChieu { get; set; }
    public string? DuongDan { get; set; }
    public string? CapQuyenNhan { get; set; }
    public string? MaTrungDoiNhan { get; set; }
    public string? MaNguoiNhan { get; set; }
    public bool DaDoc { get; set; }
    public DateTime ThoiGianTao { get; set; } = DateTime.Now;
}

// ==================== TRỰC, NGHỈ CUỐI TUẦN / LỄ / TẾT ====================

public class DotTrucNghi
{
    public int MaDot { get; set; }
    public string TenDot { get; set; } = "";
    public string LoaiDot { get; set; } = "Cuối tuần"; // Cuối tuần | Lễ | Tết
    public DateTime ThoiGianBatDau { get; set; } = DateTime.Today.AddHours(17);
    public DateTime ThoiGianKetThuc { get; set; } = DateTime.Today.AddDays(2).AddHours(21);
    public string GhiChu { get; set; } = "";
    public string NguoiTao { get; set; } = "";
    public string TrangThai { get; set; } = "DangTrienKhai";
}

public class ChiTieuTrucTrungDoi
{
    public int MaChiTieuTrungDoi { get; set; }
    public int MaDot { get; set; }
    public string MaTrungDoi { get; set; } = "";
    public int TongQuanSoTrungDoi { get; set; }
    public int SoLuongTruc { get; set; }
    public string NguoiGiao { get; set; } = "";
    public string GhiChu { get; set; } = "";
}

public class ChiTieuTrucTieuDoi
{
    public int MaChiTieuTieuDoi { get; set; }
    public int MaDot { get; set; }
    public string MaTrungDoi { get; set; } = "";
    public int MaTieuDoi { get; set; } = 1;
    [JsonIgnore]
    public string MaTieuDoiHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    public int QuanSoTieuDoi { get; set; }
    public int SoLuongTrucGiao { get; set; }
    public int SoLuongDaLapDanhSach { get; set; }
    public string NguoiGiao { get; set; } = "";
    [JsonIgnore]
    public string MaHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
}

public class PhanCongTrucNghiHocVien
{
    public int MaPhanCong { get; set; }
    public int MaDot { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public string MaTrungDoi { get; set; } = "";
    public int MaTieuDoi { get; set; }
    [JsonIgnore]
    public string MaTieuDoiHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    public string? MaChucVu { get; set; }
    public string NhiemVu { get; set; } = "DuocNghi"; // Truc hoặc DuocNghi
    public string NguoiLapDanhSach { get; set; } = "";
    public string NoiDangKyNghi { get; set; } = "";
    public string DiaChiNghiChiTiet { get; set; } = "";
    public string SoDienThoaiLienHe { get; set; } = "";
    public string NguoiThanLienHe { get; set; } = "";
    public DateTime? ThoiGianKeKhai { get; set; }
}

// ==================== ĐIỂM DANH QUÂN SỐ ====================

public class PhienDiemDanh
{
    public int MaPhien { get; set; }
    public string MaTrungDoi { get; set; } = "";
    public DateTime ThoiGianDiemDanh { get; set; } = DateTime.Now;
    public string LoaiDiemDanh { get; set; } = "TheoGio"; // TheoGio hoặc DotXuat
    public string TenCaDiemDanh { get; set; } = "Điểm danh quân số buổi sáng";
    public int? MaDotTrucNghi { get; set; }
    public string? TenDotTrucNghi { get; set; }
    public string NguoiThucHien { get; set; } = "";
    public string GhiChu { get; set; } = "";

    public int TongDienDiemDanh { get; set; }
    public int SoCoMat { get; set; }
    public int SoNghiCoPhep { get; set; }
    public int SoVangKhongPhep { get; set; }
    public int SoCongTacBenhXa { get; set; }
}

public class ChiTietDiemDanh
{
    public int MaChiTiet { get; set; }
    public int MaPhien { get; set; }
    public string MaHocVien { get; set; } = "";
    public string HoVaTen { get; set; } = "";
    public int MaTieuDoi { get; set; }
    public string MaTrungDoi { get; set; } = "";
    [JsonIgnore]
    public string MaTieuDoiHienThi => FormatMaTieuDoi.DinhDang(MaTieuDoi, MaTrungDoi);
    public string? MaChucVu { get; set; }
    public string TrangThai { get; set; } = "CoMat"; // CoMat | NghiCoPhep | VangKhongPhep | CongTacBenhXa
    public string? MaNghiTranhThu { get; set; }
    public string GhiChu { get; set; } = "";
}

// ==================== TỔNG QUAN DASHBOARD ====================

public class ThongKeTongQuan
{
    public int TongHocVien { get; set; }
    public int TongTrungDoi { get; set; }
    public int TongCanBoPQLHV { get; set; }
    public int DonNghiTranhThuChoDuyet { get; set; }
    public int NghiTranhThuHomNay { get; set; }
    public int PhieuRenLuyenChoXet { get; set; }
    public int SoKhenThuong { get; set; }
    public int SoKyLuat { get; set; }
    public Dictionary<string, int> PhanBoXepLoaiRenLuyen { get; set; } = [];
    public List<NghiTranhThu> DonNghiCanGiaiQuyet { get; set; } = [];
    public List<PhienDiemDanh> DiemDanhGanNhat { get; set; } = [];
}
