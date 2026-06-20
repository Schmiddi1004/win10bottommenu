using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Win10BottomMenu.UI.Controls;

internal static partial class FluentIcon
{
    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyIcon(IntPtr handle);

    internal static Bitmap CreateBitmap(string glyph, int size = 20, Color? color = null)
    {
        var bitmap = new Bitmap(size, size);
        using var graphics = Graphics.FromImage(bitmap);
        using var font = Theme.CreateIconFont(size * 0.56f);
        TextRenderer.DrawText(graphics, glyph, font, new Rectangle(0, 0, size, size),
            color ?? Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        return bitmap;
    }

    internal static Icon CreateTrayIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var background = new SolidBrush(Color.FromArgb(0, 120, 212));
            graphics.FillRoundedRectangle(background, new Rectangle(2, 2, 28, 28), new Size(7, 7));
            using var font = Theme.CreateIconFont(14);
            TextRenderer.DrawText(graphics, FluentGlyph.Speaker, font, new Rectangle(2, 2, 28, 28),
                Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }

        var handle = bitmap.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { _ = DestroyIcon(handle); }
    }
}
