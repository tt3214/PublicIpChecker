using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PublicIpChecker.Core;
using PublicIpChecker.Net;
using WUH.Shared;

namespace PublicIpChecker.UI
{
    public sealed class MainForm : UtilityForm
    {
        private const string Unreachable = "Could not reach the IP service. Are you connected to the internet?";

        private readonly StatusPanel _summary;
        private readonly Label _v4, _v6, _location, _network, _local, _gateway, _footer;
        private readonly Button _refresh, _copyIp, _copyAll;
        private CancellationTokenSource _cts;
        private Snapshot _snapshot;

        public MainForm() : base("Public IP Checker", "Shows your public IP address and network.", 460)
        {
            _summary = NewStatusPanel();
            _summary.Margin = new Padding(0, 0, 0, S(12));
            Root.Controls.Add(_summary);

            var table = new TableLayoutPanel
            {
                ColumnCount = 2,
                AutoSize = true,
                BackColor = Theme.Surface,
                Padding = new Padding(S(14), S(8), S(14), S(8)),
                Margin = new Padding(0, 0, 0, S(12)),
                MinimumSize = new Size(ContentWidth, 0),
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(132)));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ContentWidth - S(28) - S(132)));
            _v4 = AddRow(table, "Public IPv4", true);
            _v6 = AddRow(table, "Public IPv6", true);
            _location = AddRow(table, "Location (approx.)");
            _network = AddRow(table, "Provider network");
            _local = AddRow(table, "This PC (local)");
            _gateway = AddRow(table, "Router (gateway)");
            Root.Controls.Add(table);

            _refresh = PrimaryButton("Refresh", 96);
            _copyIp = SecondaryButton("Copy IP", 96);
            _copyAll = SecondaryButton("Copy all", 96);
            var close = SecondaryButton("Close", 80);
            _refresh.Click += async (s, e) => await RefreshAsync();
            _copyIp.Click += (s, e) => CopyText(_snapshot?.PrimaryIp, _copyIp, "Copy IP");
            _copyAll.Click += (s, e) => CopyText(_snapshot == null ? null : Snapshot.Report(_snapshot, Version, DateTime.Now.ToString("yyyy-MM-dd HH:mm")), _copyAll, "Copy all");
            close.Click += (s, e) => Close();
            Root.Controls.Add(ButtonRow(close, _refresh, _copyAll, _copyIp));

            _footer = FooterLabel("");
            Root.Controls.Add(_footer);
            SetFooter(null);
            AcceptButton = _refresh;
            CancelButton = close;
        }

        private Label AddRow(TableLayoutPanel table, string name, bool strong = false)
        {
            var label = new Label { Text = name, AutoSize = true, ForeColor = Theme.MutedText, Margin = new Padding(0, S(5), S(8), S(5)), UseMnemonic = false };
            var value = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(ContentWidth - S(28) - S(140), 0),
                ForeColor = Theme.Text,
                Font = new Font(strong ? "Segoe UI Semibold" : "Segoe UI", 9.75f),
                Margin = new Padding(0, S(5), 0, S(5)),
                UseMnemonic = false,
                Text = "…",
            };
            table.Controls.Add(label);
            table.Controls.Add(value);
            return value;
        }

        private void SetFooter(Snapshot s)
        {
            _footer.Text = "Version " + Version + "  ·  Contacts " +
                (s == null || s.Contacted.Count == 0 ? "Cloudflare (1.1.1.1), and ipify.org only if Cloudflare cannot be reached" : s.ServicesText) +
                ". No account is needed, nothing is stored and nothing is changed on this PC.";
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            await RefreshAsync();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cts?.Cancel();
            base.OnFormClosing(e);
        }

        private async Task RefreshAsync()
        {
            if (_cts != null) return;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _refresh.Enabled = false;
            _copyIp.Enabled = false;
            _copyAll.Enabled = false;
            _summary.Show(StatusKind.Progress, "Looking up your public address…");
            foreach (var l in new[] { _v4, _v6, _location, _network }) l.Text = "…";

            try
            {
                var useSample = Environment.GetEnvironmentVariable("WUH_SAMPLE") ?? "";
                Snapshot snap;
                if (useSample == "1" || useSample == "no-ipv6")
                {
                    snap = useSample == "1" ? Snapshot.Sample() : Snapshot.SampleNoIPv6();
                }
                else
                {
                    TextFetcher.EnableModernTls();
                    snap = await Task.Run(() => Lookup.Run(TextFetcher.Get, token));
                    await Task.Run(() => LocalInfo.Fill(snap));
                }
                if (useSample != "") { snap.LocalIPv4 = "192.168.1.24"; snap.Gateway = "192.168.1.1"; }
                Show(snap);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                _summary.Show(StatusKind.Error, Unreachable, ex.GetType().Name);
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                if (!IsDisposed) _refresh.Enabled = true;
            }
        }

        private void Show(Snapshot s)
        {
            _snapshot = s;
            _v4.Text = s.IPv4 ?? Snapshot.NoIPv4;
            _v6.Text = s.IPv6 ?? Snapshot.NoIPv6;
            _location.Text = s.Location ?? Snapshot.NotFound;
            _network.Text = s.Network ?? Snapshot.NotFound;
            _local.Text = s.LocalIPv4 ?? Snapshot.NotFound;
            _gateway.Text = s.Gateway ?? Snapshot.NotFound;
            SetFooter(s);
            _copyIp.Enabled = s.HasPublicIp;
            _copyAll.Enabled = true;
            if (!s.HasPublicIp)
                _summary.Show(StatusKind.Error, Unreachable, "Your local details are still shown below. Contacted: " + s.ServicesText);
            else if (s.IPv4 == null)
                _summary.Show(StatusKind.Warning, "Only an IPv6 address was found.", "No public IPv4 address could be read.");
            else
                _summary.Show(StatusKind.Success, "Your public IP address is " + s.IPv4, s.IPv6 == null ? "This connection has no IPv6 internet. That is normal on many networks." : null);
        }

        private void CopyText(string text, Button button, string original)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                Clipboard.SetText(text);
                button.Text = "Copied";
                var t = new System.Windows.Forms.Timer { Interval = 2000 };
                t.Tick += (s, e) => { button.Text = original; t.Dispose(); };
                t.Start();
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                // Clipboard busy: try again.
            }
        }
    }
}
