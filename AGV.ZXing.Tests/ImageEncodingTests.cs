using System;
using System.Collections.Generic;
using System.Linq;
using SkiaSharp;

namespace AGV.ZXing.Tests
{
    [TestFixture]
    public class ImageEncodingTests
    {
        private readonly ZXingLib z = Tests.zxing;
        private readonly byte[] overlay = Utils.LoadResource("AGV.ZXing.Tests.resources.osring.png");

        // The hand-written BMP and GIF encoders must be lossless for images with up to 256 colors,
        // so the decoded pixels have to match the PNG output exactly.
        [Test(Description = "BMP and GIF output matches the PNG output pixel by pixel")]
        [TestCase("bmp", 330)]
        [TestCase("gif", 330)]
        [TestCase("bmp", 1200)]
        [TestCase("gif", 1200)] // large enough to fill and reset the GIF LZW dictionary
        [Category("ImageFormat")]
        public void TestLosslessFormats(string format, int size)
        {
            var contents = string.Join(' ', Enumerable.Range(0, 40).Select(i => $"https://www.outsystems.com/{i}"));
            var png = z.Encode(contents, "QR_CODE", size, size, 2, true, false, true, "UTF-8", null, null, null, null, "png");
            var other = z.Encode(contents, "QR_CODE", size, size, 2, true, false, true, "UTF-8", null, null, null, null, format);

            using var expected = SKBitmap.Decode(png);
            using var actual = SKBitmap.Decode(other);
            Assert.That(actual, Is.Not.Null, $"{format} output could not be decoded");
            Assert.That((actual.Width, actual.Height), Is.EqualTo((expected.Width, expected.Height)));
            Assert.That(actual.Pixels.Select(p => (p.Red, p.Green, p.Blue)),
                Is.EqualTo(expected.Pixels.Select(p => (p.Red, p.Green, p.Blue))));
        }

        [Test(Description = "GIF output with a colored overlay (more than 256 colors) can still be read")]
        [Category("ImageFormat")]
        public void TestGifWithOverlay()
        {
            var bytes = z.Encode("https://www.outsystems.com", "QR_CODE", 330, 330, 0, true, false, true, "UTF-8", "H", null, overlay, null, "gif");
#if DEBUG
            File.WriteAllBytes("output/imageformat/overlay.gif", bytes);
#endif
            var barcode = z.Decode(bytes, "QR_CODE");
            Assert.That(barcode, Is.Not.Null);
            Assert.That(barcode.GetValueOrDefault().Value, Is.EqualTo("https://www.outsystems.com"));
        }

        [Test(Description = "Barcode label is drawn below the barcode")]
        [Category("BarcodeLabel")]
        public void TestLabelAddsSpaceAndText()
        {
            var withoutLabel = z.Encode("0123456789045678", "CODE_128", 300, 100, 10, true, false, false, "UTF-8", null, null, null, null);
            var withLabel = z.Encode("0123456789045678", "CODE_128", 300, 100, 10, false, false, false, "UTF-8", null, null, null, null);
            using var a = SKBitmap.Decode(withoutLabel);
            using var b = SKBitmap.Decode(withLabel);

            Assert.That(b.Width, Is.EqualTo(a.Width));
            Assert.That(b.Height, Is.GreaterThan(a.Height));

            // Something dark must have been drawn in the padded area below the barcode.
            var hasInk = false;
            for (int y = a.Height; y < b.Height && !hasInk; y++)
                for (int x = 0; x < b.Width && !hasInk; x++)
                    hasInk = b.GetPixel(x, y).Red < 128;
            Assert.That(hasInk, Is.True, "Expected label text below the barcode");
        }

        [Test(Description = "Detection image is a PNG with the same size as the input")]
        [Category("Decode")]
        public void TestDetectionImage()
        {
            var input = Utils.LoadResource("AGV.ZXing.Tests.resources.qrcode.png");
            var barcode = z.Decode(input, "QR_CODE", true);
            Assert.That(barcode, Is.Not.Null);
            var marks = barcode.GetValueOrDefault().DetectedBarcode;
            Assert.That(marks, Is.Not.Null);

            using var original = SKBitmap.Decode(input);
            using var detection = SKBitmap.Decode(marks);
            Assert.That((detection.Width, detection.Height), Is.EqualTo((original.Width, original.Height)));
            // The marks are lime green and must be present in the detection image but not in the original.
            Assert.That(detection.Pixels.Count(IsGreen), Is.GreaterThan(original.Pixels.Count(IsGreen)));
#if DEBUG
            File.WriteAllBytes("output/decoded/detection_qrcode.png", marks);
#endif
        }

        // Regression test: the QR helpers used to pass the output format in the wrong parameter, so they always produced PNG.
        [Test(Description = "QR code helpers honor the requested output format")]
        [TestCase("gif", "GIF8")]
        [TestCase("bmp", "BM")]
        [TestCase("jpg", "\u00ff\u00d8")]
        [TestCase("png", "\u0089PNG")]
        [Category("QRCode")]
        public void TestQrHelpersHonorOutputFormat(string format, string magic)
        {
            var now = new DateTime(2023, 4, 11, 18, 0, 0, DateTimeKind.Utc);
            var outputs = new Dictionary<string, byte[]>
            {
                ["CalendarEvent"] = z.EncodeCalendarEvent(new Structures.CalendarEvent("Event", false, now, now.AddMinutes(30), "Room", "", "PUBLIC", "", 5, true), 200, null, format),
                ["Contact"] = z.EncodeContact(new Structures.Contact("Jane Doe", new Structures.ComposedName("Jane", "Doe"), "ACME", "", "", "", "", "", "", "www.ac.me", ""), false, 200, null, format),
                ["Email"] = z.EncodeEmail("jane@acme.com", 200, null, format),
                ["Location"] = z.EncodeLocation("38.7", "-9.1", 200, null, format),
                ["PhoneNumber"] = z.EncodePhoneNumber("555123", false, 200, null, format),
                ["SMS"] = z.EncodeSMS("555123", "hi", 200, null, format),
                ["Wifi"] = z.EncodeWifi(new Structures.Wifi("ssid", "pwd", "WPA", false, "", "", "", ""), 200, null, format),
            };

            foreach (var (name, bytes) in outputs)
            {
                var header = new string(bytes.Take(magic.Length).Select(b => (char)b).ToArray());
                Assert.That(header, Is.EqualTo(magic), $"Encode{name} did not honor output format {format}");
            }
        }

        [Test(Description = "Data that is not a supported image is rejected with a clear error")]
        [Category("Decode")]
        public void TestDecodeInvalidImage()
        {
            Assert.Throws<InvalidDataException>(() => z.Decode([1, 2, 3, 4, 5, 6, 7, 8], "QR_CODE"));
            Assert.Throws<InvalidDataException>(() => z.DecodeMulti([1, 2, 3, 4, 5, 6, 7, 8], "QR_CODE"));
        }

        private static bool IsGreen(SKColor c) => c.Green > 150 && c.Red < 100 && c.Blue < 100;
    }
}
