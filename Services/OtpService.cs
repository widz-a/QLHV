using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace SchoolDashboard.Services;

/// <summary>
/// Quản lý mã OTP đặt lại mật khẩu và gửi email qua Gmail SMTP.
/// Có khóa chống spam (60 giây/lần), giới hạn 5 lần nhập sai và thời hạn 5 phút.
/// </summary>
public class OtpService(IConfiguration config, IWebHostEnvironment env, ILogger<OtpService> logger)
{
    private sealed class BanGhiOtp
    {
        public string MaOtp = "";
        public DateTime ThoiDiemGui;
        public int SoLanSai;
    }

    private static readonly TimeSpan ThoiHanHieuLuc = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ThoiGianChoGuiLai = TimeSpan.FromSeconds(60);
    private readonly Dictionary<string, BanGhiOtp> khoLuu = new(StringComparer.OrdinalIgnoreCase);

    private static string TaoKhoa(string tenDangNhap, string email) =>
        $"{tenDangNhap.Trim().ToLowerInvariant()}|{email.Trim().ToLowerInvariant()}";

    public (bool ThanhCong, string ThongBao, string? MaOtp) TaoMaOtp(string tenDangNhap, string email)
    {
        var khoa = TaoKhoa(tenDangNhap, email);
        lock (khoLuu)
        {
            var hienTai = DateTime.UtcNow;
            var soLanSai = 0;

            if (khoLuu.TryGetValue(khoa, out var cu) && hienTai - cu.ThoiDiemGui < ThoiHanHieuLuc)
            {
                var conLai = ThoiGianChoGuiLai - (hienTai - cu.ThoiDiemGui);
                if (conLai > TimeSpan.Zero)
                {
                    int giay = Math.Max(1, (int)Math.Ceiling(conLai.TotalSeconds));
                    return (false, $"Vui lòng chờ {giay} giây trước khi yêu cầu gửi lại mã OTP.", null);
                }

                if (cu.SoLanSai >= 5)
                    return (false, "Bạn đã nhập sai OTP quá 5 lần. Vui lòng thử lại sau 5 phút.", null);

                soLanSai = cu.SoLanSai;
            }

            var ma = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
            khoLuu[khoa] = new BanGhiOtp
            {
                MaOtp = ma,
                ThoiDiemGui = hienTai,
                SoLanSai = soLanSai
            };
            return (true, "Đã tạo mã OTP.", ma);
        }
    }

    public void XoaMaOtp(string tenDangNhap, string email)
    {
        var khoa = TaoKhoa(tenDangNhap, email);
        lock (khoLuu)
        {
            khoLuu.Remove(khoa);
        }
    }

    public (bool HopLe, string ThongBao) KiemTraMaOtp(string tenDangNhap, string email, string maOtp, bool xoaNeuHopLe)
    {
        if (string.IsNullOrWhiteSpace(maOtp))
            return (false, "Vui lòng nhập mã OTP gồm 6 chữ số.");

        var maNhap = maOtp.Trim();
        var khoa = TaoKhoa(tenDangNhap, email);

        lock (khoLuu)
        {
            if (!khoLuu.TryGetValue(khoa, out var banGhi))
                return (false, "Mã OTP không tồn tại hoặc đã hết hạn. Vui lòng gửi lại mã mới.");

            if (DateTime.UtcNow - banGhi.ThoiDiemGui >= ThoiHanHieuLuc)
            {
                khoLuu.Remove(khoa);
                return (false, "Mã OTP đã hết hạn (quá 5 phút). Vui lòng gửi lại mã mới.");
            }

            if (banGhi.SoLanSai >= 5)
                return (false, "Bạn đã nhập sai quá 5 lần. Vui lòng yêu cầu mã OTP mới.");

            if (!string.Equals(banGhi.MaOtp, maNhap, StringComparison.Ordinal))
            {
                banGhi.SoLanSai++;
                int conLai = 5 - banGhi.SoLanSai;
                return (false, conLai > 0
                    ? $"Mã OTP không đúng (còn {conLai} lần thử)."
                    : "Bạn đã nhập sai OTP 5 lần. Mã hiện tại đã bị vô hiệu hóa.");
            }

            if (xoaNeuHopLe)
                khoLuu.Remove(khoa);

            return (true, "Xác thực mã OTP thành công.");
        }
    }

    public async Task<(bool DaGuiMailThat, string ThongBao, string? MaOtpDev)> GuiEmailOtpAsync(
        string tenDangNhap, string emailNhan, string maOtp)
    {
        var host = config["Smtp:Host"] ?? "smtp.gmail.com";
        var port = int.TryParse(config["Smtp:Port"], out var p) ? p : 587;
        var smtpUser = config["Smtp:User"]?.Trim();
        var smtpPass = config["Smtp:Password"]?.Trim();
        var tenNguoiGui = config["Smtp:TenNguoiGui"] ?? "Hệ thống Quản lý Học viên CAND";

        if (string.IsNullOrEmpty(smtpUser) || string.IsNullOrEmpty(smtpPass))
        {
            if (env.IsDevelopment())
            {
                logger.LogWarning("Chưa cấu hình Smtp:User / Smtp:Password trong appsettings.json. Trả mã OTP thử nghiệm cục bộ cho {User} ({Email}).",
                    tenDangNhap, emailNhan);
                return (false,
                    $"Hệ thống đang ở chế độ thử nghiệm cục bộ (chưa điền Gmail App Password trong appsettings.json). Mã OTP khôi phục của bạn là: {maOtp}",
                    maOtp);
            }

            XoaMaOtp(tenDangNhap, emailNhan);
            return (false, "Máy chủ chưa cấu hình tài khoản Gmail SMTP để gửi OTP. Vui lòng liên hệ Quản trị viên.", null);
        }

        try
        {
            using var smtp = new SmtpClient(host, port)
            {
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(smtpUser, smtpPass),
                Timeout = 15000
            };

            using var mail = new MailMessage
            {
                From = new MailAddress(smtpUser, tenNguoiGui, Encoding.UTF8),
                Subject = $"[CAND - PQLHV] Mã OTP đặt lại mật khẩu cho tài khoản {tenDangNhap}",
                IsBodyHtml = true,
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8,
                Body = $"""
                    <div style="font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:0 auto;border:1px solid #DDD5C5;border-top:4px solid #9E2A2B;padding:20px;background:#FCFBF7;color:#1F1A17">
                        <h2 style="margin:0 0 8px;color:#540B0E">Khôi phục mật khẩu tài khoản</h2>
                        <p>Hệ thống Quản lý Học viên nhận được yêu cầu đặt lại mật khẩu cho tài khoản <strong>{WebUtility.HtmlEncode(tenDangNhap)}</strong>.</p>
                        <div style="margin:16px 0;padding:14px;background:#FFF3B0;border:1px solid #E09F3E;text-align:center;font-size:28px;font-weight:800;letter-spacing:6px;color:#540B0E">
                            {maOtp}
                        </div>
                        <p style="font-size:13px;color:#574E46">Mã xác thực có hiệu lực trong <strong>5 phút</strong>. Tuyệt đối không chia sẻ mã này cho người khác.</p>
                    </div>
                    """
            };
            mail.To.Add(emailNhan.Trim());

            await smtp.SendMailAsync(mail);
            return (true, $"Mã OTP 6 chữ số đã được gửi tới Gmail {AnMotPhanEmail(emailNhan)}.", null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Gửi email OTP tới {Email} thất bại.", emailNhan);
            XoaMaOtp(tenDangNhap, emailNhan);
            return (false, "Không thể gửi email OTP qua Gmail SMTP. Vui lòng kiểm tra cấu hình Smtp:User / Smtp:Password (App Password) hoặc kết nối mạng.", null);
        }
    }

    public static string AnMotPhanEmail(string email)
    {
        var parts = email.Trim().Split('@');
        if (parts.Length != 2 || parts[0].Length == 0) return email;
        var ten = parts[0];
        var hien = ten.Length <= 2 ? ten[..1] + "***" : ten[..2] + new string('*', Math.Min(5, ten.Length - 2));
        return $"{hien}@{parts[1]}";
    }
}
