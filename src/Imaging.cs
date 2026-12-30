using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ImageFit
{
    internal sealed class ImageProblem : Exception
    {
        public ImageProblem(string messageKey) : base(messageKey) { }
    }

    internal sealed class Recipe
    {
        public int Mode, Width, Height, Turns, Quality, MaxKb;
        public bool Jpeg, KeepDpi;
    }

    internal sealed class Preview
    {
        public byte[] Bytes;
        public int Width, Height;
        public BitmapSource Thumbnail;
    }

    internal static class Imaging
    {
        internal const int MaxSide = 16384;
        internal const int MaxPixels = 24000000;
        private const long MaxFile = 32L * 1024 * 1024;

        internal static bool ValidSize(int w, int h)
        {
            return w > 0 && h > 0 && w <= MaxSide && h <= MaxSide && (long)w * h <= MaxPixels;
        }

        private static uint Big32(byte[] data, int at)
        {
            return ((uint)data[at] << 24) | ((uint)data[at + 1] << 16) |
                   ((uint)data[at + 2] << 8) | data[at + 3];
        }

        // PNG eXIf stores a TIFF header. Read just the orientation in IFD0.
        private static int TiffOrientation(byte[] tag)
        {
            if (tag.Length < 8) return 1;
            bool little = tag[0] == 73 && tag[1] == 73;
            if (!little && (tag[0] != 77 || tag[1] != 77)) return 1;
            Func<int, int> word = i => little ? tag[i] | (tag[i+1] << 8) : (tag[i] << 8) | tag[i+1];
            Func<int, uint> number = i => little ? (uint)word(i) | ((uint)word(i+2) << 16) : Big32(tag, i);
            uint offset = number(4);
            if (word(2) != 42 || offset < 8 || offset > tag.Length - 2) return 1;
            int count = word((int)offset), start = (int)offset + 2;
            for (int i = 0; i < count && start + 12 <= tag.Length; i++, start += 12)
                if (word(start) == 274 && word(start+2) == 3 && number(start+4) == 1)
                    return word(start+8);
            return 1;
        }

        private static int InspectPng(Stream stream)
        {
            var header = new byte[8];
            int orientation = 1;
            stream.Position = 8;
            using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
            {
                while (stream.Position < stream.Length)
                {
                    if (reader.Read(header, 0, 8) != 8) throw new ImageProblem("invalid");
                    uint length = Big32(header, 0);
                    if ((long)length + 4 > stream.Length - stream.Position) throw new ImageProblem("invalid");
                    string chunk = System.Text.Encoding.ASCII.GetString(header, 4, 4);
                    if (chunk == "acTL") throw new ImageProblem("animated");
                    if (chunk == "eXIf" && length <= 65536)
                        orientation = TiffOrientation(reader.ReadBytes((int)length));
                    else stream.Seek(length, SeekOrigin.Current);
                    stream.Seek(4, SeekOrigin.Current);
                    if (chunk == "IEND") return orientation;
                }
            }
            throw new ImageProblem("invalid");
        }

        private static BitmapSource Transform(BitmapSource source, Transform transform)
        {
            return transform.Value.IsIdentity ? source : new TransformedBitmap(source, transform);
        }

        private static BitmapSource Orient(BitmapSource source, int orientation)
        {
            // WPF normalizes the transformed bounds to the bitmap origin.
            var matrices = new[] {
                Matrix.Identity, new Matrix(-1,0,0,1,0,0), new Matrix(-1,0,0,-1,0,0),
                new Matrix(1,0,0,-1,0,0), new Matrix(0,1,1,0,0,0), new Matrix(0,1,-1,0,0,0),
                new Matrix(0,-1,-1,0,0,0), new Matrix(0,-1,1,0,0,0)
            };
            return orientation < 1 || orientation > 8 ? source :
                Transform(source, new MatrixTransform(matrices[orientation - 1]));
        }

        private static BitmapSource Resize(BitmapSource source, Recipe recipe)
        {
            if (recipe.Mode == 0) return source;
            int w = source.PixelWidth, h = source.PixelHeight;
            int targetW = recipe.Width, targetH = recipe.Height;
            if (recipe.Mode == 1)
            {
                double scale = Math.Min(1, Math.Min((double)targetW / w, (double)targetH / h));
                targetW = Math.Max(1, (int)Math.Round(w * scale));
                targetH = Math.Max(1, (int)Math.Round(h * scale));
            }
            else
            {
                int cropW = Math.Min(w, Math.Max(1, (int)Math.Round((double)h * targetW / targetH)));
                int cropH = Math.Min(h, Math.Max(1, (int)Math.Round((double)w * targetH / targetW)));
                source = new CroppedBitmap(source, new Int32Rect((w-cropW)/2, (h-cropH)/2, cropW, cropH));
            }
            return Transform(source, new ScaleTransform((double)targetW / source.PixelWidth,
                                                         (double)targetH / source.PixelHeight));
        }

        private static double Dpi(double value)
        {
            return value >= 1 && value <= 1200 ? value : 96;
        }

        internal static Preview Render(string path, Recipe recipe)
        {
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (file.Length > MaxFile) throw new ImageProblem("large");
                var signature = new byte[8];
                if (file.Read(signature, 0, 8) != 8) throw new ImageProblem("invalid");
                bool png = signature.SequenceEqual(new byte[] {137,80,78,71,13,10,26,10});
                bool jpeg = signature[0] == 255 && signature[1] == 216 && signature[2] == 255;
                if (signature[0] == 'G' && signature[1] == 'I' && signature[2] == 'F')
                    throw new ImageProblem("gif");
                if (!png && !jpeg) throw new ImageProblem("invalid");
                int orientation = png ? InspectPng(file) : 1;
                file.Position = 0;
                const BitmapCreateOptions options = BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile;
                BitmapDecoder decoder = png
                    ? (BitmapDecoder)new PngBitmapDecoder(file, options, BitmapCacheOption.OnDemand)
                    : new JpegBitmapDecoder(file, options, BitmapCacheOption.OnDemand);
                var frame = decoder.Frames[0];
                if (!ValidSize(frame.PixelWidth, frame.PixelHeight)) throw new ImageProblem("large");
                if (jpeg && frame.Metadata is BitmapMetadata)
                {
                    var tag = ((BitmapMetadata)frame.Metadata).GetQuery("/app1/ifd/{ushort=274}");
                    if (tag is ushort) orientation = (ushort)tag;
                }
                BitmapSource rotated = Transform(Orient(frame, orientation), new RotateTransform(90 * recipe.Turns));
                BitmapSource sized = Resize(rotated, recipe);
                int w = sized.PixelWidth, h = sized.PixelHeight;
                if (!ValidSize(w, h)) throw new ImageProblem("large");
                var rgba = new FormatConvertedBitmap(sized, PixelFormats.Bgra32, null, 0);
                var pixels = new byte[w * h * 4];
                rgba.CopyPixels(pixels, w * 4, 0);
                if (recipe.Jpeg)
                {
                    for (int i = 0; i < pixels.Length; i += 4)
                    {
                        int alpha = pixels[i+3];
                        for (int k = 0; k < 3; k++)
                            pixels[i+k] = (byte)((pixels[i+k] * alpha + 255 * (255-alpha) + 127) / 255);
                        pixels[i+3] = 255;
                    }
                }
                bool swap = (orientation >= 5 && orientation <= 8) ^ (recipe.Turns % 2 == 1);
                double dx = recipe.KeepDpi ? Dpi(swap ? frame.DpiY : frame.DpiX) : 96;
                double dy = recipe.KeepDpi ? Dpi(swap ? frame.DpiX : frame.DpiY) : 96;
                var clean = BitmapSource.Create(w, h, dx, dy, PixelFormats.Bgra32, null, pixels, w * 4);
                byte[] encodedBytes;
                if (recipe.Jpeg)
                {
                    Func<int, byte[]> encodeJpeg = q => {
                        var enc = new JpegBitmapEncoder { QualityLevel = q };
                        enc.Frames.Add(BitmapFrame.Create(clean));
                        using (var ms = new MemoryStream()) { enc.Save(ms); return ms.ToArray(); }
                    };
                    encodedBytes = encodeJpeg(recipe.Quality);
                    if (recipe.MaxKb > 0)
                    {
                        int capBytes = recipe.MaxKb * 1024;
                        if (encodedBytes.Length > capBytes)
                        {
                            const int minQuality = 35;
                            byte[] floorBytes = recipe.Quality > minQuality ? encodeJpeg(minQuality) : encodedBytes;
                            if (floorBytes.Length > capBytes) throw new ImageProblem("capExceeded");
                            int lo = minQuality, hi = recipe.Quality - 1;
                            byte[] best = floorBytes;
                            while (lo <= hi)
                            {
                                int mid = (lo + hi) / 2;
                                byte[] candidate = encodeJpeg(mid);
                                if (candidate.Length <= capBytes) { best = candidate; lo = mid + 1; }
                                else hi = mid - 1;
                            }
                            encodedBytes = best;
                        }
                    }
                }
                else
                {
                    var enc = new PngBitmapEncoder();
                    enc.Frames.Add(BitmapFrame.Create(clean));
                    using (var ms = new MemoryStream()) { enc.Save(ms); encodedBytes = ms.ToArray(); }
                }
                using (var stream = new MemoryStream(encodedBytes, false))
                {
                    var thumb = new BitmapImage();
                    thumb.BeginInit();
                    thumb.CacheOption = BitmapCacheOption.OnLoad;
                    thumb.StreamSource = stream;
                    if (w >= h) thumb.DecodePixelWidth = Math.Min(320, w);
                    else thumb.DecodePixelHeight = Math.Min(320, h);
                    thumb.EndInit();
                    thumb.Freeze();
                    return new Preview { Width = w, Height = h, Bytes = encodedBytes, Thumbnail = thumb };
                }
            }
        }
    }
}
