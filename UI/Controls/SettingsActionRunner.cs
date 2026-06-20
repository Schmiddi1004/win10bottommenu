namespace Win10BottomMenu.UI.Controls;

internal static class SettingsActionRunner
{
    internal static void Run(IWin32Window owner, Func<bool> action, string actionName)
    {
        if (action()) return;

        MessageBox.Show(owner,
            $"{actionName} konnte nicht geöffnet werden.",
            "Win10BottomMenu",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }
}
