#region License Information (GPL v3)

/*
    ShareX - A program that allows you to take screenshots and share any file type
    Copyright (c) 2007-2026 ShareX Team

    This program is free software; you can redistribute it and/or
    modify it under the terms of the GNU General Public License
    as published by the Free Software Foundation; either version 2
    of the License, or (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program; if not, write to the Free Software
    Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.

    Optionally you can also view the license at <http://www.gnu.org/licenses/>.
*/

#endregion License Information (GPL v3)

using ShareX.HelpersLib;
using SkiaSharp;
using System.Collections.Generic;

namespace ShareX
{
    public class ImageEncodingSettings
    {
        public EImageFormat ImageFormat = EImageFormat.PNG;
        public PNGBitDepth ImagePNGBitDepth = PNGBitDepth.Default;
        public BMPBitDepth ImageBMPBitDepth = BMPBitDepth.Bit24;
        public int ImagePNGCompressionLevel = 1;
        public SKPngEncoderFilterFlags ImagePNGFilter = SKPngEncoderFilterFlags.AllFilters;
        public int ImageJPEGQuality = 90;
        public SKJpegEncoderDownsample ImageJPEGSubsampling = SKJpegEncoderDownsample.Downsample420;
        public GIFQuality ImageGIFQuality = GIFQuality.Adaptive;
        public int ImageWebPQuality = 90;
        public bool ImageWebPLossless;
        public int ImageWebPCompressionEffort = 100;
        public bool ImageJPEGFitToSize;
        public int ImageJPEGTargetSize = 2048;
        public int ImageJPEGMinimumQuality;

        internal void CopyEncoderOptionsFrom(ImageEncodingSettings source)
        {
            ImagePNGBitDepth = source.ImagePNGBitDepth;
            ImageBMPBitDepth = source.ImageBMPBitDepth;
            ImagePNGCompressionLevel = source.ImagePNGCompressionLevel;
            ImagePNGFilter = source.ImagePNGFilter;
            ImageJPEGQuality = source.ImageJPEGQuality;
            ImageJPEGSubsampling = source.ImageJPEGSubsampling;
            ImageGIFQuality = source.ImageGIFQuality;
            ImageWebPQuality = source.ImageWebPQuality;
            ImageWebPLossless = source.ImageWebPLossless;
            ImageWebPCompressionEffort = source.ImageWebPCompressionEffort;
            ImageJPEGFitToSize = source.ImageJPEGFitToSize;
            ImageJPEGTargetSize = source.ImageJPEGTargetSize;
            ImageJPEGMinimumQuality = source.ImageJPEGMinimumQuality;
        }
    }

    public enum ImageFallbackCondition
    {
        EncodedSizeAbove,
        WidthAbove,
        HeightAbove,
        HasTransparency,
        IsOpaque
    }

    public class ImageFallbackPredicate
    {
        public ImageFallbackCondition Condition;
        public int Threshold = 2048;
    }

    public class ImageFallbackRule
    {
        // Presets saved with a single condition use these fields.
        public ImageFallbackCondition Condition;
        public int Threshold = 2048;
        public List<ImageFallbackPredicate> Conditions;
        public bool LinkEncoderOptions;
        public ImageEncodingSettings Settings = new ImageEncodingSettings() { ImageFormat = EImageFormat.JPEG };

        internal IReadOnlyList<ImageFallbackPredicate> GetConditions()
        {
            if (Conditions is { Count: > 0 })
            {
                return Conditions;
            }

            return new[] { new ImageFallbackPredicate { Condition = Condition, Threshold = Threshold } };
        }
    }
}
