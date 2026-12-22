using System;
using PublicIpChecker.UI;
using WUH.Shared;

namespace PublicIpChecker
{
    internal static class Program
    {
        [STAThread]
        private static void Main() => UtilityForm.RunApp("Public IP Checker", () => new MainForm());
    }
}
