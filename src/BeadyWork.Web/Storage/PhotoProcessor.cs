using ImageMagick;

namespace BeadyWork.Web.Storage;

public record ProcessedPhoto(byte[] Content, string ContentType);

public class PhotoRejectedException(string message) : Exception(message);

public sealed class PhotoProcessor : IDisposable
{
    public const int MaximumBytes = 10 * 1024 * 1024;
    private const string Unsupported = "The photo must be a JPEG, PNG or HEIC image.";

    private readonly SemaphoreSlim _slots = new(2);

    static PhotoProcessor()
    {
        ResourceLimits.Memory = 512UL * 1024 * 1024;
        ResourceLimits.Width = 12_000;
        ResourceLimits.Height = 12_000;
    }

    /// <summary>Checks the image, applies its orientation and removes all metadata, including location.</summary>
    public async Task<ProcessedPhoto> ProcessAsync(byte[] original, CancellationToken cancel)
    {
        if (original.Length > MaximumBytes)
        {
            throw new PhotoRejectedException("The photo must be 10 MB or smaller.");
        }

        // Decide the format from the content, so no other image decoder is ever run.
        var format = Detect(original) ?? throw new PhotoRejectedException(Unsupported);

        await _slots.WaitAsync(cancel);
        try
        {
            return await Task.Run(() => Convert(original, format), cancel);
        }
        finally
        {
            _slots.Release();
        }
    }

    public void Dispose() => _slots.Dispose();

    private static ProcessedPhoto Convert(byte[] original, MagickFormat format)
    {
        try
        {
            using var image = new MagickImage(original, new MagickReadSettings { Format = format });
            image.AutoOrient();
            if (image.GetColorProfile() is not null)
            {
                image.TransformColorSpace(ColorProfiles.SRGB);
            }

            image.Strip();
            var png = format == MagickFormat.Png;
            if (!png)
            {
                image.Quality = 85;
            }

            return new ProcessedPhoto(
                image.ToByteArray(png ? MagickFormat.Png : MagickFormat.Jpeg), png ? "image/png" : "image/jpeg");
        }
        catch (MagickException)
        {
            throw new PhotoRejectedException("The photo could not be read. It may be damaged or too large.");
        }
    }

    private static MagickFormat? Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return MagickFormat.Jpeg;
        }

        if (bytes.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return MagickFormat.Png;
        }

        if (bytes.Length > 12 && bytes[4..8].SequenceEqual("ftyp"u8))
        {
            var brand = System.Text.Encoding.ASCII.GetString(bytes[8..12]);
            if (brand is "heic" or "heix" or "heim" or "heis" or "hevc" or "mif1" or "msf1")
            {
                return MagickFormat.Heic;
            }
        }

        return null;
    }
}
