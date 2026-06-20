using System.Drawing.Drawing2D;
using Win10BottomMenu.Infrastructure;

namespace Win10BottomMenu.UI.Controls;

internal sealed class DarkComboBox : ComboBox
{
    internal DarkComboBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        DropDownStyle = ComboBoxStyle.DropDownList;
        FlatStyle = FlatStyle.Flat;
        BackColor = Theme.Input;
        ForeColor = Theme.Text;
        Font = Theme.CreateFont(9);
        ItemHeight = 32;
        DropDownHeight = 208;
        IntegralHeight = false;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.ComboBox;
    }

    internal bool IsDropDownOpen => DroppedDown;

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0) return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var selected = (e.State & DrawItemState.Selected) != 0;
        var editField = (e.State & DrawItemState.ComboBoxEdit) != 0;
        var backgroundColor = selected ? Theme.ButtonHover : Theme.Input;

        using (var background = new SolidBrush(backgroundColor))
        {
            if (editField)
            {
                e.Graphics.FillRectangle(background, e.Bounds);
            }
            else
            {
                var itemBounds = Rectangle.Inflate(e.Bounds, -4, -2);
                e.Graphics.FillRoundedRectangle(background, itemBounds, new Size(6, 6));
            }
        }

        var leftPadding = editField ? 10 : 14;
        var textBounds = new Rectangle(
            e.Bounds.Left + LogicalToDeviceUnits(leftPadding),
            e.Bounds.Top,
            Math.Max(0, e.Bounds.Width - LogicalToDeviceUnits(leftPadding + 8)),
            e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, textBounds,
            Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

        if ((e.State & DrawItemState.Focus) != 0 && !editField)
        {
            e.DrawFocusRectangle();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _ = NativeMethods.TryEnableDarkControlTheme(Handle);
    }

    protected override void OnDropDown(EventArgs e)
    {
        base.OnDropDown(e);
        Invalidate();
    }

    protected override void OnDropDownClosed(EventArgs e)
    {
        base.OnDropDownClosed(e);
        Invalidate();
    }
}
