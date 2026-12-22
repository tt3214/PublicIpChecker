using System;
using System.Collections.Generic;
using System.Text;

namespace PublicIpChecker.Core
{
    /// <summary>Everything the window shows. Null text means "not found".</summary>
    public sealed class Snapshot
    {
        public string IPv4;
        public string IPv6;
        public string CountryCode;
        public string Colo;
        public string LocalIPv4;
        public string Gateway;
        /// <summary>True when IPv4 could not be found because the services were unreachable.</summary>
        public bool IPv4Failed;
        /// <summary>Host names actually contacted, in order, without duplicates.</summary>
        public List<string> Contacted = new List<string>();

        public bool HasPublicIp => IPv4 != null || IPv6 != null;
        /// <summary>The address Copy IP uses: IPv4 first.</summary>
        public string PrimaryIp => IPv4 ?? IPv6;

        public string Location
        {
            get
            {
                if (CountryCode == null) return null;
                var name = Parsing.CountryName(CountryCode);
                return name == null ? CountryCode : name + " (" + CountryCode + ")";
            }
        }

        public string Network => Colo == null ? null : "Cloudflare data centre " + Colo;

        public string ServicesText => Contacted.Count == 0 ? "none" : string.Join(", ", Contacted);

        public const string NoIPv6 = "No IPv6 internet";
        public const string NoIPv4 = "No IPv4 address found";
        public const string NotFound = "Not available";

        public static string Report(Snapshot s, string version, string when)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Public IP Checker " + version + " report, " + when);
            sb.AppendLine("Public IPv4: " + (s.IPv4 ?? NoIPv4));
            sb.AppendLine("Public IPv6: " + (s.IPv6 ?? NoIPv6));
            sb.AppendLine("Approximate location: " + (s.Location ?? NotFound));
            sb.AppendLine("Provider network: " + (s.Network ?? NotFound));
            sb.AppendLine("This PC (local IPv4): " + (s.LocalIPv4 ?? NotFound));
            sb.AppendLine("Router (default gateway): " + (s.Gateway ?? NotFound));
            sb.AppendLine("Services contacted: " + s.ServicesText);
            sb.AppendLine("Location is a rough estimate based on the IP address.");
            return sb.ToString();
        }

        /// <summary>Documentation-only addresses (RFC 5737 and RFC 3849) for screenshots.</summary>
        public static Snapshot Sample() => new Snapshot
        {
            IPv4 = "203.0.113.45",
            IPv6 = "2001:db8::45",
            CountryCode = "GB",
            Colo = "LHR",
            LocalIPv4 = "192.168.1.24",
            Gateway = "192.168.1.1",
            Contacted = new List<string> { "Cloudflare (1.1.1.1)", "Cloudflare (IPv6)" },
        };

        public static Snapshot SampleNoIPv6()
        {
            var s = Sample();
            s.IPv6 = null;
            s.Contacted = new List<string> { "Cloudflare (1.1.1.1)" };
            return s;
        }
    }
}
