# Public IP Checker: testing record

Only results that were actually observed are recorded here.

## Environment
| | |
|---|---|
| OS | Windows 11 Home 26H2 (build 26300) |
| Network | Home connection with IPv4 only (no IPv6 internet) |
| Date | 2026-12-20 |

## Automated tests
`cd tests; dotnet run -c Release -- --live`: 59 passed, 0 failed (57 without `--live`, which the release build runs).
- Parsing: valid and bad IPv4 and IPv6 text, Cloudflare trace pages (normal, Windows line endings, missing, odd and repeated lines, HTML, empty, over 4 KB), ipify text, country codes and names, data centre codes.
- Lookup logic with fake pages: Cloudflare only, no IPv6, ipify fallback, captive-portal HTML, nothing reachable, cancellation, and that only the four documented HTTPS addresses are requested.
- Report text and the documentation-only sample data.
- Live: the real services returned a valid IPv4 address (yes), a valid IPv6 address (no, this network has none), a country (yes) and a data centre (yes). Total time about 0.1 to 0.2 s. The ipify fallback address also returned a valid IPv4 address (yes). The addresses themselves are never printed.

## Manual checks
- [x] Opened the release exe against the real services: it showed a public IPv4, "No IPv6 internet", a country, a data centre, the local address and the router (2026-12-20). The values are not recorded here.
- [x] Sample screenshots in light and dark mode, with and without IPv6, checked for clipped text (2026-12-20).
- [ ] Copy IP and Copy all pressed on real hardware and pasted into Notepad.

## Not yet tested
- [ ] A network with working IPv6.
- [ ] No internet at all (the error message in the real app).
- [ ] A captive portal, a proxy or a firewall that blocks 1.1.1.1.
- [ ] The ipify fallback inside the app (tested in unit tests and as a live request only).
- [ ] A VPN (the address shown should be the VPN's).
- [ ] Windows 10.
- [ ] High DPI (150 % and above).
