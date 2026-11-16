namespace Domain.Core;

public static class AppLogContext
{
    private static readonly AsyncLocal<IAppActivityLogger?> _current = new();

    public static IAppActivityLogger Current
    {
        get => _current.Value ?? NullAppActivityLogger.Instance;
        set => _current.Value = value;
    }
}
