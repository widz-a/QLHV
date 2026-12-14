using System.ComponentModel.DataAnnotations;

namespace SchoolDashboard.Models;

public sealed class HoSoCaNhan
{
    public int MaTaiKhoan { get; set; }
    public string? AnhDaiDien { get; set; }
    public string? CccdDaChe { get; set; }
    public DateTime? CapNhatLuc { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string HoTen { get; set; } = "";

    public DateTime? NgaySinh { get; set; }

    [StringLength(10, ErrorMessage = "Giới tính tối đa 10 ký tự.")]
    public string? GioiTinh { get; set; }

    [StringLength(40, ErrorMessage = "Dân tộc tối đa 40 ký tự.")]
    public string? DanToc { get; set; }

    [StringLength(200, ErrorMessage = "Quê quán tối đa 200 ký tự.")]
    public string? QueQuan { get; set; }

    [StringLength(250, ErrorMessage = "Địa chỉ tối đa 250 ký tự.")]
    public string? ThuongTru { get; set; }

    [StringLength(250, ErrorMessage = "Địa chỉ tối đa 250 ký tự.")]
    public string? TamTru { get; set; }

    [RegularExpression("^[0-9]{10}$", ErrorMessage = "Số điện thoại phải có 10 chữ số.")]
    public string? DienThoai { get; set; }

    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string? LienHeTen { get; set; }

    [StringLength(20, ErrorMessage = "Quan hệ không hợp lệ.")]
    public string? LienHeQuanHe { get; set; }

    [RegularExpression("^[0-9]{10}$", ErrorMessage = "Số điện thoại phải có 10 chữ số.")]
    public string? LienHeDienThoai { get; set; }

    [StringLength(250, ErrorMessage = "Địa chỉ tối đa 250 ký tự.")]
    public string? LienHeDiaChi { get; set; }
}
