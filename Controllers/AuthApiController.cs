using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolDashboard.Data;
using SchoolDashboard.Models;
using SchoolDashboard.Services;

namespace SchoolDashboard.Controllers;

/// <summary>
/// Backend API Xác thực, Khởi tạo Admin lần đầu, Quên mật khẩu qua Gmail OTP & Quản lý Phiên đăng nhập.
/// Đảm bảo thông tin kết nối SQL Server tuyệt đối nằm ở phía máy chủ.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthApiController(TaiKhoanRepository taiKhoanRepo, OtpService otpService) : ControllerBase
{
    [HttpGet("trang-thai-he-thong")]
    [AllowAnonymous]
    public IActionResult KiemTraTrangThaiKhoiTao()
    {
        bool daCoAdmin = taiKhoanRepo.DaCoTaiKhoanAdmin();
        var phien = PhienNguoiDungService.DocTuClaimsPrincipal(User);
        return Ok(new
        {
            DaCoTaiKhoanAdmin = daCoAdmin,
            DaDangNhap = phien is not null,
            NguoiDung = phien
        });
    }

    [HttpPost("khoi-tao-admin")]
    [AllowAnonymous]
    public async Task<IActionResult> KhoiTaoAdminLanDau([FromBody] YeuCauKhoiTaoAdmin yeuCau)
    {
        var (ok, msg) = taiKhoanRepo.KhoiTaoAdminLanDau(yeuCau);
        if (!ok) return BadRequest(new { ThanhCong = false, ThongBao = msg });

        var phien = taiKhoanRepo.KiemTraDangNhap(yeuCau.TenDangNhap, yeuCau.MatKhau);
        if (phien is not null)
        {
            var identity = new ClaimsIdentity(
                PhienNguoiDungService.TaoDanhSachClaims(phien),
                CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(10) });
        }

        return Ok(new { ThanhCong = true, ThongBao = msg, NguoiDung = phien });
    }

    [HttpPost("dang-nhap")]
    [AllowAnonymous]
    public async Task<IActionResult> DangNhap([FromBody] YeuCauDangNhap yeuCau)
    {
        if (!taiKhoanRepo.DaCoTaiKhoanAdmin())
            return BadRequest(new { ThanhCong = false, ThongBao = "Hệ thống chưa khởi tạo tài khoản Admin lần đầu." });

        var phien = taiKhoanRepo.KiemTraDangNhap(yeuCau.TenDangNhap, yeuCau.MatKhau);
        if (phien is null)
            return Unauthorized(new { ThanhCong = false, ThongBao = "Tên đăng nhập hoặc mật khẩu không chính xác." });

        var identity = new ClaimsIdentity(
            PhienNguoiDungService.TaoDanhSachClaims(phien),
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(10) });

        return Ok(new { ThanhCong = true, ThongBao = "Đăng nhập thành công.", NguoiDung = phien });
    }

    [HttpPost("dang-xuat")]
    [HttpGet("dang-xuat")]
    public async Task<IActionResult> DangXuat()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/dang-nhap");
    }

    // ==================== QUÊN MẬT KHẨU QUA TÊN TÀI KHOẢN & GMAIL ====================

    [HttpPost("quen-mat-khau/gui-otp")]
    [AllowAnonymous]
    public async Task<IActionResult> GuiOtpQuenMatKhau([FromBody] YeuCauGuiOtpQuenMatKhau yeuCau)
    {
        var (hopLe, msgKiemTra, tenTK, emailChuan) =
            taiKhoanRepo.KiemTraTaiKhoanVaGmailKhoiPhuc(yeuCau.TenDangNhap, yeuCau.Email);

        if (!hopLe || tenTK is null || emailChuan is null)
            return BadRequest(new { ThanhCong = false, ThongBao = msgKiemTra });

        var (taoOk, msgTao, maOtp) = otpService.TaoMaOtp(tenTK, emailChuan);
        if (!taoOk || maOtp is null)
            return BadRequest(new { ThanhCong = false, ThongBao = msgTao });

        var (guiThat, msgGui, maOtpDev) = await otpService.GuiEmailOtpAsync(tenTK, emailChuan, maOtp);
        if (!guiThat && maOtpDev is null)
            return StatusCode(StatusCodes.Status500InternalServerError, new { ThanhCong = false, ThongBao = msgGui });

        return Ok(new
        {
            ThanhCong = true,
            ThongBao = msgGui,
            DaGuiEmailThat = guiThat,
            MaOtpDuPhong = maOtpDev
        });
    }

    [HttpPost("quen-mat-khau/xac-minh-otp")]
    [AllowAnonymous]
    public IActionResult XacMinhOtpQuenMatKhau([FromBody] YeuCauXacMinhOtp yeuCau)
    {
        var (hopLeTK, msgTK, tenTK, emailChuan) =
            taiKhoanRepo.KiemTraTaiKhoanVaGmailKhoiPhuc(yeuCau.TenDangNhap, yeuCau.Email);

        if (!hopLeTK || tenTK is null || emailChuan is null)
            return BadRequest(new { ThanhCong = false, ThongBao = msgTK });

        var (okOtp, msgOtp) = otpService.KiemTraMaOtp(tenTK, emailChuan, yeuCau.MaOtp, xoaNeuHopLe: false);
        return okOtp
            ? Ok(new { ThanhCong = true, ThongBao = msgOtp })
            : BadRequest(new { ThanhCong = false, ThongBao = msgOtp });
    }

    [HttpPost("quen-mat-khau/dat-lai-mat-khau")]
    [AllowAnonymous]
    public IActionResult DatLaiMatKhauQuaOtp([FromBody] YeuCauDatLaiMatKhauOtp yeuCau)
    {
        var (hopLeTK, msgTK, tenTK, emailChuan) =
            taiKhoanRepo.KiemTraTaiKhoanVaGmailKhoiPhuc(yeuCau.TenDangNhap, yeuCau.Email);

        if (!hopLeTK || tenTK is null || emailChuan is null)
            return BadRequest(new { ThanhCong = false, ThongBao = msgTK });

        // Kiểm tra trước khi xóa OTP để nếu mật khẩu mới không đạt chuẩn thì người dùng sửa lại mật khẩu không bị mất OTP
        var (okOtpThu, msgOtpThu) = otpService.KiemTraMaOtp(tenTK, emailChuan, yeuCau.MaOtp, xoaNeuHopLe: false);
        if (!okOtpThu)
            return BadRequest(new { ThanhCong = false, ThongBao = msgOtpThu });

        var (okLuu, msgLuu) = taiKhoanRepo.DatLaiMatKhauBangOtp(tenTK, yeuCau.MatKhauMoi, yeuCau.XacNhanMatKhau);
        if (!okLuu)
            return BadRequest(new { ThanhCong = false, ThongBao = msgLuu });

        otpService.XoaMaOtp(tenTK, emailChuan);
        return Ok(new { ThanhCong = true, ThongBao = msgLuu });
    }

    // ==================== QUẢN LÝ TÀI KHOẢN CẤP TRÊN & CÁ NHÂN ====================

    [HttpPost("tao-tai-khoan")]
    [Authorize]
    public IActionResult TaoTaiKhoan([FromBody] YeuCauCapTaiKhoan yeuCau)
    {
        var phien = PhienNguoiDungService.DocTuClaimsPrincipal(User);
        if (phien is null) return Unauthorized();
        var (ok, msg) = taiKhoanRepo.TaoTaiKhoanChoDoiTuong(phien, yeuCau);
        return ok ? Ok(new { ThanhCong = true, ThongBao = msg }) : BadRequest(new { ThanhCong = false, ThongBao = msg });
    }

    [HttpPost("doi-mat-khau")]
    [Authorize]
    public IActionResult DoiMatKhau([FromBody] YeuCauCapTaiKhoan yeuCau)
    {
        var phien = PhienNguoiDungService.DocTuClaimsPrincipal(User);
        if (phien is null) return Unauthorized();
        var (ok, msg) = taiKhoanRepo.DoiMatKhauChoDoiTuong(phien, yeuCau);
        return ok ? Ok(new { ThanhCong = true, ThongBao = msg }) : BadRequest(new { ThanhCong = false, ThongBao = msg });
    }

    [HttpPost("tai-khoan-ca-nhan")]
    [Authorize]
    public async Task<IActionResult> CapNhatTaiKhoanCaNhan([FromBody] YeuCauCapNhatTaiKhoanCaNhan yeuCau)
    {
        var phien = PhienNguoiDungService.DocTuClaimsPrincipal(User);
        if (phien is null) return Unauthorized();

        var (ok, msg) = taiKhoanRepo.CapNhatTaiKhoanCaNhan(phien, yeuCau);
        if (!ok) return BadRequest(new { ThanhCong = false, ThongBao = msg });

        phien.Email = yeuCau.Email.Trim().ToLowerInvariant();
        var identity = new ClaimsIdentity(
            PhienNguoiDungService.TaoDanhSachClaims(phien),
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(10) });

        return Ok(new { ThanhCong = true, ThongBao = msg });
    }
}
