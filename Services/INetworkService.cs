using Win10BottomMenu.Models;

namespace Win10BottomMenu.Services;

public interface INetworkService
{
    NetworkInfo GetCurrentNetwork();
}
