using System.ComponentModel;
using System.Diagnostics;

namespace Qstrap.Integrations
{
    /// <summary>
    /// The only client-side way to actually force Roblox into a region (including
    /// the Blade Ball final-2 duel teleport): block every known Roblox datacenter
    /// IP range EXCEPT the target region with a Windows Firewall outbound rule.
    /// Roblox matchmaking can then only complete a connection to target-region
    /// servers.
    ///
    /// Caveats (surfaced to the user in the UI):
    ///  - Needs administrator (UAC prompt) to touch the firewall.
    ///  - It works by making other-region connections FAIL, so if your region is
    ///    full/unavailable you may get "unable to join" / long matchmaking.
    ///  - UDMUX means the blocked IP is a shared front-end, so blocking is coarse.
    /// </summary>
    public static class FirewallRegionLock
    {
        private const string RuleName = "Qstrap Region Lock";

        /// <summary>Block every known datacenter that isn't in the target region.</summary>
        public static (bool ok, string message) Apply(string targetFriendly)
        {
            var blocked = RegionFinder.Table
                .Where(dc => !RegionFinder.FriendlyName(dc).Equals(targetFriendly, StringComparison.OrdinalIgnoreCase))
                .Select(dc => dc.Cidr)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct()
                .ToList();

            if (blocked.Count == 0)
                return (false, "No other datacenters to block for that region.");

            string remoteIp = string.Join(",", blocked);

            // one elevated shell: clear any old rule, then add the fresh block rule.
            // protocol=udp so only the game connection to far datacenters is blocked —
            // web/matchmaking (TCP/HTTPS) keeps working, which is far less likely to
            // cut you off entirely than blocking all protocols.
            string cmd =
                $"netsh advfirewall firewall delete rule name=\"{RuleName}\" >nul 2>&1 & " +
                $"netsh advfirewall firewall add rule name=\"{RuleName}\" dir=out action=block enable=yes " +
                $"protocol=udp remoteip={remoteIp}";

            var (ran, exit) = RunElevated(cmd);
            if (!ran)
                return (false, "Administrator permission was denied — the firewall lock was not applied.");

            if (exit != 0)
                return (false, $"netsh failed (exit {exit}). The rule may not have been created.");

            return (true, $"Locked to {targetFriendly}. Blocked {blocked.Count} other datacenter ranges. Relaunch Roblox to take effect.");
        }

        public static (bool ok, string message) Remove()
        {
            var (ran, exit) = RunElevated($"netsh advfirewall firewall delete rule name=\"{RuleName}\"");
            if (!ran)
                return (false, "Administrator permission was denied — the lock is still active.");

            // exit 1 just means the rule didn't exist, which is fine
            return (true, "Region firewall lock removed.");
        }

        /// <summary>True if the block rule currently exists (no elevation needed to check).</summary>
        public static bool IsActive()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"advfirewall firewall show rule name=\"{RuleName}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };
                using var p = Process.Start(psi);
                if (p is null)
                    return false;
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit(4000);
                return output.Contains(RuleName, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static (bool ran, int exit) RunElevated(string command)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c {command}",
                    Verb = "runas",          // triggers the UAC prompt
                    UseShellExecute = true,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using var p = Process.Start(psi);
                if (p is null)
                    return (false, -1);
                p.WaitForExit();
                return (true, p.ExitCode);
            }
            catch (Win32Exception)
            {
                // 1223 = user cancelled the UAC prompt
                return (false, -1);
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine("FirewallRegionLock::RunElevated", $"Failed: {ex.Message}");
                return (false, -1);
            }
        }
    }
}
