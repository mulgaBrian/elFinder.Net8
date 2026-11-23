using elFinder.NetCore.Drawing;
using ImageMagick;
using System.Collections.Concurrent;
using System.Drawing;
using static elFinder.Net.Core.Models.FileInfo.BaseInfoResponse;
using static System.Net.Mime.MediaTypeNames;
namespace elFinder.Net.Core.Services.Drawing
{
    /// <summary>
    /// Represents default pictures editor
    /// </summary>
    public class DefaultPictureEditor(Color backgroundColor) : IPictureEditor
    {
        private const int MaxCachedDimensions = 20000;

        private static readonly ConcurrentDictionary<string, Size> dimensionCache = new(StringComparer.Ordinal);

        public DefaultPictureEditor()
            : this(Color.Transparent)
        {
        }

        public virtual Color BackgroundColor { get; set; } = backgroundColor;
        public virtual Size OriginalImageSize { get; set; } = default!;

        public virtual bool CanProcessFile(string fileExtension)
        {
            string ext = fileExtension.ToLower();
            return ext is ".png" or ".jpg" or ".jpeg" or ".jpe" or ".jfif" or ".gif" or ".tif" or ".tiff" or ".webp" or ".bmp" or ".avif";
        }

        public virtual Task<ImageWithMimeType> CropAsync(MagickImage input, uint x, uint y, uint width, uint height, int? quality = null)
        {
            if (quality == 0) { quality = null; }

            input.Crop(width, height, Gravity.Center);

            MagickFormat format = input.Format; // .Metadata.DecodedImageFormat;

            if (quality == null) return SaveImageAsync(input, format);

            return ChangeQualityAsync(input, format, quality);
        }

        public virtual Task<ImageWithMimeType> ScaleAsync(MagickImage input, int width, int height, int? quality = null)
        {
            if (quality == 0) { quality = null; }
            try
            {
                //MagickImage image = new MagickImage(input);
                MagickFormat format = input.Format; //.Metadata.DecodedImageFormat;// (IImageFormat)image.GetConfiguration().ImageFormats;
                return ScaleAsync(input, format, width, height, quality);
            }
            catch
            {
                throw;
            }
        }

        public virtual Task<ImageWithMimeType> ScaleAsync(MagickImage image, MagickFormat format, int width, int height, int? quality = null)
        {
            if (quality == 0) { quality = null; }

            image.Resize((uint)width, (uint)height);

            if (quality == null) return SaveImageAsync(image, format);

            return ChangeQualityAsync(image, format, quality);
        }

        public virtual async Task<ImageWithMimeType> GenerateThumbnailAsync(Stream input, int size, bool keepAspectRatio)
        {
            using var inputImage = new MagickImage(input);
            var profile = inputImage.GetExifProfile();
            int targetWidth;
            int targetHeight;
            OriginalImageSize = new Size ((int)inputImage.Width, (int)inputImage.Height); ;

            if (keepAspectRatio)
            {
                double width = inputImage.Width;
                double height = inputImage.Height;
                double percentWidth = width != 0 ? size / width : 0;
                double percentHeight = height != 0 ? size / height : 0;
                double percent = percentHeight < percentWidth ? percentHeight : percentWidth;

                targetWidth = 48; //(int)(width * percent);
                targetHeight = 48; //(int)(height * percent);
                if (height > width) targetWidth = 0;
            }
            else
            {
                targetWidth = size;
                targetHeight = size;
            }
            
            return await ScaleAsync(inputImage, targetWidth, targetHeight);
        }

        public virtual async Task<Size> ImageSize(Stream input)
        {
            if (input.CanSeek && ImageMetadataSize.TryRead(input, out var size))
            {
                return size;
            }

            if (input.CanSeek)
            {
                input.Position = 0;
            }

            return ReadSizeWithMagick(input);
        }

        public virtual async Task<Size> ImageSize(string fullPath)
        {
            var file = new FileInfo(fullPath);
            string key = string.Concat(file.FullName, "|", file.Length.ToString(), "|", file.LastWriteTimeUtc.Ticks.ToString());
            if (dimensionCache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            Size size;
            using (var stream = file.OpenRead())
            {
                if (!ImageMetadataSize.TryRead(stream, out size))
                {
                    size = ReadSizeWithMagick(stream);
                }
            }

            if (dimensionCache.Count >= MaxCachedDimensions)
            {
                dimensionCache.Clear();
            }

            dimensionCache[key] = size;
            return size;
        }


        private static Size ReadSizeWithMagick(Stream input)
        {
            if (input.CanSeek)
            {
                input.Position = 0;
            }

            var info = new MagickImageInfo(input);
            return new Size((int)info.Width, (int)info.Height);
        }

        public virtual Task<ImageWithMimeType> RotateAsync(MagickImage image, MagickFormat format, int angle, Color? background = null, int? quality = null)
        {
            if (quality == 0) { quality = null; }

            image.Rotate(angle);
            //.BackgroundColor(background ?? BackgroundColor));

            if (quality == null) return SaveImageAsync(image, format);

            return ChangeQualityAsync(image, format, quality);
        }

        protected virtual async Task<ImageWithMimeType> SaveImageAsync(MagickImage image, MagickFormat format)
        {
            var memoryStream = new MemoryStream();
            string mimeType;
            await image.WriteAsync(memoryStream, format);
            mimeType = $"image/{format.ToString().ToLower()}";
            memoryStream.Position = 0;

            return new ImageWithMimeType(mimeType, memoryStream, OriginalImageSize);
        }

        public virtual Task<ImageWithMimeType> RotateAsync(Stream input, int angle, string backgroundHex = null, int? quality = null)
        {
            Color bgColor = BackgroundColor;
            if (quality == 0) { quality = null; }

            if (!string.IsNullOrEmpty(backgroundHex))
            {
                bgColor = ColorTranslator.FromHtml($"{backgroundHex[1..]}FF");
            }

            using var image = new MagickImage(input);

            MagickFormat format = image.Format; // .Metadata.DecodedImageFormat;
            return RotateAsync(image, format, angle, bgColor, quality);
        }

        protected virtual async Task<ImageWithMimeType> ChangeQualityAsync(MagickImage image, MagickFormat format, int? quality = null)
        {
            if (quality == 0) { quality = null; }
            var memoryStream = new MemoryStream();
            image.Format = MagickFormat.Jpg;
            image.Write(memoryStream);
            memoryStream.Position = 0;

            return new ImageWithMimeType(format.ToString(), memoryStream, OriginalImageSize);
        }
    }
}
