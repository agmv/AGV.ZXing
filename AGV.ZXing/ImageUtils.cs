using SkiaSharp;

namespace AGV.ZXing
{
    /// <summary>
    /// Image helpers built on SkiaSharp (MIT).
    /// </summary>
    internal static class ImageUtils
    {
        public static SKBitmap Decode(byte[] data)
        {
            SKBitmap? bitmap;
            try
            {
                // Depending on the input, Skia either returns null or throws when it does not recognise the format.
                bitmap = SKBitmap.Decode(data);
            }
            catch (ArgumentNullException)
            {
                bitmap = null;
            }
            return bitmap ?? throw new InvalidDataException("The provided data is not a supported image.");
        }

        /// <summary>Returns a copy of the bitmap rotated clockwise by the given angle, on a canvas that fits the result.</summary>
        public static SKBitmap Rotate(SKBitmap source, float degrees)
        {
            var rad = degrees * Math.PI / 180.0;
            var cos = Math.Abs(Math.Cos(rad));
            var sin = Math.Abs(Math.Sin(rad));
            var w = (int)Math.Round(source.Width * cos + source.Height * sin);
            var h = (int)Math.Round(source.Width * sin + source.Height * cos);

            var result = new SKBitmap(w, h, source.ColorType, source.AlphaType);
            using var canvas = new SKCanvas(result);
            canvas.Clear(SKColors.Transparent);
            canvas.Translate(w / 2f, h / 2f);
            canvas.RotateDegrees(degrees);
            canvas.DrawBitmap(source, -source.Width / 2f, -source.Height / 2f, SKSamplingOptions.Default, null);
            return result;
        }

        /// <summary>Returns a new bitmap with extra white space added below the source.</summary>
        public static SKBitmap PadBottom(SKBitmap source, int extraHeight)
        {
            var result = new SKBitmap(source.Width, source.Height + extraHeight, source.ColorType, source.AlphaType);
            using var canvas = new SKCanvas(result);
            canvas.Clear(SKColors.White);
            canvas.DrawBitmap(source, 0, 0, SKSamplingOptions.Default, null);
            return result;
        }

        /// <summary>Draws the overlay centered on the bitmap with the given opacity.</summary>
        public static void DrawCentered(SKBitmap target, SKBitmap overlay, float opacity)
        {
            using var canvas = new SKCanvas(target);
            using var paint = new SKPaint { Color = SKColors.White.WithAlpha((byte)(opacity * 255)) };
            canvas.DrawBitmap(overlay, (target.Width - overlay.Width) / 2f, (target.Height - overlay.Height) / 2f, SKSamplingOptions.Default, paint);
        }

        /// <summary>Draws the text horizontally centered, with its top edge at the given y coordinate.</summary>
        public static void DrawCenteredText(SKBitmap target, string text, SKFont font, float top)
        {
            using var canvas = new SKCanvas(target);
            using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
            var width = font.MeasureText(text);
            // DrawText positions the baseline, so move down by the font ascent.
            canvas.DrawText(text, target.Width / 2f - width / 2f, top - font.Metrics.Ascent, SKTextAlign.Left, font, paint);
        }

        public static void DrawMarks(SKBitmap target, IReadOnlyList<SKPoint> points)
        {
            using var canvas = new SKCanvas(target);
            using var paint = new SKPaint
            {
                Color = SKColors.LimeGreen,
                StrokeWidth = 2,
                Style = SKPaintStyle.Stroke,
                IsAntialias = true
            };

            switch (points.Count)
            {
                case 2:
                    canvas.DrawLine(points[0], points[1], paint);
                    break;
                case 4:
                    for (int i = 0; i < 4; i++)
                        canvas.DrawLine(points[i], points[(i + 1) % 4], paint);
                    break;
                default:
                    if (points.Count % 2 == 0)
                    {
                        for (int i = 0; i < points.Count; i += 2)
                            canvas.DrawLine(points[i], points[i + 1], paint);
                    }
                    break;
            }
        }

        public static byte[] Encode(SKBitmap bitmap, string format)
        {
            switch (format.ToLowerInvariant())
            {
                case "png": return EncodeWithSkia(bitmap, SKEncodedImageFormat.Png);
                case "jpg": return EncodeWithSkia(bitmap, SKEncodedImageFormat.Jpeg);
                case "webp": return EncodeWithSkia(bitmap, SKEncodedImageFormat.Webp);
                // Skia can decode BMP and GIF but has no encoders for them.
                case "bmp": return EncodeBmp(bitmap);
                case "gif": return EncodeGif(bitmap);
                default: throw new Exception("Unsupported format");
            }
        }

        private static byte[] EncodeWithSkia(SKBitmap bitmap, SKEncodedImageFormat format)
        {
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(format, 75) ?? throw new NotSupportedException($"Encoding to {format} is not supported.");
            return data.ToArray();
        }

        /// <summary>Transparent pixels are flattened onto white, since neither BMP (as written here) nor this GIF writer keep alpha.</summary>
        private static SKColor Flatten(SKColor c)
        {
            if (c.Alpha == 255) return c;
            int a = c.Alpha;
            return new SKColor(
                (byte)((c.Red * a + 255 * (255 - a)) / 255),
                (byte)((c.Green * a + 255 * (255 - a)) / 255),
                (byte)((c.Blue * a + 255 * (255 - a)) / 255));
        }

        /// <summary>Writes an uncompressed 24-bit BMP.</summary>
        private static byte[] EncodeBmp(SKBitmap bitmap)
        {
            int w = bitmap.Width, h = bitmap.Height;
            int stride = (w * 3 + 3) & ~3;
            int imageSize = stride * h;
            using var ms = new MemoryStream(54 + imageSize);
            using var bw = new BinaryWriter(ms);

            bw.Write((byte)'B'); bw.Write((byte)'M');
            bw.Write(54 + imageSize);   // file size
            bw.Write(0);                // reserved
            bw.Write(54);               // pixel data offset
            bw.Write(40);               // BITMAPINFOHEADER size
            bw.Write(w);
            bw.Write(h);                // positive height: rows stored bottom-up
            bw.Write((short)1);         // planes
            bw.Write((short)24);        // bits per pixel
            bw.Write(0);                // BI_RGB
            bw.Write(imageSize);
            bw.Write(2835); bw.Write(2835); // 72 DPI
            bw.Write(0); bw.Write(0);   // palette colors

            var pixels = bitmap.Pixels;
            var row = new byte[stride];
            for (int y = h - 1; y >= 0; y--)
            {
                for (int x = 0; x < w; x++)
                {
                    var c = Flatten(pixels[y * w + x]);
                    row[x * 3] = c.Blue;
                    row[x * 3 + 1] = c.Green;
                    row[x * 3 + 2] = c.Red;
                }
                bw.Write(row);
            }
            return ms.ToArray();
        }

        /// <summary>
        /// Writes a single-frame GIF. Images with up to 256 distinct colors (e.g. barcodes) are stored exactly;
        /// richer images are reduced to a fixed 3-3-2 bit RGB palette.
        /// </summary>
        private static byte[] EncodeGif(SKBitmap bitmap)
        {
            int w = bitmap.Width, h = bitmap.Height;
            var pixels = bitmap.Pixels;
            var indices = new byte[w * h];
            var palette = new List<SKColor>();
            var lookup = new Dictionary<uint, byte>();
            var exact = true;

            for (int i = 0; i < pixels.Length && exact; i++)
            {
                var c = Flatten(pixels[i]);
                uint key = (uint)((c.Red << 16) | (c.Green << 8) | c.Blue);
                if (!lookup.TryGetValue(key, out var idx))
                {
                    if (palette.Count == 256) { exact = false; break; }
                    idx = (byte)palette.Count;
                    palette.Add(c);
                    lookup[key] = idx;
                }
                indices[i] = idx;
            }

            if (!exact)
            {
                palette.Clear();
                for (int i = 0; i < 256; i++)
                    palette.Add(new SKColor((byte)(((i >> 5) & 7) * 255 / 7), (byte)(((i >> 2) & 7) * 255 / 7), (byte)((i & 3) * 255 / 3)));
                for (int i = 0; i < pixels.Length; i++)
                {
                    var c = Flatten(pixels[i]);
                    indices[i] = (byte)((c.Red & 0xE0) | ((c.Green & 0xE0) >> 3) | (c.Blue >> 6));
                }
            }

            int bits = 1;
            while ((1 << bits) < palette.Count) bits++;
            bits = Math.Max(bits, 2);

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            bw.Write("GIF89a"u8);
            bw.Write((ushort)w);
            bw.Write((ushort)h);
            bw.Write((byte)(0x80 | ((bits - 1) << 4) | (bits - 1))); // global color table present
            bw.Write((byte)0);  // background color index
            bw.Write((byte)0);  // pixel aspect ratio
            for (int i = 0; i < (1 << bits); i++)
            {
                var c = i < palette.Count ? palette[i] : SKColors.Black;
                bw.Write(c.Red); bw.Write(c.Green); bw.Write(c.Blue);
            }

            bw.Write((byte)0x2C); // image descriptor
            bw.Write((ushort)0); bw.Write((ushort)0);
            bw.Write((ushort)w); bw.Write((ushort)h);
            bw.Write((byte)0);

            bw.Write((byte)bits); // LZW minimum code size
            WriteLzw(bw, indices, bits);
            bw.Write((byte)0);    // block terminator
            bw.Write((byte)0x3B); // trailer
            return ms.ToArray();
        }

        private static void WriteLzw(BinaryWriter bw, byte[] indices, int minCodeSize)
        {
            int clear = 1 << minCodeSize, eoi = clear + 1;
            int codeSize = minCodeSize + 1, next = eoi + 1;
            var dict = new Dictionary<int, int>();
            var block = new byte[255];
            int blockLen = 0;
            uint acc = 0;
            int accBits = 0;

            void FlushByte(byte b)
            {
                block[blockLen++] = b;
                if (blockLen == 255)
                {
                    bw.Write((byte)255);
                    bw.Write(block, 0, 255);
                    blockLen = 0;
                }
            }
            void Emit(int code)
            {
                acc |= (uint)code << accBits;
                accBits += codeSize;
                while (accBits >= 8)
                {
                    FlushByte((byte)acc);
                    acc >>= 8;
                    accBits -= 8;
                }
            }

            Emit(clear);
            int prefix = indices[0];
            for (int i = 1; i < indices.Length; i++)
            {
                int k = indices[i];
                int key = (prefix << 8) | k;
                if (dict.TryGetValue(key, out var code))
                {
                    prefix = code;
                    continue;
                }

                Emit(prefix);
                if (next < 4096)
                {
                    dict[key] = next++;
                    // The decoder runs one entry behind the encoder, so grow the code size
                    // once the entry that needs the extra bit has been created.
                    if (next > (1 << codeSize) && codeSize < 12)
                        codeSize++;
                }
                else
                {
                    Emit(clear);
                    dict.Clear();
                    next = eoi + 1;
                    codeSize = minCodeSize + 1;
                }
                prefix = k;
            }

            Emit(prefix);
            Emit(eoi);
            if (accBits > 0) FlushByte((byte)acc);
            if (blockLen > 0)
            {
                bw.Write((byte)blockLen);
                bw.Write(block, 0, blockLen);
            }
        }
    }
}
