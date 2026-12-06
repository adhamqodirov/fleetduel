using FleetDuel.Infrastructure;
using UnityEngine;

namespace FleetDuel.Presentation
{
    /// <summary>Long-lived services, constructed once by the <see cref="Bootstrapper"/> and passed down explicitly.</summary>
    public sealed class AppServices
    {
        public AppServices(GameObject host)
        {
            Settings = new SettingsService();
            Statistics = new StatisticsService();
            Audio = new AudioService(host, Settings.Current);
            Haptics = new HapticsService(Settings.Current);
            Online = new OnlineClient();
        }

        public SettingsService Settings { get; }
        public StatisticsService Statistics { get; }
        public AudioService Audio { get; }
        public HapticsService Haptics { get; }
        public OnlineClient Online { get; }
    }
}
