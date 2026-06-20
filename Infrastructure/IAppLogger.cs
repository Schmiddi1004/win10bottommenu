namespace Win10BottomMenu.Infrastructure;

public interface IAppLogger
{
    void LogError(string message, Exception exception);
}
