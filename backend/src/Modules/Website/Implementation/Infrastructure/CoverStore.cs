using System.Security.Cryptography;
using Hv.Website.Application;
using Hv.Website.Contracts;
using SkiaSharp;

namespace Hv.Website.Infrastructure;

public sealed class CoverStore(string? directory, string contentRoot) : ICoverStore
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public async Task<PreparedCover> PrepareAsync(Stream source, CancellationToken ct)
    {
        using var input = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0)
        {
            if (input.Length + read > MaxBytes) throw new ContentFault(413);
            input.Write(buffer, 0, read);
        }
        input.Position = 0;
        using var codec = SKCodec.Create(input) ?? throw new ContentFault(415);
        if (codec.EncodedFormat is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Webp)) throw new ContentFault(415);
        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > 20_000_000 || codec.FrameCount > 1) throw new ContentFault(400);
        using var bitmap = new SKBitmap(new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success) throw new ContentFault(400);
        using var image = SKImage.FromBitmap(bitmap);
        using var output = image.Encode(SKEncodedImageFormat.Png, 100) ?? throw new ContentFault(503);
        if (output.Size > MaxBytes) throw new ContentFault(413);
        var bytes = output.ToArray();
        return new(Guid.NewGuid(), bytes, SHA256.HashData(bytes), info.Width, info.Height);
    }

    private string PathFor(Guid id)
    {
        if (directory == null || !Path.IsPathFullyQualified(directory)) throw new ContentFault(503);
        var root = new DirectoryInfo(directory);
        var relative = Path.GetRelativePath(contentRoot, root.FullName);
        if (!root.Exists || relative == "." || (!Path.IsPathFullyQualified(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar))) throw new ContentFault(503);
        for (var parent = root; parent != null; parent = parent.Parent)
            if (parent.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new ContentFault(503);
        if (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(root.FullName) & UnixFileMode.OtherWrite) != 0)
            throw new ContentFault(503);
        return Path.Combine(root.FullName, id.ToString("D") + ".png");
    }
    public async Task PublishAsync(PreparedCover file, CancellationToken ct)
    {
        var target = PathFor(file.Id);
        var temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None, Options = FileOptions.Asynchronous };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            await using (var stream = new FileStream(temp, options))
            {
                await stream.WriteAsync(file.Bytes, ct);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, target, overwrite: false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new ContentFault(503); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    public MediaContent Open(Guid id)
    {
        var path = PathFor(id);
        try
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new ContentFault(503);
            return new(File.OpenRead(path), "image/png");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new ContentFault(503); }
    }
}
