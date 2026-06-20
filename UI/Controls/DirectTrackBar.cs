using System.ComponentModel;

namespace Win10BottomMenu.UI.Controls;

internal sealed class DirectTrackBar : Control
{
    private int _minimum;
    private int _maximum = 100;
    private int _value;

    internal DirectTrackBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        Height = 32;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal int Minimum { get => _minimum; set { _minimum = value; Value = _value; } }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal int Maximum { get => _maximum; set { _maximum = Math.Max(value, _minimum + 1); Value = _value; } }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal int Value
    {
        get => _value;
        set
        {
            var next = Math.Clamp(value, Minimum, Maximum);
            if (_value == next) return;
            _value = next;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    internal event EventHandler? ValueChanged;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var centerY = Height / 2f;
        var start = 8f;
        var end = Math.Max(start, Width - 8f);
        var ratio = (Value - Minimum) / (float)(Maximum - Minimum);
        var thumbX = start + ((end - start) * ratio);
        using var inactive = new Pen(Theme.Border, LogicalToDeviceUnits(4)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
        using var active = new Pen(Theme.Accent, LogicalToDeviceUnits(4)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
        e.Graphics.DrawLine(inactive, start, centerY, end, centerY);
        e.Graphics.DrawLine(active, start, centerY, thumbX, centerY);
        using var thumb = new SolidBrush(Theme.Text);
        var size = LogicalToDeviceUnits(12);
        e.Graphics.FillEllipse(thumb, thumbX - (size / 2f), centerY - (size / 2f), size, size);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        SetValueFromX(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Button == MouseButtons.Left) SetValueFromX(e.X);
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Left) Value--;
        if (e.KeyCode == Keys.Right) Value++;
    }

    private void SetValueFromX(int x)
    {
        var ratio = Math.Clamp((x - 8d) / Math.Max(1d, Width - 16d), 0d, 1d);
        Value = Minimum + (int)Math.Round(ratio * (Maximum - Minimum));
    }
}
