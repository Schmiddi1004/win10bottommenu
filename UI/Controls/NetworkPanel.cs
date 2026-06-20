using Win10BottomMenu.Services;

namespace Win10BottomMenu.UI.Controls;

public sealed class NetworkPanel : RoundedCard
{
    private readonly INetworkService _networkService;
    private readonly Label _name;
    private readonly Label _details;

    public NetworkPanel(INetworkService networkService)
    {
        _networkService = networkService;
        BackColor = Theme.Panel;
        Padding = new Padding(18, 12, 18, 12);

        var title = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty, BackColor = Theme.Panel };
        title.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 30));
        title.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var icon = Theme.Label(FluentGlyph.Wifi, 11);
        icon.Font = Theme.CreateIconFont(11);
        icon.ForeColor = Theme.Accent;
        icon.Dock = DockStyle.Fill;
        icon.TextAlign = ContentAlignment.MiddleLeft;
        var titleText = Theme.Label("Netzwerk", 11, FontStyle.Bold);
        titleText.Dock = DockStyle.Fill;
        titleText.TextAlign = ContentAlignment.MiddleLeft;
        title.Controls.Add(icon, 0, 0);
        title.Controls.Add(titleText, 1, 0);

        _name = Theme.Label("Wird geladen …", 9);
        _name.Dock = DockStyle.Fill;
        _name.TextAlign = ContentAlignment.MiddleLeft;
        _name.AutoEllipsis = true;
        _name.AccessibleName = "Aktive Netzwerkverbindung";

        _details = Theme.Label(string.Empty, 8.5f);
        _details.Dock = DockStyle.Fill;
        _details.TextAlign = ContentAlignment.MiddleLeft;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Theme.Panel
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(_name, 0, 1);
        layout.Controls.Add(_details, 0, 2);
        Controls.Add(layout);
    }

    public void RefreshState()
    {
        var info = _networkService.GetCurrentNetwork();
        _name.Text = info.InterfaceName;
        _name.ForeColor = info.IsConnected ? Theme.Text : Theme.Muted;
        var address = string.IsNullOrWhiteSpace(info.IPv4Address) ? "Keine IPv4-Adresse" : $"IPv4: {info.IPv4Address}";
        _details.Text = $"{info.Status}  ·  {address}";
    }
}
