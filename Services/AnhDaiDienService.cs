using System.ComponentModel.DataAnnotations;
using SkiaSharp;

namespace SchoolDashboard.Services;

public sealed class AnhDaiDienService(IWebHostEnvironment env)
{
    public const int KichThuocToiDa = 2 * 1024 * 1024;
    private string ThuMuc => Path.Combine(env.WebRootPath, "uploads", "avatars");

    public async Task<string> LuuAsync(Stream stream)
    {
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        if (buffer.Length is 0 or > KichThuocToiDa)
            throw new ValidationException("Ảnh phải nhỏ hơn hoặc bằng 2 MB.");

        buffer.Position = 0;
        using var codec = SKCodec.Create(buffer);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            throw new ValidationException("Nội dung tệp không phải ảnh JPG, PNG hoặc WebP hợp lệ.");

        int width = codec.Info.Width, height = codec.Info.Height;
        if (width <= 0 || height <= 0 || width > 4096 || height > 4096 || (long)width * height > 12_000_000)
            throw new ValidationException("Ảnh quá lớn để xử lý. Hãy chọn ảnh nhỏ hơn.");

        using var original = new SKBitmap(new SKImageInfo(width, height));
        if (codec.GetPixels(original.Info, original.GetPixels()) != SKCodecResult.Success)
            throw new ValidationException("Không thể giải mã nội dung ảnh.");

        int edge = Math.Min(width, height);
        int outputSize = Math.Min(edge, 512);
        var source = SKRect.Create((width - edge) / 2f, (height - edge) / 2f, edge, edge);
        using var surface = SKSurface.Create(new SKImageInfo(outputSize, outputSize))
            ?? throw new ValidationException("Không thể tạo ảnh đại diện.");
        using var sourceImage = SKImage.FromBitmap(original);
        surface.Canvas.DrawImage(sourceImage, source, SKRect.Create(outputSize, outputSize),
            new SKSamplingOptions(SKFilterMode.Linear));
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Webp, 82)
            ?? throw new ValidationException("Không thể nén ảnh đại diện.");

        Directory.CreateDirectory(ThuMuc);
        var ten = $"{Guid.NewGuid():N}.webp";
        try
        {
            using var file = new FileStream(Path.Combine(ThuMuc, ten), FileMode.CreateNew, FileAccess.Write, FileShare.None);
            data.SaveTo(file);
            return ten;
        }
        catch
        {
            Xoa(ten);
            throw;
        }
    }

    public static string? Url(string? ten) =>
        LaTenHopLe(ten) ? $"/uploads/avatars/{ten}" : null;

    public void Xoa(string? ten)
    {
        if (!LaTenHopLe(ten)) return;
        try { File.Delete(Path.Combine(ThuMuc, ten!)); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static bool LaTenHopLe(string? ten) =>
        ten is { Length: 37 } && ten.EndsWith(".webp", StringComparison.Ordinal) &&
        Guid.TryParseExact(ten[..32], "N", out _);
}
