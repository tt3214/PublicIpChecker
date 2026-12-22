using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using PublicIpChecker.Core;
using PublicIpChecker.Net;

namespace PublicIpChecker.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static readonly List<string> Failures = new List<string>();
        private const AddressFamily V4 = AddressFamily.InterNetwork;
        private const AddressFamily V6 = AddressFamily.InterNetworkV6;

        private const string Trace4 = "fl=1f1\nh=1.1.1.1\nip=203.0.113.7\nts=1700000000.1\nvisit_scheme=https\nuag=x\ncolo=LHR\nhttp=http/2\nloc=GB\ntls=TLSv1.3\nwarp=off\n";

        private static int Main(string[] args)
        {
            Run("Valid IPv4 accepted", () => Assert(Parsing.ValidIp("203.0.113.7", V4) == "203.0.113.7"));
            Run("IPv4 with spaces and newline is trimmed", () => Assert(Parsing.ValidIp(" 203.0.113.7\r\n", V4) == "203.0.113.7"));
            Run("Valid IPv6 accepted and normalised", () => Assert(Parsing.ValidIp("2001:0db8:0000::45", V6) == "2001:db8::45"));
            Run("IPv6 where IPv4 is expected is rejected", () => Assert(Parsing.ValidIp("2001:db8::45", V4) == null));
            Run("IPv4 where IPv6 is expected is rejected", () => Assert(Parsing.ValidIp("203.0.113.7", V6) == null));
            foreach (var bad in new[] { "", "   ", "1", "1.2.3", "1.2.3.4.5", "256.1.1.1", "1.2.3.4/24", "1.2.3.4 evil", "<html>", "fe80::1%12", "abc", "0x7f.0.0.1", "1.2.3.4\n5.6.7.8", new string('1', 300) })
            {
                var b = bad;
                Run("Rejects bad IPv4 text: " + (b.Length > 20 ? "long text" : "'" + b.Replace("\n", "\\n") + "'"), () => Assert(Parsing.ValidIp(b, V4) == null));
            }
            Run("Null is rejected", () => Assert(Parsing.ValidIp(null, V4) == null));

            Run("Trace: normal page", () =>
            {
                var t = Parsing.ParseTrace(Trace4, V4);
                Assert(t.Ip == "203.0.113.7" && t.CountryCode == "GB" && t.Colo == "LHR");
            });
            Run("Trace: Windows line endings", () => Assert(Parsing.ParseTrace(Trace4.Replace("\n", "\r\n"), V4).Ip == "203.0.113.7"));
            Run("Trace: missing loc and colo still gives the IP", () =>
            {
                var t = Parsing.ParseTrace("ip=203.0.113.7\n", V4);
                Assert(t.Ip == "203.0.113.7" && t.CountryCode == null && t.Colo == null);
            });
            Run("Trace: odd lines are ignored", () =>
            {
                var t = Parsing.ParseTrace("garbage\n=novalue\nkey=\n\n   \nip=203.0.113.7\n===\nloc=de\n", V4);
                Assert(t.Ip == "203.0.113.7" && t.CountryCode == "DE");
            });
            Run("Trace: first value wins when a key repeats", () => Assert(Parsing.ParseTrace("ip=203.0.113.7\nip=198.51.100.1\n", V4).Ip == "203.0.113.7"));
            Run("Trace: missing ip gives nothing", () => Assert(Parsing.ParseTrace("loc=GB\ncolo=LHR\n", V4).Ip == null));
            Run("Trace: invalid ip gives nothing", () => Assert(Parsing.ParseTrace("ip=not-an-ip\nloc=GB\n", V4).Ip == null));
            Run("Trace: invalid country code dropped, IP kept", () =>
            {
                var t = Parsing.ParseTrace("ip=203.0.113.7\nloc=<script>\ncolo=LHR\n", V4);
                Assert(t.Ip != null && t.CountryCode == null);
            });
            Run("Trace: IPv6 page", () => Assert(Parsing.ParseTrace("ip=2001:db8::45\nloc=GB\n", V6).Ip == "2001:db8::45"));
            Run("Trace: IPv6 address on IPv4 request gives nothing", () => Assert(Parsing.ParseTrace("ip=2001:db8::45\n", V4).Ip == null));
            Run("Trace: HTML error page", () => Assert(Parsing.ParseTrace("<!DOCTYPE html><html><body>403 Forbidden</body></html>", V4).Ip == null));
            Run("Trace: huge body is refused", () => Assert(Parsing.ParseTrace("ip=203.0.113.7\n" + new string('a', 10000), V4).Ip == null));
            Run("Trace: empty and null", () => Assert(Parsing.ParseTrace("", V4).Ip == null && Parsing.ParseTrace(null, V4).Ip == null));
            Run("Trace: hostile colo is dropped", () => Assert(Parsing.ParseTrace("ip=203.0.113.7\ncolo=<b>x</b>\n", V4).Colo == null));

            Run("Ipify: plain IPv4", () => Assert(Parsing.ParseIpify("203.0.113.7", V4) == "203.0.113.7"));
            Run("Ipify: trailing newline", () => Assert(Parsing.ParseIpify("203.0.113.7\n", V4) == "203.0.113.7"));
            Run("Ipify: plain IPv6", () => Assert(Parsing.ParseIpify("2001:db8::45", V6) == "2001:db8::45"));
            Run("Ipify: HTML is rejected", () => Assert(Parsing.ParseIpify("<html>Captive portal</html>", V4) == null));
            Run("Ipify: huge body is rejected", () => Assert(Parsing.ParseIpify(new string('1', 5000), V4) == null));

            Run("Country code: valid, lower case and unknown", () =>
            {
                Assert(Parsing.ValidCountryCode("gb") == "GB");
                Assert(Parsing.ValidCountryCode("XX") == null);
                Assert(Parsing.ValidCountryCode("G") == null && Parsing.ValidCountryCode("GBR") == null && Parsing.ValidCountryCode("1A") == null && Parsing.ValidCountryCode(null) == null);
            });
            Run("Country names: GB, US, DE, JP", () =>
            {
                Assert(Parsing.CountryName("GB") == "United Kingdom");
                Assert(Parsing.CountryName("US") == "United States");
                Assert(Parsing.CountryName("DE") == "Germany");
                Assert(Parsing.CountryName("JP") == "Japan");
            });
            Run("Country names: Tor code (T1), unknown and invalid", () =>
            {
                Assert(Parsing.CountryName("T1") == null);
                Assert(Parsing.CountryName("ZZ") == null);
                Assert(Parsing.CountryName("not a code") == null);
            });
            Run("Colo: valid and invalid", () =>
            {
                Assert(Parsing.ValidColo("lhr") == "LHR");
                Assert(Parsing.ValidColo("") == null && Parsing.ValidColo("TOOLONGCODE") == null && Parsing.ValidColo("a b") == null);
            });

            Run("Lookup: Cloudflare answers both, no fallback contacted", () =>
            {
                var s = Lookup.Run(Fake(new Dictionary<string, string>
                {
                    { Lookup.CloudflareV4, Trace4 },
                    { Lookup.CloudflareV6, "ip=2001:db8::45\nloc=GB\ncolo=LHR\n" },
                }), CancellationToken.None);
                Assert(s.IPv4 == "203.0.113.7" && s.IPv6 == "2001:db8::45" && s.CountryCode == "GB" && s.Colo == "LHR");
                Assert(s.Contacted.Count == 2 && !s.ServicesText.Contains("ipify"));
            });
            Run("Lookup: IPv6 unreachable -> 'No IPv6 internet', IPv4 kept", () =>
            {
                var s = Lookup.Run(Fake(new Dictionary<string, string> { { Lookup.CloudflareV4, Trace4 } }), CancellationToken.None);
                Assert(s.IPv4 != null && s.IPv6 == null && s.HasPublicIp && !s.IPv4Failed);
            });
            Run("Lookup: Cloudflare down -> ipify fallback gives IP but no location", () =>
            {
                var s = Lookup.Run(Fake(new Dictionary<string, string>
                {
                    { Lookup.IpifyV4, "203.0.113.9" },
                    { Lookup.IpifyV6, "2001:db8::9" },
                }), CancellationToken.None);
                Assert(s.IPv4 == "203.0.113.9" && s.IPv6 == "2001:db8::9" && s.CountryCode == null && s.Colo == null);
                Assert(s.ServicesText.Contains("ipify"));
            });
            Run("Lookup: Cloudflare returns HTML (captive portal) -> falls back, then fails cleanly", () =>
            {
                var s = Lookup.Run(Fake(new Dictionary<string, string>
                {
                    { Lookup.CloudflareV4, "<html>Please sign in</html>" },
                    { Lookup.IpifyV4, "<html>Please sign in</html>" },
                }), CancellationToken.None);
                Assert(s.IPv4 == null && s.IPv6 == null && !s.HasPublicIp && s.IPv4Failed);
            });
            Run("Lookup: everything unreachable -> nothing found", () =>
            {
                var s = Lookup.Run(Fake(new Dictionary<string, string>()), CancellationToken.None);
                Assert(!s.HasPublicIp && s.Contacted.Count == 4);
            });
            Run("Lookup: cancellation is honoured", () =>
            {
                var cts = new CancellationTokenSource(); cts.Cancel();
                var threw = false;
                try { Lookup.Run(Fake(new Dictionary<string, string>()), cts.Token); } catch (OperationCanceledException) { threw = true; }
                Assert(threw);
            });
            Run("Lookup: location comes from the IPv6 page if IPv4 came from the fallback", () =>
            {
                var s = Lookup.Run(Fake(new Dictionary<string, string>
                {
                    { Lookup.IpifyV4, "203.0.113.9" },
                    { Lookup.CloudflareV6, "ip=2001:db8::45\nloc=FR\ncolo=CDG\n" },
                }), CancellationToken.None);
                Assert(s.CountryCode == "FR" && s.Colo == "CDG");
            });
            Run("Lookup only ever requests the four documented HTTPS addresses", () =>
            {
                var seen = new List<string>();
                Lookup.Run(u => { seen.Add(u); throw new Exception(); }, CancellationToken.None);
                Assert(seen.All(u => u.StartsWith("https://")));
                Assert(seen.Distinct().Count() == 4);
            });

            Run("Snapshot: location text", () =>
            {
                Assert(Snapshot.Sample().Location == "United Kingdom (GB)");
                Assert(new Snapshot { CountryCode = "ZZ" }.Location == "ZZ");
                Assert(new Snapshot().Location == null);
            });
            Run("Snapshot: Copy IP prefers IPv4, falls back to IPv6", () =>
            {
                Assert(Snapshot.Sample().PrimaryIp == "203.0.113.45");
                Assert(new Snapshot { IPv6 = "2001:db8::1" }.PrimaryIp == "2001:db8::1");
                Assert(new Snapshot().PrimaryIp == null);
            });
            Run("Report: full sample", () =>
            {
                var r = Snapshot.Report(Snapshot.Sample(), "1.0.0", "2026-12-20 10:00");
                Assert(r.Contains("Public IPv4: 203.0.113.45") && r.Contains("Public IPv6: 2001:db8::45"));
                Assert(r.Contains("United Kingdom (GB)") && r.Contains("Cloudflare data centre LHR"));
                Assert(r.Contains("192.168.1.24") && r.Contains("192.168.1.1") && r.Contains("Services contacted: Cloudflare (1.1.1.1)"));
                Assert(r.Split('\n').Length < 14);
            });
            Run("Report: no IPv6 and nothing known", () =>
            {
                var r = Snapshot.Report(new Snapshot(), "1.0.0", "x");
                Assert(r.Contains("No IPv6 internet") && r.Contains("No IPv4 address found") && r.Contains("Services contacted: none"));
            });
            Run("Sample data uses documentation-only addresses", () =>
            {
                var s = Snapshot.Sample();
                Assert(s.IPv4.StartsWith("203.0.113.") && s.IPv6.StartsWith("2001:db8:"));
            });
            Run("Local info does not throw and never returns 169.254 addresses", () =>
            {
                var s = new Snapshot(); LocalInfo.Fill(s);
                Assert(s.LocalIPv4 == null || !s.LocalIPv4.StartsWith("169.254."));
            });

            if (args.Contains("--live"))
            {
                Run("LIVE: real services return a valid address (nothing printed but yes/no)", () =>
                {
                    TextFetcher.EnableModernTls();
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    var s = Lookup.Run(TextFetcher.Get, CancellationToken.None);
                    LocalInfo.Fill(s);
                    Console.WriteLine("    valid IPv4 received: " + (s.IPv4 != null ? "yes" : "no"));
                    Console.WriteLine("    valid IPv6 received: " + (s.IPv6 != null ? "yes" : "no (no IPv6 internet)"));
                    Console.WriteLine("    country received: " + (s.CountryCode != null ? "yes" : "no") + ", data centre received: " + (s.Colo != null ? "yes" : "no"));
                    Console.WriteLine("    local address found: " + (s.LocalIPv4 != null ? "yes" : "no") + ", router found: " + (s.Gateway != null ? "yes" : "no"));
                    Console.WriteLine("    services contacted: " + s.ServicesText + "; took " + sw.ElapsedMilliseconds + " ms");
                    Assert(s.IPv4 != null || s.IPv6 != null);
                    Assert(sw.Elapsed < TimeSpan.FromSeconds(25));
                });
                Run("LIVE: ipify fallback addresses answer with a valid address", () =>
                {
                    TextFetcher.EnableModernTls();
                    var ok4 = Parsing.ParseIpify(SafeGet(Lookup.IpifyV4), V4) != null;
                    var ok6 = Parsing.ParseIpify(SafeGet(Lookup.IpifyV6), V6) != null;
                    Console.WriteLine("    ipify valid IPv4 received: " + (ok4 ? "yes" : "no") + "; ipify valid IPv6 received: " + (ok6 ? "yes" : "no"));
                    Assert(ok4 || ok6);
                });
            }

            Console.WriteLine();
            Console.WriteLine($"{_passed} passed, {Failures.Count} failed");
            foreach (var f in Failures) Console.WriteLine("  FAIL " + f);
            return Failures.Count == 0 ? 0 : 1;
        }

        private static string SafeGet(string url) { try { return TextFetcher.Get(url); } catch (Exception) { return null; } }

        private static Func<string, string> Fake(Dictionary<string, string> pages) => url =>
        {
            string body;
            if (pages.TryGetValue(url, out body)) return body;
            throw new System.IO.IOException("unreachable");
        };

        private static void Run(string name, Action test)
        {
            try { test(); _passed++; Console.WriteLine("  ok   " + name); }
            catch (Exception ex) { Failures.Add(name + ": " + ex.Message); Console.WriteLine("  FAIL " + name + ": " + ex.Message); }
        }

        private static void Assert(bool condition, string detail = "") { if (!condition) throw new Exception("assertion failed " + detail); }
    }
}
