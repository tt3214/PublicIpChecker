using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace PublicIpChecker.Core
{
    /// <summary>The values read from a Cloudflare trace page. Null means missing or invalid.</summary>
    public sealed class TraceResult
    {
        public string Ip;
        public string CountryCode;
        public string Colo;
    }

    /// <summary>Pure parsing and validation of what the IP services return. Never trusts the input.</summary>
    public static class Parsing
    {
        /// <summary>Largest response body accepted from any service.</summary>
        public const int MaxBodyBytes = 4096;

        /// <summary>Returns the address in standard text form, or null if the text is not a plain IPv4 or IPv6 address.</summary>
        public static string ValidIp(string text, AddressFamily family)
        {
            if (text == null) return null;
            text = text.Trim();
            if (text.Length == 0 || text.Length > 45) return null;
            foreach (var c in text)
                if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f') && !(c >= 'A' && c <= 'F') && c != '.' && c != ':') return null;
            if (family == AddressFamily.InterNetwork)
            {
                var parts = text.Split('.');
                if (parts.Length != 4) return null;
                foreach (var p in parts)
                {
                    if (p.Length == 0 || p.Length > 3) return null;
                    foreach (var c in p) if (c < '0' || c > '9') return null;
                }
            }
            else if (text.IndexOf(':') < 0) return null;
            IPAddress ip;
            if (!IPAddress.TryParse(text, out ip) || ip.AddressFamily != family) return null;
            return ip.ToString();
        }

        /// <summary>Reads the key=value lines of https://1.1.1.1/cdn-cgi/trace. Odd lines are ignored.</summary>
        public static TraceResult ParseTrace(string body, AddressFamily family)
        {
            var result = new TraceResult();
            if (string.IsNullOrEmpty(body) || body.Length > MaxBodyBytes) return result;
            string ip = null, loc = null, colo = null;
            foreach (var raw in body.Split('\n'))
            {
                var line = raw.Trim();
                var eq = line.IndexOf('=');
                if (eq <= 0) continue;
                var key = line.Substring(0, eq).Trim();
                var value = line.Substring(eq + 1).Trim();
                if (key == "ip" && ip == null) ip = value;
                else if (key == "loc" && loc == null) loc = value;
                else if (key == "colo" && colo == null) colo = value;
            }
            result.Ip = ValidIp(ip, family);
            if (result.Ip == null) return result; // a page without a valid address is not a trace page
            result.CountryCode = ValidCountryCode(loc);
            result.Colo = ValidColo(colo);
            return result;
        }

        /// <summary>The plain-text answer of api.ipify.org / api6.ipify.org.</summary>
        public static string ParseIpify(string body, AddressFamily family)
        {
            if (body == null || body.Length > 64) return null;
            return ValidIp(body, family);
        }

        /// <summary>Two letters A-Z, upper-cased. "XX" (unknown) gives null.</summary>
        public static string ValidCountryCode(string code)
        {
            if (code == null) return null;
            code = code.Trim();
            if (code.Length != 2) return null;
            code = code.ToUpperInvariant();
            foreach (var c in code) if (c < 'A' || c > 'Z') return null;
            return code == "XX" ? null : code;
        }

        /// <summary>A Cloudflare data centre code, for example LHR: 2 to 5 letters or digits.</summary>
        public static string ValidColo(string colo)
        {
            if (colo == null) return null;
            colo = colo.Trim().ToUpperInvariant();
            if (colo.Length < 2 || colo.Length > 5) return null;
            foreach (var c in colo) if (!(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9')) return null;
            return colo;
        }

        /// <summary>English country name for a two-letter code, or null if Windows does not know it.</summary>
        public static string CountryName(string code)
        {
            code = ValidCountryCode(code);
            if (code == null) return null;
            try
            {
                var name = new RegionInfo(code).EnglishName;
                return string.IsNullOrWhiteSpace(name) || name.Equals(code, StringComparison.OrdinalIgnoreCase) ? null : name;
            }
            catch (ArgumentException) { return null; }
        }
    }
}
