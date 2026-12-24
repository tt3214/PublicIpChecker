# Public IP Checker

Shows your public IP address, approximate location and network, plus this PC's local address and router.
Part of Windows Utility Hub. One small `.exe`, no installer, no administrator rights.

## What it shows
| Item | Where it comes from |
|---|---|
| Public IPv4 | Cloudflare `https://1.1.1.1/cdn-cgi/trace` (fallback: `https://api.ipify.org`) |
| Public IPv6, or "No IPv6 internet" | Cloudflare `https://[2606:4700:4700::1111]/cdn-cgi/trace` (fallback: `https://api6.ipify.org`) |
| Location (country) | The `loc=` country code from Cloudflare, turned into a name with .NET `RegionInfo`. Cities are not shown: Cloudflare does not give one. |
| Provider network | The `colo=` Cloudflare data centre that answered. It is near you, so it hints at your region. |
| This PC and router | Read from Windows (no network request). |

Buttons: **Copy IP** (IPv4, or IPv6 if there is no IPv4), **Copy all** (plain-text report), **Refresh**, **Close**.
The footer lists the services that were actually contacted.

## Rules for the services
Free, no account, no API key, and fine for a distributed free app. Services with non-commercial-only
free tiers or keys are not used. Every request is HTTPS (TLS 1.2 or newer), has a 5 second timeout, a
4 KB response limit and the User-Agent `WindowsUtilityHub-PublicIPChecker`. Every value is checked
before it is shown: addresses must parse as IPv4 or IPv6, country codes must be two letters.

## Privacy
Only the requests above are made. Nothing is sent except the normal web request, and nothing is stored.
The services see your public IP address, as every website does. No telemetry.

## Build and test
```powershell
cd source; dotnet build -c Release                  # bin\Release\net48\PublicIpChecker.exe
cd ..\tests; dotnet run -c Release                  # unit tests
dotnet run -c Release -- --live                     # also asks the real services (prints only yes/no)
```
Shared UI code: `shared` (imported through `Utility.props`).

## Screenshots
Screenshots use documentation-only sample data, so they never show a real address:
`WUH_SAMPLE=1` (IPv4 203.0.113.45, IPv6 2001:db8::45) or `WUH_SAMPLE=no-ipv6`.
Without the variable the app always asks the real services.

## Download and verify
- Download `PublicIpChecker.exe` and `SHA256.txt` from the [latest release](https://github.com/tt3214/PublicIpChecker/releases/latest).
- Check the file before running it: `(Get-FileHash .\PublicIpChecker.exe -Algorithm SHA256).Hash` must equal the value in `SHA256.txt`.
- Or build it yourself from this source with the .NET SDK: `dotnet build source -c Release`, and run the tests with `dotnet run -c Release --project tests`.
- The exe is not code-signed yet, so Windows SmartScreen may warn on first run.

## Repository layout
- `source/`: the app. `tests/`: dependency-free test runner. `docs/`: testing notes. `assets/`: icon and screenshots.
- `shared/`: the window, theme and button code that every NeatExe tool compiles into its exe (an identical copy is in each tool's repository).

## More free Windows tools
Part of **[NeatExe](https://neatexe.com)**, a collection of free, portable Windows tools. See the [full list of tools](https://github.com/tt3214/windows-utility-hub), each open source with checksummed releases.

Tool page with download and checksum: https://neatexe.com/tools/public-ip-checker

## Licence
[MIT](LICENSE).
