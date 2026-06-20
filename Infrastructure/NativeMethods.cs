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

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint virtualKey);

    [LibraryImport("user32.dll", EntryPoint = "UnregisterHotKey", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKeyNative(IntPtr hwnd, int id);

    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;
    private const uint TbmGetChannelRect = 0x0400 + 26;
    private const uint ModNoRepeat = 0x4000;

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

    internal static bool TryRegisterHotKey(IntPtr windowHandle, int id, Keys key) =>
        RegisterHotKey(windowHandle, id, ModNoRepeat, (uint)key);

    internal static void UnregisterHotKey(IntPtr windowHandle, int id) =>
        _ = UnregisterHotKeyNative(windowHandle, id);

    private struct NativeRect
    {
        internal int Left;
        internal int Top;
        internal int Right;
        internal int Bottom;
    }
}
