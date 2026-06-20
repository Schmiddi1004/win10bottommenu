namespace Win10BottomMenu.UI.Controls;

internal static class Theme
{
    internal static readonly Color Background = Color.FromArgb(30, 30, 30);
    internal static readonly Color Panel = Color.FromArgb(43, 43, 43);
    internal static readonly Color Elevated = Color.FromArgb(48, 48, 48);
    internal static readonly Color Input = Color.FromArgb(55, 55, 55);
    internal static readonly Color ButtonColor = Color.FromArgb(58, 58, 58);
    internal static readonly Color ButtonHover = Color.FromArgb(70, 70, 70);
    internal static readonly Color ButtonPressed = Color.FromArgb(78, 78, 78);
    internal static readonly Color Text = Color.FromArgb(255, 255, 255);
    internal static readonly Color Muted = Color.FromArgb(190, 190, 190);
    internal static readonly Color Accent = Color.FromArgb(96, 205, 255);
    internal static readonly Color Border = Color.FromArgb(67, 67, 67);

    internal static Font CreateFont(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI Variable Text", size, style);

    internal static Font CreateIconFont(float size) => new("Segoe Fluent Icons", size);

    internal static Label Label(string text, float size, FontStyle style = FontStyle.Regular) => new()
    {
        Text = text,
        ForeColor = Text,
        BackColor = Color.Transparent,
        Font = CreateFont(size, style)
    };

    internal static Button Button(string text, int width = 0) => new RoundedButton
    {
        Text = text,
        Width = width,
        Height = 34,
        FlatStyle = FlatStyle.Flat,
        BackColor = ButtonColor,
        ForeColor = Text,
        Cursor = Cursors.Hand,
        TabStop = false,
        Font = CreateFont(9),
        UseVisualStyleBackColor = false,
        FlatAppearance = { BorderSize = 0, MouseOverBackColor = ButtonHover, MouseDownBackColor = ButtonPressed }
    };

    internal static Button IconButton(string glyph, string accessibleName) => new RoundedButton
    {
        Text = glyph,
        AccessibleName = accessibleName,
        AccessibleRole = AccessibleRole.PushButton,
        Size = new Size(38, 38),
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.Transparent,
        ForeColor = Text,
        Cursor = Cursors.Hand,
        TabStop = false,
        Font = CreateIconFont(13),
        UseVisualStyleBackColor = false,
        FlatAppearance = { BorderSize = 0, MouseOverBackColor = ButtonHover, MouseDownBackColor = ButtonPressed }
    };
}

internal static class FluentGlyph
{
    internal const string More = "\uE712";
    internal const string Speaker = "\uE767";
    internal const string SpeakerMute = "\uE74F";
    internal const string Wifi = "\uE701";
    internal const string Settings = "\uE713";
    internal const string SoundSettings = "\uE995";
    internal const string Bluetooth = "\uE702";
    internal const string Display = "\uE7F4";
    internal const string Taskbar = "\uE7C9";
    internal const string Device = "\uE975";
    internal const string Power = "\uE7E8";
    internal const string Music = "\uE8D6";
    internal const string Previous = "\uE892";
    internal const string Play = "\uE768";
    internal const string Pause = "\uE769";
    internal const string Next = "\uE893";
}
