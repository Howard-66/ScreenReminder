using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using ScreenReminder.Windows.Platform;

namespace ScreenReminder.Windows.Locking;

internal static class DesktopBlurCapture
{
    public static BitmapSource? Capture(DisplayInfo display)
    {
        try
        {
            int width = display.Bounds.Width;
            int height = display.Bounds.Height;
            if (width <= 0 || height <= 0) return null;

            using var source = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(source))
                graphics.CopyFromScreen(display.Bounds.Left, display.Bounds.Top, 0, 0, source.Size, CopyPixelOperation.SourceCopy);

            double scale = Math.Min(1d, 960d / width);
            using var reduced = new Bitmap(Math.Max(1, (int)(width * scale)), Math.Max(1, (int)(height * scale)), PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(reduced))
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(source, 0, 0, reduced.Width, reduced.Height);
            }

            IntPtr hBitmap = reduced.GetHbitmap(Color.FromArgb(0));
            try
            {
                var bitmap = Imaging.CreateBitmapSourceFromHBitmap(hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                bitmap.Freeze();
                return bitmap;
            }
            finally
            {
                NativeMethods.DeleteObject(hBitmap);
            }
        }
        catch
        {
            return null;
        }
    }
}
