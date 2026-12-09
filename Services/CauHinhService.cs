using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using SchoolDashboard.Models;

namespace SchoolDashboard.Services;

public class CauHinhService(IWebHostEnvironment env)
{
    private readonly string duongDan = Path.Combine(env.ContentRootPath, "config.json");
    private readonly object khoa = new();

    private static readonly JsonSerializerOptions JsonTuyChon = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public CauHinhTruong DocCauHinh()
    {
        lock (khoa)
        {
            if (!File.Exists(duongDan))
            {
                var macDinh = new CauHinhTruong();
                File.WriteAllText(duongDan, JsonSerializer.Serialize(macDinh, JsonTuyChon));
                return macDinh;
            }

            var noiDung = File.ReadAllText(duongDan);
            return JsonSerializer.Deserialize<CauHinhTruong>(noiDung, JsonTuyChon) ?? new CauHinhTruong();
        }
    }

    public void LuuCauHinh(CauHinhTruong cauHinhMoi)
    {
        lock (khoa)
        {
            File.WriteAllText(duongDan, JsonSerializer.Serialize(cauHinhMoi, JsonTuyChon));
        }
    }
}
