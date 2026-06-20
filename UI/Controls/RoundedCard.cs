using System.Drawing.Drawing2D;

namespace Win10BottomMenu.UI.Controls;

public class RoundedCard : UserControl
{
    private const int CornerRadius = 12;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRegion();
    }

    private void UpdateRegion()
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0) return;

        var radius = LogicalToDeviceUnits(CornerRadius);
        var diameter = radius * 2;
        var bounds = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height);
        using var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        var oldRegion = Region;
        Region = new Region(path);
        oldRegion?.Dispose();
    }
}
