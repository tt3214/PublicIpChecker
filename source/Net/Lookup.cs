using System;
using System.Net.Sockets;
using System.Threading;
using PublicIpChecker.Core;

namespace PublicIpChecker.Net
{
    /// <summary>
    /// Finds the public address. Requests made (and nothing else), all HTTPS GET, nothing sent but the request:
    ///   * https://1.1.1.1/cdn-cgi/trace (Cloudflare): IPv4, country code, data centre
    ///   * https://[2606:4700:4700::1111]/cdn-cgi/trace (Cloudflare): IPv6, country code, data centre
    ///   * only if a Cloudflare request fails: https://api.ipify.org (IPv4) and https://api6.ipify.org (IPv6)
    /// The PC's own address and router come from Windows, with no network request.
    /// </summary>
    public static class Lookup
    {
        public const string CloudflareV4 = "https://1.1.1.1/cdn-cgi/trace";
        public const string CloudflareV6 = "https://[2606:4700:4700::1111]/cdn-cgi/trace";
        public const string IpifyV4 = "https://api.ipify.org";
        public const string IpifyV6 = "https://api6.ipify.org";

        /// <summary>Runs the lookups. <paramref name="fetch"/> returns a page body or throws.</summary>
        public static Snapshot Run(Func<string, string> fetch, CancellationToken ct)
        {
            var s = new Snapshot();
            string country4 = null, colo4 = null, country6 = null, colo6 = null;

            s.IPv4 = Find(fetch, ct, CloudflareV4, "Cloudflare (1.1.1.1)", IpifyV4, "ipify (api.ipify.org)", AddressFamily.InterNetwork, s, out country4, out colo4);
            ct.ThrowIfCancellationRequested();
            s.IPv6 = Find(fetch, ct, CloudflareV6, "Cloudflare (IPv6)", IpifyV6, "ipify (api6.ipify.org)", AddressFamily.InterNetworkV6, s, out country6, out colo6);

            s.CountryCode = country4 ?? country6;
            s.Colo = country4 != null || colo4 != null ? colo4 : colo6;
            s.IPv4Failed = s.IPv4 == null;
            return s;
        }

        private static string Find(Func<string, string> fetch, CancellationToken ct, string cfUrl, string cfName, string fbUrl, string fbName,
            AddressFamily family, Snapshot s, out string country, out string colo)
        {
            country = null; colo = null;
            AddOnce(s, cfName);
            try
            {
                var t = Parsing.ParseTrace(fetch(cfUrl), family);
                if (t.Ip != null) { country = t.CountryCode; colo = t.Colo; return t.Ip; }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { /* try the fallback */ }

            ct.ThrowIfCancellationRequested();
            AddOnce(s, fbName);
            try { return Parsing.ParseIpify(fetch(fbUrl), family); }
            catch (OperationCanceledException) { throw; }
            catch (Exception) { return null; }
        }

        private static void AddOnce(Snapshot s, string name) { if (!s.Contacted.Contains(name)) s.Contacted.Add(name); }
    }
}
