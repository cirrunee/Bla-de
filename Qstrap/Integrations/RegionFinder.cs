using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text.Json;

namespace Qstrap.Integrations
{
    /// <summary>
    /// Resolves a Roblox server IP to its datacenter region using the bundled
    /// CIDR → city table (Resources/ServerFetch.json). All offline, no auth.
    /// </summary>
    public static class RegionFinder
    {
        public class Datacenter
        {
            public string Cidr { get; set; } = "";
            public string City { get; set; } = "";
            public string Region { get; set; } = "";
            public string Country { get; set; } = "";
            public List<string> IPs { get; set; } = new();
        }

        public record RegionProbe(string Region, long LatencyMs);

        private static List<Datacenter>? _table;

        public static IReadOnlyList<Datacenter> Table => _table ??= Load();

        private static List<Datacenter> Load()
        {
            const string LOG_IDENT = "RegionFinder::Load";
            var result = new List<Datacenter>();

            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                using Stream? stream = assembly.GetManifestResourceStream("Qstrap.Resources.ServerFetch.json");
                if (stream is null)
                {
                    App.Logger?.WriteLine(LOG_IDENT, "ServerFetch.json embedded resource not found");
                    return result;
                }

                using var doc = JsonDocument.Parse(stream);
                if (doc.RootElement.TryGetProperty("Servers", out JsonElement servers))
                {
                    foreach (JsonProperty entry in servers.EnumerateObject())
                    {
                        JsonElement v = entry.Value;
                        result.Add(new Datacenter
                        {
                            Cidr = v.TryGetProperty("Cidr", out var c) ? c.GetString() ?? entry.Name : entry.Name,
                            City = v.TryGetProperty("City", out var ci) ? ci.GetString() ?? "" : "",
                            Region = v.TryGetProperty("Region", out var re) ? re.GetString() ?? "" : "",
                            Country = v.TryGetProperty("Country", out var co) ? co.GetString() ?? "" : "",
                            IPs = v.TryGetProperty("IPs", out var ips) && ips.ValueKind == JsonValueKind.Array
                                ? ips.EnumerateArray()
                                     .Select(ip => ip.GetString() ?? "")
                                     .Where(ip => !string.IsNullOrWhiteSpace(ip))
                                     .ToList()
                                : new List<string>(),
                        });
                    }
                }

                App.Logger?.WriteLine(LOG_IDENT, $"Loaded {result.Count} datacenter ranges");
            }
            catch (Exception ex)
            {
                App.Logger?.WriteLine(LOG_IDENT, $"Failed to load datacenter table: {ex.Message}");
            }

            return result;
        }

        /// <summary>Friendly region names for a picker, e.g. "Chicago, USA".</summary>
        public static List<string> DistinctRegions() =>
            Table
                .Select(FriendlyName)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct()
                .OrderBy(s => s)
                .ToList();

        public static string FriendlyName(Datacenter dc)
        {
            if (!string.IsNullOrWhiteSpace(dc.City))
                return string.IsNullOrWhiteSpace(dc.Country) ? dc.City : $"{dc.City}, {dc.Country}";
            return dc.Region;
        }

        /// <summary>Returns the datacenter an IP belongs to, or null if unknown.</summary>
        public static Datacenter? Resolve(string? ip)
        {
            if (string.IsNullOrWhiteSpace(ip) || !IPAddress.TryParse(ip, out IPAddress? addr))
                return null;

            foreach (Datacenter dc in Table)
            {
                if (CidrMatch(addr, dc.Cidr))
                    return dc;
            }

            return null;
        }

        /// <summary>Friendly region name for an IP, or null.</summary>
        public static string? RegionForIp(string? ip)
        {
            Datacenter? dc = Resolve(ip);
            return dc is null ? null : FriendlyName(dc);
        }

        /// <summary>
        /// Pings representative Roblox datacenter addresses and ranks regions
        /// that answer ICMP. Some networks/datacenters block ICMP, so an empty
        /// result is expected and is not treated as an error.
        /// </summary>
        public static async Task<List<RegionProbe>> ProbeRegionsAsync(int timeoutMs = 850)
        {
            var groups = Table
                .GroupBy(FriendlyName)
                .Where(group => !string.IsNullOrWhiteSpace(group.Key))
                .ToList();

            async Task<RegionProbe?> ProbeGroupAsync(IGrouping<string, Datacenter> group)
            {
                long best = long.MaxValue;
                foreach (string ip in group.SelectMany(dc => dc.IPs).Distinct().Take(2))
                {
                    try
                    {
                        using var ping = new Ping();
                        PingReply reply = await ping.SendPingAsync(ip, timeoutMs);
                        if (reply.Status == IPStatus.Success)
                            best = Math.Min(best, reply.RoundtripTime);
                    }
                    catch
                    {
                        // ICMP may be blocked locally or by the datacenter.
                    }
                }

                return best == long.MaxValue ? null : new RegionProbe(group.Key, best);
            }

            RegionProbe?[] results = await Task.WhenAll(groups.Select(ProbeGroupAsync));
            return results
                .Where(result => result is not null)
                .Select(result => result!)
                .OrderBy(result => result.LatencyMs)
                .ToList();
        }

        private static bool CidrMatch(IPAddress address, string cidr)
        {
            string[] parts = cidr.Split('/');
            if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out IPAddress? network) || !int.TryParse(parts[1], out int prefix))
                return false;

            byte[] addrBytes = address.GetAddressBytes();
            byte[] netBytes = network.GetAddressBytes();
            if (addrBytes.Length != netBytes.Length)
                return false;

            int fullBytes = prefix / 8;
            int remainingBits = prefix % 8;

            for (int i = 0; i < fullBytes; i++)
            {
                if (addrBytes[i] != netBytes[i])
                    return false;
            }

            if (remainingBits == 0)
                return true;

            int mask = (byte)(0xFF << (8 - remainingBits));
            return (addrBytes[fullBytes] & mask) == (netBytes[fullBytes] & mask);
        }
    }
}
