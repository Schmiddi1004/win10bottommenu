using System.Net.NetworkInformation;
using System.Net.Sockets;
using Win10BottomMenu.Models;

namespace Win10BottomMenu.Services;

public sealed class NetworkService : INetworkService
{
    public NetworkInfo GetCurrentNetwork()
    {
        try
        {
            var active = NetworkInterface.GetAllNetworkInterfaces()
                .Where(item => item.OperationalStatus == OperationalStatus.Up)
                .Where(item => item.NetworkInterfaceType is not NetworkInterfaceType.Loopback
                    and not NetworkInterfaceType.Tunnel)
                .Select(networkInterface =>
                {
                    var properties = networkInterface.GetIPProperties();
                    return new
                    {
                        Interface = networkInterface,
                        Properties = properties,
                        HasGateway = properties.GatewayAddresses.Any(gateway =>
                            !gateway.Address.Equals(System.Net.IPAddress.Any) &&
                            !gateway.Address.Equals(System.Net.IPAddress.IPv6Any))
                    };
                })
                .OrderByDescending(item => item.HasGateway)
                .ThenByDescending(item => item.Interface.Speed)
                .FirstOrDefault();

            if (active is null)
            {
                return new NetworkInfo(false, "Keine aktive Verbindung", "Nicht verbunden", null);
            }

            var ipv4 = active.Properties.UnicastAddresses
                .FirstOrDefault(address => address.Address.AddressFamily == AddressFamily.InterNetwork
                    && !System.Net.IPAddress.IsLoopback(address.Address))?.Address.ToString();

            return new NetworkInfo(true, active.Interface.Name, "Verbunden", ipv4);
        }
        catch (NetworkInformationException)
        {
            return new NetworkInfo(false, "Netzwerkstatus nicht verfügbar", "Unbekannt", null);
        }
    }
}
