using System.Reflection;
using ZXing;
using ZXing.Common;
using ZXing.SkiaSharp;
using ZXing.SkiaSharp.Rendering;
using SkiaSharp;
using AGV.ZXing.Structures;
using ZXing.Datamatrix.Encoder;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace AGV.ZXing
{

    public class ZXingLib : IZXingLib
    {
        // The following barcodes are supported by the decoder: UPC-A, UPC-E, EAN-8, EAN-13, Code 39, Code 93, Code 128, ITF, Codabar, MSI, RSS-14 (all variants), 
        // QR Code, Data Matrix, Aztec and PDF-417.
        // AGV: Maxicode, IMB, and PHARMA_CODE decoders also implemented according to Github... 
        readonly BarcodeFormat[] decoders = [ BarcodeFormat.UPC_A, BarcodeFormat.UPC_E,
                        BarcodeFormat.EAN_8, BarcodeFormat.EAN_13, BarcodeFormat.CODE_39, BarcodeFormat.CODE_93, BarcodeFormat.CODE_128,
                        BarcodeFormat.ITF, BarcodeFormat.CODABAR, BarcodeFormat.MSI, BarcodeFormat.RSS_14, BarcodeFormat.RSS_EXPANDED,
                        BarcodeFormat.QR_CODE, BarcodeFormat.DATA_MATRIX, BarcodeFormat.AZTEC, BarcodeFormat.PDF_417,
                        BarcodeFormat.MAXICODE, BarcodeFormat.IMB ];
        
        // Known issue with MaxiCode reader in DecodeMulti - https://github.com/micjahn/ZXing.Net/issues/479
        readonly BarcodeFormat[] decodersMulti = [ BarcodeFormat.UPC_A, BarcodeFormat.UPC_E,
                        BarcodeFormat.EAN_8, BarcodeFormat.EAN_13, BarcodeFormat.CODE_39, BarcodeFormat.CODE_93, BarcodeFormat.CODE_128,
                        BarcodeFormat.ITF, BarcodeFormat.CODABAR, BarcodeFormat.MSI, BarcodeFormat.RSS_14, BarcodeFormat.RSS_EXPANDED,
                        BarcodeFormat.QR_CODE, BarcodeFormat.DATA_MATRIX, BarcodeFormat.AZTEC, BarcodeFormat.PDF_417,
                        BarcodeFormat.IMB ];

        // The encoder supports the following formats: UPC-A, EAN-8, EAN-13, Code 39, Code 128, ITF, Codabar, Plessey, MSI, QR Code, PDF-417, Aztec, Data Matrix
        readonly BarcodeFormat[] encoders = [ BarcodeFormat.UPC_A,
                    BarcodeFormat.EAN_8, BarcodeFormat.EAN_13, BarcodeFormat.CODE_39, BarcodeFormat.CODE_128,
                    BarcodeFormat.ITF, BarcodeFormat.CODABAR, BarcodeFormat.PLESSEY, BarcodeFormat.MSI,
                    BarcodeFormat.QR_CODE, BarcodeFormat.DATA_MATRIX, BarcodeFormat.AZTEC, BarcodeFormat.PDF_417 ];

        readonly BarcodeFormat[] pureBC = [ BarcodeFormat.CODABAR, BarcodeFormat.CODE_128, BarcodeFormat.CODE_39, BarcodeFormat.CODE_93, BarcodeFormat.CODE_128,
            BarcodeFormat.EAN_8, BarcodeFormat.EAN_13, BarcodeFormat.ITF, BarcodeFormat.RSS_14, BarcodeFormat.RSS_EXPANDED, BarcodeFormat.UPC_A, BarcodeFormat.UPC_E,
            BarcodeFormat.PLESSEY, BarcodeFormat.MSI ];

        private readonly ILogger _logger;

        private const string UTF8 = "UTF-8";

        public ZXingLib(ILogger logger)
        {
            _logger = logger;
        }
        
        public Barcode? Decode(byte[] image, string? formatHint = null, bool detectionImage = false, string? encoding = UTF8)
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.Decode");
            _logger.LogInformation($"Decoding barcode with ZXing.\nImage {0} bytes, formatHint {1}, generate detection image {2}, encoding {3}",
                image.Length, formatHint, detectionImage, encoding);
            
            var reader = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    ReturnCodabarStartEnd = true,
                    TryHarder = true,
                    TryInverted = true,
                    UseCode39RelaxedExtendedMode = true,
                    UseCode39ExtendedMode = true
                }
            };
            
            reader.Options.CharacterSet = encoding ?? UTF8;

            if (formatHint != null && formatHint != "")
            {
                reader.Options.PossibleFormats = [Enum.Parse<BarcodeFormat>(formatHint)];
            }
            else
            {
                reader.Options.PossibleFormats = decoders;
            }
            using SKBitmap img = ImageUtils.Decode(image);
            var result = reader.Decode(img);
            if (result != null)
            {
                _logger.LogInformation($"Barcode decoded: {0}, format: {1}", result.Text, result.BarcodeFormat.ToString());
                return new Barcode(result.Text,
                                    result.RawBytes,
                                    result.BarcodeFormat.ToString(),
                                    ConvertMetadata(result.ResultMetadata),
                                    detectionImage ? GenerateMarksImage(result, img) : null);
            }
            return null;
        }


        public IEnumerable<Barcode>? DecodeMulti(byte[] image, string? formatHint = null, bool detectionImage = false, string? encoding = UTF8)
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.DecodeMulti");
            _logger.LogInformation($"Decoding multiple barcodes with ZXing.\nImage {0} bytes, formatHint {1}, generate detection image {2}, encoding {3}",
                image.Length, formatHint, detectionImage, encoding);

            var reader = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    ReturnCodabarStartEnd = true,
                    TryHarder = true,
                    TryInverted = true,
                    UseCode39RelaxedExtendedMode = true,
                    UseCode39ExtendedMode = true
                }
            };

            reader.Options.CharacterSet = encoding ?? UTF8;

            if (formatHint != null && formatHint != "")
            {
                reader.Options.PossibleFormats = [Enum.Parse<BarcodeFormat>(formatHint)];
            }
            else
            {
                reader.Options.PossibleFormats = decodersMulti;
            }
            using SKBitmap img = ImageUtils.Decode(image);
            var result = reader.DecodeMultiple(img);
            if (result != null)
            {
                _logger.LogInformation($"Barcodes decoded ({0}). Formats: {1}",
                    result.Length, string.Join(", ", Array.ConvertAll(result, r => r.BarcodeFormat.ToString())));
                return Array.ConvertAll(result, r => new Barcode(r.Text,
                                            r.RawBytes,
                                            r.BarcodeFormat.ToString(),
                                            ConvertMetadata(r.ResultMetadata),
                                            detectionImage ? GenerateMarksImage(r, img) : null));
            }

            return null;
        }

        public byte[] Encode(string contents, string format, int width, int height, int margin, bool pureBarcode, bool gS1Format,
        bool noPadding, string? encoding = null, string? ecl = null, int? qRCodeVersion = 0, byte[]? overlayImage = null, 
        string? forceShape = "none", string outputFormat = "PNG")
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.Encode");
            _logger.LogInformation("Encoding barcode with ZXing.\nContent: {0}, format: {1}, width: {2}, height: {3}, margin: {4}, pureBarcode: {5}, GS1Format: {6}, noPadding: {7}, encoding: {8}, ecl: {9}, qRCodeVersion: {10}, overlayImage: {11} bytes, forceShape: {12}, outputFormat: {13}",
                contents, format, width, height, margin, pureBarcode, gS1Format, noPadding, encoding, ecl, qRCodeVersion, overlayImage != null ? overlayImage.Length : 0, forceShape, outputFormat);
            
            var bcFormat = Enum.Parse<BarcodeFormat>(format);
            if ((bcFormat == BarcodeFormat.EAN_13 || bcFormat == BarcodeFormat.UPC_A) && (margin < 6))
            {
                _logger.LogError("EAN-13 and UPC-A codes should have a margin greater than 6 to ensure barcode can be scanned properly.");
                throw new Exception("EAN-13 and UPC-A codes should have a margin greater than 6 to ensure barcode can be scanned properly.");
            }

            var options = new EncodingOptions
            {
                Width = width,
                Height = height,
                Margin = margin,
                PureBarcode = pureBarcode,
                GS1Format = gS1Format,
                NoPadding = noPadding,
            };

            if (encoding != null && encoding != "")
                options.Hints.Add(EncodeHintType.CHARACTER_SET, encoding);

            if (ecl != null && ecl != "")
                options.Hints.Add(EncodeHintType.ERROR_CORRECTION, ecl);

            if (bcFormat == BarcodeFormat.QR_CODE && qRCodeVersion != null && qRCodeVersion != 0)
                options.Hints.Add(EncodeHintType.QR_VERSION, qRCodeVersion);

            if (bcFormat == BarcodeFormat.DATA_MATRIX && forceShape != null)
            {
                options.Hints.Add(EncodeHintType.DATA_MATRIX_SHAPE, forceShape == "square" ? SymbolShapeHint.FORCE_SQUARE : forceShape == "rectangle" ? SymbolShapeHint.FORCE_RECTANGLE : SymbolShapeHint.FORCE_NONE);
            }

            var writer = new BarcodeWriterGeneric { Format = bcFormat, Options = options };
            var barcode = writer.Encode(contents);
            var render = new SKBitmapRenderer();
            // The label (if any) is drawn below with the OCR-B font, so the renderer must not add its own text.
            SKBitmap image = render.Render(barcode, bcFormat, contents, new EncodingOptions { PureBarcode = true });
            _logger.LogInformation("Barcode image generated. Size: {0}x{1}", image.Width, image.Height);

            if (bcFormat == BarcodeFormat.QR_CODE && overlayImage != null && overlayImage.Length != 0)
            {
                using SKBitmap overlay = ImageUtils.Decode(overlayImage);
                _logger.LogInformation("Adding overlay to QR code. Overlay size: {0}x{1}, QR code size: {2}x{3}", overlay.Width, overlay.Height, image.Width, image.Height);

                //Check overlay coverage on top of QR code. Too much may lead to barcode not being readable.
                var ratio = (overlay.Width * overlay.Height) / (image.Width * image.Height * 1.0);
                /*7% (L), 15 % (M), 25% (Q), 30% (H) of error correction where a error correction of level H should result in a QRCode that is still valid even when it's 30% obscured */
                if (ecl == "H" && ratio > 0.3)
                    throw new Exception("With ErrorCorrectionLevel.H the maximum overlap of the QR code is 30%. Choose a smaller overlay image.");
                if (ecl == "Q" && ratio > 0.25)
                    throw new Exception("With ErrorCorrectionLevel.Q the maximum overlap of the QR code is 25%. Choose a smaller overlay image or a higher error correction level.");
                if (ecl == "M" && ratio > 0.15)
                    throw new Exception("With ErrorCorrectionLevel.M the maximum overlap of the QR code is 15%. Choose a smaller overlay image or a higher error correction level.");
                if (ecl == "L" && ratio > 0.07)
                    throw new Exception("With ErrorCorrectionLevel.L the maximum overlap of the QR code is 7%. Choose a smaller overlay image or a higher error correction level.");

                ImageUtils.DrawCentered(image, overlay, 0.8f);
            }

            if (!pureBarcode && pureBC.Contains(bcFormat))
            {
                _logger.LogInformation("Adding text below the barcode.");
                using Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("AGV.ZXing.resources.OCRB Regular.ttf");

                if (s != null)
                {
                    using var typeface = SKTypeface.FromStream(s);
                    using var font = new SKFont(typeface, 12);
                    var textTop = image.Height + 4;
                    var padded = ImageUtils.PadBottom(image, (int)(font.Size + 4));
                    image.Dispose();
                    image = padded;
                    ImageUtils.DrawCenteredText(image, contents, font, textTop);
                }
            }

            using (image)
            {
                try
                {
                    return ImageUtils.Encode(image, outputFormat);
                }
                catch (Exception e)
                {
                    _logger.LogError("Unable to encode image as {0}: {1}", outputFormat, e.Message);
                    throw;
                }
            }
        }

        public byte[] EncodeCalendarEvent(CalendarEvent calendarEvent, int size, byte[]? overlayImage = null, string outputFormat = "PNG")
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.EncodeCalendarEvent");
            _logger.LogInformation("Encoding calendar event with ZXing.\nCalendar Event: {0}", calendarEvent.ToString());
            return Encode(calendarEvent.ToString(), "QR_CODE", size, size, 0, true, false, true, UTF8, null, null, overlayImage, outputFormat: outputFormat);
        }

        public byte[] EncodeContact(Contact contact, bool isMeCard, int size, byte[]? overlayImage = null, string outputFormat = "PNG")
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.EncodeContact");
            _logger.LogInformation("Encoding contact with ZXing.\nContact: {0}", isMeCard?contact.ToMeCardString():contact.ToVCardString());
            return Encode(isMeCard ? contact.ToMeCardString() : contact.ToVCardString(), "QR_CODE", size, size, 0, true, false, true, UTF8, null, null, overlayImage, outputFormat: outputFormat);
        }

        public byte[] EncodeEmail(string email, int size, byte[]? overlayImage = null, string outputFormat = "PNG")
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.EncodeEmail");
            _logger.LogInformation("Encoding email with ZXing.\nEmail: {email}", email);
            return Encode($"mailto:{email}", "QR_CODE", size, size, 0, true, false, true, UTF8, null, null, overlayImage, outputFormat: outputFormat);
        }

        public byte[] EncodeLocation(string latitude, string longitude, int size, byte[]? overlayImage = null, string outputFormat = "PNG")
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.EncodeLocation");
            _logger.LogInformation($"Encoding location with ZXing.\nLatitude: {latitude}, Longitude: {longitude}", latitude, longitude);
            return Encode($"geo:{latitude},{longitude}", "QR_CODE", size, size, 0, true, false, true, UTF8, null, null, overlayImage, outputFormat: outputFormat);
        }

        public byte[] EncodePhoneNumber(string phoneNumber, bool isFacetime, int size, byte[]? overlayImage = null, string outputFormat = "PNG")
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.EncodePhoneNumber");
            _logger.LogInformation($"Encoding phone number with ZXing.\nPhone Number: {phoneNumber}, isFacetime: {isFacetime}", phoneNumber, isFacetime);
            return Encode(isFacetime ? $"facetime:{phoneNumber}" : $"tel:{phoneNumber}", "QR_CODE", size, size, 0, true, false, true, UTF8, null, null, overlayImage, outputFormat: outputFormat);
        }

        public byte[] EncodeSMS(string phoneNumber, string message, int size, byte[]? overlayImage = null, string outputFormat = "PNG")
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.EncodeSMS");
            _logger.LogInformation($"Encoding SMS with ZXing.\nPhone Number: {phoneNumber}, Message: {message}", phoneNumber, message);
            return Encode($"smsto:{phoneNumber}:{message}", "QR_CODE", size, size, 0, true, false, true, UTF8, null, null, overlayImage, outputFormat: outputFormat);
        }

        public byte[] EncodeWifi(Wifi wifi, int size, byte[]? overlayImage = null, string outputFormat = "PNG")
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.EncodeWifi");
            _logger.LogInformation($"Encoding WiFi with ZXing.\nWiFi: {wifi.ToString()}", wifi.ToString());
            return Encode(wifi.ToString(), "QR_CODE", size, size, 0, true, false, true, UTF8, null, null, overlayImage, outputFormat: outputFormat);
        }

        protected static Metadata[] ConvertMetadata(IDictionary<ResultMetadataType, object> metadata)
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.ConvertMetadata");
            var l = new List<Metadata>(metadata.Count);
            foreach (var m in metadata)
            {
                var r = new Metadata
                {
                    Key = Enum.GetName(typeof(ResultMetadataType), m.Key) ?? "",
                    Value = System.Text.Json.JsonSerializer.Serialize(m.Value)
                };
                l.Add(r);
            }
            return [.. l];
        }

        protected static byte[]? GenerateMarksImage(Result result, SKBitmap source)
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.GenerateMarksImage");
            if (result.ResultPoints.Length > 1)
            {
                // Work on a copy so the decoded image is left untouched.
                SKBitmap img = source.Copy();
                try
                {
                    var rotated = false;
                    // Rotate if needed
                    if (result.ResultMetadata.TryGetValue(ResultMetadataType.ORIENTATION, out var orientation)
                        && Int32.TryParse(orientation?.ToString(), out int angle))
                    {
                        var r = ImageUtils.Rotate(img, -angle);
                        img.Dispose();
                        img = r;
                        rotated = true;
                    }
                    else
                    {
                        angle = 0;
                    }

                    var points = result.ResultPoints.Select(x => new SKPoint(x.X, x.Y)).ToList();
                    ImageUtils.DrawMarks(img, points);

                    if (rotated)
                    {
                        var r = ImageUtils.Rotate(img, angle);
                        img.Dispose();
                        img = r;
                    }

                    return ImageUtils.Encode(img, "png");
                }
                finally
                {
                    img.Dispose();
                }
            }
            return null;
        }

        public string[] Encoders()
        {
            using var activity = Activity.Current?.Source.StartActivity("ZXing.Encoders");
            _logger.LogInformation("Getting supported encoders from ZXing.\nEncoders: {encoders}", Array.ConvertAll(encoders, x => x.ToString()));
            return Array.ConvertAll(encoders, x => x.ToString());
        }

    }

    public static class StringExtension
    {        
        public static string EncodeQRCode(this string s)
        {
            return s.Replace(",", @"\,").Replace(";", @"\;").ReplaceLineEndings(@"\n").Replace(@"\", @"\\").Replace(@"""", @"\""").Replace(":", @"\:");
        }
    }

}