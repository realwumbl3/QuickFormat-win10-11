using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Bmp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Tiff;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace QuickFormat;

/// <summary>
/// Converts image files to supported formats using ImageSharp (including WebP).
/// </summary>
public static class ImageConverter
{
    public static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".bmp", ".gif", ".jpg", ".jpeg", ".png", ".tif", ".tiff", ".webp"
    };

    public static bool IsSupportedPath(string path)
    {
        var ext = Path.GetExtension(path);
        return !string.IsNullOrEmpty(ext) && SupportedExtensions.Contains(ext);
    }

    /// <summary>
    /// Converts an image file to the target format. Returns the path of the new file, or null on failure.
    /// If the target file already exists, a number is appended (e.g. name (1).png).
    /// </summary>
    public static string? ConvertTo(string sourcePath, string targetExtension, CancellationToken cancellationToken = default)
    {
        if (!IsSupportedPath(sourcePath))
            return null;

        targetExtension = targetExtension.StartsWith('.') ? targetExtension : "." + targetExtension;
        string dir = Path.GetDirectoryName(sourcePath) ?? "";
        string baseName = Path.GetFileNameWithoutExtension(sourcePath);
        string targetPath = Path.Combine(dir, baseName + targetExtension);

        if (File.Exists(targetPath))
        {
            int n = 1;
            do
            {
                targetPath = Path.Combine(dir, $"{baseName} ({n}){targetExtension}");
                n++;
            } while (File.Exists(targetPath));
        }

        try
        {
            using var image = SixLabors.ImageSharp.Image.Load(sourcePath);
            using var outStream = File.Create(targetPath);

            switch (targetExtension.ToLowerInvariant())
            {
                case ".png":
                    image.SaveAsPng(outStream);
                    break;
                case ".jpg":
                case ".jpeg":
                    image.SaveAsJpeg(outStream, new JpegEncoder { Quality = 90 });
                    break;
                case ".webp":
                    image.SaveAsWebp(outStream, new WebpEncoder { FileFormat = WebpFileFormatType.Lossy, Quality = 90 });
                    break;
                case ".bmp":
                    image.SaveAsBmp(outStream);
                    break;
                case ".gif":
                    image.SaveAsGif(outStream);
                    break;
                case ".tif":
                case ".tiff":
                    image.SaveAsTiff(outStream);
                    break;
                default:
                    return null;
            }

            return targetPath;
        }
        catch
        {
            if (File.Exists(targetPath))
                try { File.Delete(targetPath); } catch { }
            return null;
        }
    }
}
