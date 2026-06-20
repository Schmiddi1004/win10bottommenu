using System.Drawing.Drawing2D;

namespace Win10BottomMenu.UI.Controls;

internal sealed class RoundedButton : Button
{
    internal RoundedButton()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width <= 0 || Height <= 0) return;

        var radius = LogicalToDeviceUnits(7);
        using var path = new GraphicsPath();
        var bounds = new Rectangle(0, 0, Width, Height);
        var diameter = radius * 2;
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        var previous = Region;
        Region = new Region(path);
        previous?.Dispose();
    }
}
