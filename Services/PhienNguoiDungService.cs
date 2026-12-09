using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using SchoolDashboard.Models;

namespace SchoolDashboard.Services;

public class PhienNguoiDungService(AuthenticationStateProvider authStateProvider)
{
    public const string ClaimMaHocVien = "MaHocVien";
    public const string ClaimMaCanBo = "MaCanBo";
    public const string ClaimMaTrungDoi = "MaTrungDoi";
    public const string ClaimMaTieuDoi = "MaTieuDoi";
    public const string ClaimChucVuHV = "MaChucVuHocVien";
    public const string ClaimHoVaTen = "HoVaTen";
    public const string ClaimEmail = ClaimTypes.Email;

    public static List<Claim> TaoDanhSachClaims(ThongTinPhienDangNhap tt)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, tt.TenDangNhap),
            new(ClaimTypes.Role, tt.CapQuyen),
            new(ClaimHoVaTen, tt.HoVaTen)
        };
        if (!string.IsNullOrEmpty(tt.MaHocVien)) claims.Add(new Claim(ClaimMaHocVien, tt.MaHocVien));
        if (!string.IsNullOrEmpty(tt.MaCanBo)) claims.Add(new Claim(ClaimMaCanBo, tt.MaCanBo));
        if (!string.IsNullOrEmpty(tt.MaTrungDoi)) claims.Add(new Claim(ClaimMaTrungDoi, tt.MaTrungDoi));
        if (!string.IsNullOrEmpty(tt.MaTieuDoi)) claims.Add(new Claim(ClaimMaTieuDoi, tt.MaTieuDoi));
        if (!string.IsNullOrEmpty(tt.MaChucVuHocVien)) claims.Add(new Claim(ClaimChucVuHV, tt.MaChucVuHocVien));
        if (!string.IsNullOrEmpty(tt.Email)) claims.Add(new Claim(ClaimEmail, tt.Email));
        return claims;
    }

    public static ThongTinPhienDangNhap? DocTuClaimsPrincipal(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true) return null;
        return new ThongTinPhienDangNhap
        {
            TenDangNhap = user.Identity.Name ?? "",
            HoVaTen = user.FindFirstValue(ClaimHoVaTen) ?? user.Identity.Name ?? "",
            CapQuyen = user.FindFirstValue(ClaimTypes.Role) ?? "",
            MaHocVien = user.FindFirstValue(ClaimMaHocVien),
            MaCanBo = user.FindFirstValue(ClaimMaCanBo),
            MaTrungDoi = user.FindFirstValue(ClaimMaTrungDoi),
            MaTieuDoi = user.FindFirstValue(ClaimMaTieuDoi),
            MaChucVuHocVien = user.FindFirstValue(ClaimChucVuHV),
            Email = user.FindFirstValue(ClaimEmail)
        };
    }

    public async Task<ThongTinPhienDangNhap?> LayPhienHienTaiAsync()
    {
        var state = await authStateProvider.GetAuthenticationStateAsync();
        return DocTuClaimsPrincipal(state.User);
    }
}
