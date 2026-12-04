using System.Diagnostics.Metrics;
using BookHive.Services;

namespace BookHive.Backend.Observability;

public sealed class BookHiveMetrics : IDisposable
{
    public const string MeterName = "BookHive";
    private readonly Meter _meter;

    public BookHiveMetrics(IOnlineUsersTracker onlineUsers)
    {
        _meter = new Meter(MeterName);
        _meter.CreateObservableGauge(
            "bookhive_online_users",
            () => onlineUsers.OnlineCount,
            description: "Number of distinct users currenty connected");
        
    }

    public void Dispose() => _meter.Dispose();
    
}