namespace Qstrap.Integrations
{
    /// <summary>
    /// Blade Ball region "bruteforcer". While region lock is enabled, every time
    /// you join a server it reads the server IP, resolves the datacenter region,
    /// and if it isn't the region you asked for it rejoins a fresh server —
    /// looping until it lands in-region or runs out of attempts.
    ///
    /// Note: automated server-hopping is a grey area of Roblox's ToS and is
    /// rate-limited. Attempts are capped and there is a delay between rejoins.
    /// </summary>
    public class RegionWatcher : IDisposable
    {
        private readonly ActivityWatcher _activityWatcher;
        private readonly Func<long, Task> _rejoin;
        private int _attempts;
        private bool _busy;

        public RegionWatcher(ActivityWatcher activityWatcher, Func<long, Task> rejoin)
        {
            _activityWatcher = activityWatcher;
            _rejoin = rejoin;

            _activityWatcher.OnGameJoin += OnGameJoin;
        }

        private async void OnGameJoin(object? sender, EventArgs e)
        {
            const string LOG_IDENT = "RegionWatcher::OnGameJoin";

            if (_busy || !_activityWatcher.InGame)
                return;

            if (!App.Settings.Prop.RegionLockEnabled)
                return;

            string target = App.Settings.Prop.RegionLockTarget;
            if (string.IsNullOrWhiteSpace(target))
                return;

            var data = _activityWatcher.Data;
            if (!data.MachineAddressValid)
            {
                App.Logger.WriteLine(LOG_IDENT, "No valid server address yet; skipping region check");
                return;
            }

            string? region = RegionFinder.RegionForIp(data.MachineAddress);
            App.Logger.WriteLine(LOG_IDENT, $"Server {data.MachineAddress} resolved to region '{region ?? "unknown"}', target '{target}'");

            if (region is not null && region.Equals(target, StringComparison.OrdinalIgnoreCase))
            {
                App.Logger.WriteLine(LOG_IDENT, $"Landed in target region after {_attempts} rejoin(s)");
                _attempts = 0;
                return;
            }

            if (_attempts >= App.Settings.Prop.RegionLockMaxAttempts)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Gave up after {_attempts} attempts; staying in '{region ?? "unknown"}'");
                _attempts = 0;
                return;
            }

            _attempts++;
            _busy = true;
            App.Logger.WriteLine(LOG_IDENT, $"Wrong region — rejoining (attempt {_attempts}/{App.Settings.Prop.RegionLockMaxAttempts})");

            try
            {
                // brief delay so we don't hammer matchmaking
                await Task.Delay(2000);
                await _rejoin(data.PlaceId);
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Rejoin failed: {ex.Message}");
            }
            finally
            {
                _busy = false;
            }
        }

        public void Dispose()
        {
            _activityWatcher.OnGameJoin -= OnGameJoin;
            GC.SuppressFinalize(this);
        }
    }
}
