using System;
using System.IO;
using System.Net;
using System.Text;
using PublicIpChecker.Core;

namespace PublicIpChecker.Net
{
    /// <summary>Downloads a small text page over HTTPS. Throws on any problem.</summary>
    public static class TextFetcher
    {
        public const string UserAgent = "WindowsUtilityHub-PublicIPChecker";
        public const int TimeoutMs = 5000;

        public static void EnableModernTls()
        {
            // net48: Tls12 = 3072, Tls13 = 12288 (the enum member may not exist on older frameworks).
            var protocols = ServicePointManager.SecurityProtocol | (SecurityProtocolType)3072;
            try { protocols |= (SecurityProtocolType)12288; } catch (Exception) { /* not supported here */ }
            ServicePointManager.SecurityProtocol = protocols;
        }

        public static string Get(string url)
        {
            if (!url.StartsWith("https://", StringComparison.Ordinal)) throw new ArgumentException("HTTPS only");
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.UserAgent = UserAgent;
            request.Timeout = TimeoutMs;
            request.ReadWriteTimeout = TimeoutMs;
            request.AllowAutoRedirect = false;
            request.KeepAlive = false;
            request.Accept = "text/plain";
            using (var response = (HttpWebResponse)request.GetResponse())
            {
                if (response.StatusCode != HttpStatusCode.OK) throw new IOException("Unexpected status");
                if (response.ContentLength > Parsing.MaxBodyBytes) throw new IOException("Response too large");
                using (var stream = response.GetResponseStream())
                {
                    var buffer = new byte[Parsing.MaxBodyBytes + 1];
                    var total = 0;
                    int read;
                    while (total < buffer.Length && (read = stream.Read(buffer, total, buffer.Length - total)) > 0) total += read;
                    if (total > Parsing.MaxBodyBytes) throw new IOException("Response too large");
                    return Encoding.UTF8.GetString(buffer, 0, total);
                }
            }
        }
    }
}
