using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

namespace SchoolDashboard.Data;

public class KetNoiCSDL(IConfiguration config)
{
    public PasswordHasher<string> BoBamMatKhau { get; } = new();

    public SqlConnection MoKetNoi()
    {
        var conn = new SqlConnection(config.GetConnectionString("Default"));
        conn.Open();
        return conn;
    }

    public static string? DocChuoiNull(SqlDataReader r, int cot) =>
        r.IsDBNull(cot) ? null : r.GetString(cot);

    public static DateTime? DocNgayNull(SqlDataReader r, int cot) =>
        r.IsDBNull(cot) ? null : r.GetDateTime(cot);

    public static decimal? DocSoThapPhanNull(SqlDataReader r, int cot) =>
        r.IsDBNull(cot) ? null : r.GetDecimal(cot);

    public static int? DocSoNguyenNull(SqlDataReader r, int cot) =>
        r.IsDBNull(cot) ? null : r.GetInt32(cot);
}
