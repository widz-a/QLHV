using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolDashboard.Data;
using SchoolDashboard.Models;
using SchoolDashboard.Services;

namespace SchoolDashboard.Controllers;

/// <summary>
/// Hệ thống Backend REST API nội bộ cho Học viên & Cán bộ kết nối an toàn.
/// Tách biệt hoàn toàn truy cập SQL Server khỏi máy trạm người dùng (không lộ chuỗi kết nối database).
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class NghiepVuApiController(
    CauHinhService cauHinhService,
    HoSoDonViRepository hoSoRepo,
    HocTapRenLuyenRepository hocTapRepo,
    QuanSoDieuHanhRepository quanSoRepo) : ControllerBase
{
    private ThongTinPhienDangNhap Phien =>
        PhienNguoiDungService.DocTuClaimsPrincipal(User)
        ?? throw new UnauthorizedAccessException();

    // 1. Cấu hình tên trường (config.json)
    [HttpGet("cau-hinh")]
    [AllowAnonymous]
    public IActionResult LayCauHinh() => Ok(cauHinhService.DocCauHinh());

    [HttpPut("cau-hinh")]
    [Authorize(Roles = CapQuyenHangSo.Admin)]
    public IActionResult CapNhatCauHinh([FromBody] CauHinhTruong cauHinh)
    {
        cauHinhService.LuuCauHinh(cauHinh);
        return Ok(new { ThanhCong = true, ThongBao = "Đã lưu cấu hình config.json." });
    }

    // 2. Danh mục hệ thống
    [HttpGet("danh-muc")]
    public IActionResult LayTatCaDanhMuc() => Ok(new
    {
        ChucVu = hoSoRepo.LayDanhMucChucVu(),
        QuanHeGiaDinh = hoSoRepo.LayDanhMucQuanHe(),
        DoiTuongTuyenSinh = hoSoRepo.LayDanhMucDoiTuongTuyenSinh()
    });

    // 3. Đơn vị & Cán bộ Phòng QLHV
    [HttpGet("trung-doi")]
    public IActionResult LayTrungDoi() => Ok(hoSoRepo.LayDanhSachTrungDoi());

    [HttpGet("tieu-doi")]
    public IActionResult LayTieuDoi([FromQuery] string? maTrungDoi) =>
        Ok(hoSoRepo.LayDanhSachTieuDoi(maTrungDoi));

    [HttpGet("can-bo")]
    public IActionResult LayCanBo() => Ok(hoSoRepo.LayDanhSachCanBo());

    // 4. Hồ sơ Học viên (phân quyền dữ liệu: học viên thường xem trung đội / hồ sơ của mình)
    [HttpGet("hoc-vien")]
    public IActionResult LayDanhSachHocVien([FromQuery] string? maTrungDoi, [FromQuery] string? maTieuDoi, [FromQuery] string? tuKhoa)
    {
        var p = Phien;
        var tdLoc = p.LaHocVien ? p.MaTrungDoi : maTrungDoi;
        return Ok(hoSoRepo.LayDanhSachHocVien(tdLoc, maTieuDoi, tuKhoa));
    }

    [HttpGet("hoc-vien/{maHocVien}")]
    public IActionResult LayChiTietHocVien(string maHocVien)
    {
        var p = Phien;
        if (p.LaHocVien && !string.Equals(p.MaHocVien, maHocVien, StringComparison.OrdinalIgnoreCase) && !p.LaBT_BP && !p.LaAT_AP)
            return Forbid();

        var hv = hoSoRepo.LayChiTietHocVien(maHocVien);
        return hv is null ? NotFound() : Ok(hv);
    }

    [HttpPost("hoc-vien")]
    public IActionResult ThemHocVien([FromBody] HocVien hv)
    {
        var (ok, msg) = hoSoRepo.LuuHoSoHocVien(Phien, hv, laThemMoi: true);
        return ok ? Ok(new { ThanhCong = true, ThongBao = msg }) : BadRequest(new { ThanhCong = false, ThongBao = msg });
    }

    [HttpPut("hoc-vien/{maHocVien}")]
    public IActionResult CapNhatHocVien(string maHocVien, [FromBody] HocVien hv)
    {
        hv.MaHocVien = maHocVien;
        var (ok, msg) = hoSoRepo.LuuHoSoHocVien(Phien, hv, laThemMoi: false);
        return ok ? Ok(new { ThanhCong = true, ThongBao = msg }) : BadRequest(new { ThanhCong = false, ThongBao = msg });
    }

    // 5. Điểm học tập & Điểm rèn luyện
    [HttpGet("diem-hoc-tap/{maLopHocPhan:int}")]
    public IActionResult LayBangDiem(int maLopHocPhan)
    {
        var p = Phien;
        return Ok(hocTapRepo.LayBangDiemTheoLopHocPhan(maLopHocPhan, p.LaHocVien ? p.MaHocVien : null));
    }

    [HttpPost("diem-hoc-tap")]
    public IActionResult LuuDiem([FromBody] DiemHocTap diem)
    {
        var (ok, msg) = hocTapRepo.LuuDiemHocTap(Phien, diem);
        return ok ? Ok(new { ThanhCong = true, ThongBao = msg }) : BadRequest(new { ThanhCong = false, ThongBao = msg });
    }

    [HttpGet("diem-ren-luyen/tong-hop")]
    public IActionResult LayTongHopRenLuyen([FromQuery] string? maTrungDoi, [FromQuery] string? namHoc)
    {
        var ch = cauHinhService.DocCauHinh();
        var tdLoc = Phien.LaHocVien ? Phien.MaTrungDoi : maTrungDoi;
        return Ok(hocTapRepo.LayBangTongHopRenLuyen(tdLoc, namHoc ?? ch.NamHocHienTai));
    }

    // 6. Khen thưởng & Kỷ luật
    [HttpGet("khen-thuong-ky-luat")]
    public IActionResult LayKhenThuongKyLuat([FromQuery] string? maTrungDoi, [FromQuery] string? loai)
    {
        var p = Phien;
        return Ok(hocTapRepo.LayDanhSachKhenThuongKyLuat(
            p.LaHocVien ? p.MaTrungDoi : maTrungDoi,
            loai,
            p.LaHocVien && !p.LaBT_BP ? p.MaHocVien : null));
    }

    // 7. Nghỉ tranh thủ trong ngày
    [HttpGet("nghi-tranh-thu")]
    public IActionResult LayNghiTranhThu([FromQuery] string? maTrungDoi, [FromQuery] string? trangThai)
    {
        var p = Phien;
        return Ok(quanSoRepo.LayDanhSachNghiTranhThu(
            p.LaHocVien ? p.MaTrungDoi : maTrungDoi,
            p.LaHocVien ? p.MaHocVien : null,
            trangThai));
    }

    [HttpPost("nghi-tranh-thu")]
    public IActionResult DangKyNghiTranhThu([FromBody] NghiTranhThu don)
    {
        var (ok, msg) = quanSoRepo.DangKyNghiTranhThu(Phien, don);
        return ok ? Ok(new { ThanhCong = true, ThongBao = msg }) : BadRequest(new { ThanhCong = false, ThongBao = msg });
    }

    // 8. Đợt trực, nghỉ & Điểm danh quân số
    [HttpGet("truc-nghi/dot")]
    public IActionResult LayDotTrucNghi() => Ok(quanSoRepo.LayDanhSachDotTrucNghi());

    [HttpGet("diem-danh")]
    public IActionResult LayPhienDiemDanh([FromQuery] string? maTrungDoi)
    {
        var p = Phien;
        return Ok(quanSoRepo.LayDanhSachPhienDiemDanh(p.LaHocVien ? p.MaTrungDoi : maTrungDoi));
    }

    [HttpGet("diem-danh/{maPhien:int}")]
    public IActionResult LayChiTietDiemDanh(int maPhien) =>
        Ok(quanSoRepo.LayChiTietPhienDiemDanh(maPhien));

    [HttpGet("thong-bao")]
    public IActionResult LayThongBao() =>
        Ok(quanSoRepo.LayThongBaoChoPhien(Phien));
}
