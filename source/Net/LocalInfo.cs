using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PublicIpChecker.Net
{
    /// <summary>The PC's own IPv4 address and router, read from Windows. No network request.</summary>
    public static class LocalInfo
    {
        private static readonly string[] VirtualHints = { "virtual", "hyper-v", "vmware", "virtualbox", "vpn", "tap-", "wan miniport", "loopback", "bluetooth" };

        public static void Fill(Core.Snapshot s)
        {
            try
            {
                var best = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                                n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                                n.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                    .Select(n => new
                    {
                        Props = n.GetIPProperties(),
                        Virtual = VirtualHints.Any(h => (n.Description + " " + n.Name).ToLowerInvariant().Contains(h)),
                    })
                    .Where(x => x.Props.UnicastAddresses.Any(a => a.Address.AddressFamily == AddressFamily.InterNetwork))
                    .OrderByDescending(x => x.Props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any)))
                    .ThenBy(x => x.Virtual)
                    .FirstOrDefault();
                if (best == null) return;
                var ip = best.Props.UnicastAddresses.First(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Address;
                if (!ip.ToString().StartsWith("169.254.")) s.LocalIPv4 = ip.ToString();
                var gw = best.Props.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any));
                if (gw != null) s.Gateway = gw.Address.ToString();
            }
            catch (NetworkInformationException) { /* leave blank */ }
        }
    }
}
