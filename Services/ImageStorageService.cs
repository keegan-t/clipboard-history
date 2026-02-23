using System.IO;
using System.Windows.Media.Imaging;

namespace ClipboardHistory.Services;

public class ImageStorageService
{
    private static readonly string ImagesFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ClipboardHistory", "Images");

    public string SaveImage(BitmapSource bitmap)
    {
        var fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid():N}.png";
        var fullPath = Path.Combine(ImagesFolder, fileName);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.OpenWrite(fullPath);
        encoder.Save(stream);

        return fullPath;
    }

    public void DeleteImage(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch { /* best-effort deletion */ }
    }

    public BitmapSource? LoadImage(string path)
    {
        if (!File.Exists(path))
            return null;

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }
}
