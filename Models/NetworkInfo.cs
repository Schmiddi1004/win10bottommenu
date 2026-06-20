namespace Win10BottomMenu.Models;

public sealed record NetworkInfo(
    bool IsConnected,
    string InterfaceName,
    string Status,
    string? IPv4Address,
    string? WiFiSsid = null);
