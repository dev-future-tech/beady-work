using ImageMagick;

namespace BeadyWork.IntegrationTests.Photos;

public class HeicDecodeTests
{
    private static readonly string Fixture =
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "photo-gps.heic");

    [Fact]
    public void Decodes_heic_and_reads_its_location_metadata()
    {
        using var image = new MagickImage(Fixture);

        Assert.Equal(64u, image.Width);
        Assert.Equal(48u, image.Height);
        // The fixture must carry location data so later stripping tests mean something.
        Assert.NotNull(image.GetExifProfile()?.GetValue(ExifTag.GPSLatitude));
    }

    [Fact]
    public void Converts_heic_to_jpeg()
    {
        using var image = new MagickImage(Fixture);

        var jpeg = image.ToByteArray(MagickFormat.Jpeg);

        Assert.Equal([0xFF, 0xD8, 0xFF], jpeg.Take(3).Select(b => (int)b));
    }
}
