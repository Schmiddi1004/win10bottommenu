using System.Runtime.InteropServices;

namespace Win10BottomMenu.Infrastructure;

internal static partial class NativeMethods
{
    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [LibraryImport("uxtheme.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int SetWindowTheme(IntPtr hwnd, string? subAppName, string? subIdList);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial IntPtr SendMessage(IntPtr hwnd, uint message, IntPtr wParam, ref NativeRect lParam);

    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;
    private const uint TbmGetChannelRect = 0x0400 + 26;

    internal static bool TryEnableRoundedCorners(IntPtr windowHandle)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return false;

        var preference = DwmwcpRound;
        return DwmSetWindowAttribute(windowHandle, DwmwaWindowCornerPreference,
            ref preference, sizeof(int)) >= 0;
    }

    internal static bool TryEnableDarkControlTheme(IntPtr windowHandle)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)) return false;

        // DarkMode_CFD is a Windows-provided control theme. Failure is harmless;
        // owner drawing still keeps the content area dark on older builds.
        return SetWindowTheme(windowHandle, "DarkMode_CFD", null) >= 0;
    }

    internal static bool TryGetTrackBarChannelBounds(IntPtr windowHandle, out Rectangle bounds)
    {
        var nativeBounds = new NativeRect();
        _ = SendMessage(windowHandle, TbmGetChannelRect, IntPtr.Zero, ref nativeBounds);
        bounds = Rectangle.FromLTRB(
            nativeBounds.Left,
            nativeBounds.Top,
            nativeBounds.Right,
            nativeBounds.Bottom);
        return bounds.Width > 0;
    }

    private struct NativeRect
    {
        internal int Left;
        internal int Top;
        internal int Right;
        internal int Bottom;
    }
}
