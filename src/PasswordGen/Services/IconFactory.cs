using System.Drawing;
using System.Drawing.Drawing2D;

namespace PasswordGen;

/// <summary>
/// Рисует иконку для трея: тёмный скруглённый квадрат с мятным кольцом и белым стержнем (ключ).
/// </summary>
public static class IconFactory
{
    public static Icon CreateTrayIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var bg = new SolidBrush(Color.FromArgb(255, 0x16, 0x16, 0x20));
            using var path = RoundedRect(new Rectangle(0, 0, 31, 31), 8);
            g.FillPath(bg, path);

            using var accent = new Pen(Color.FromArgb(255, 0x53, 0xD8, 0xA9), 3f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
            };
            g.DrawEllipse(accent, 6, 6, 10, 10);

            using var shaft = new Pen(Color.White, 3f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
            };
            g.DrawLine(shaft, 15f, 15f, 26f, 26f);
            g.DrawLine(shaft, 20f, 20f, 24f, 16f);
            g.DrawLine(shaft, 16.5f, 16.5f, 19.5f, 13.5f);
        }

        return Icon.FromHandle(bmp.GetHicon());
    }

    private static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
