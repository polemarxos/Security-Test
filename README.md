# Security Test

Small Windows app (VB.NET, .NET 10, WinForms) that checks whether your protection reacts.

## Screenshots

<p align="center">
  <img src="docs/screenshots/results.png" alt="Security Test showing a score of 87 with the antivirus results and the details panel" width="720">
</p>

<p align="center"><i>A finished test: score ring, summary cards, results grouped by area, and the details panel with Fix and Ignore.</i></p>

<p align="center">
  <img src="docs/screenshots/start-screen.png" alt="Security Test start screen in the dark theme" width="720">
</p>

<p align="center"><i>The start screen (dark theme; a light theme is one click away).</i></p>

## What it checks

- **Antivirus**: registered products (also third-party), Microsoft Defender state, and the harmless EICAR test file in four forms (file, renamed .txt, inside a ZIP, web download) with the time the antivirus needed.
- **Firewall**: registered products (also third-party), Windows Firewall profiles, outgoing connection tests, proxy / VPN.
- **Windows protection**: UAC, SmartScreen, Secure Boot, BitLocker, TPM, restart pending.
- **Ransomware and exposure**: Controlled folder access (judged only when Defender is your antivirus), OneDrive backup, Remote Desktop, SMBv1, Guest account, unsigned startup programs, exploit protection.
- Score 0-100, "changes since the last run", Fix buttons that open the right Windows page, an Ignore list for expected results, report as TXT / HTML / JSON, history with a chart, dark/light theme, Greek and English.

Some checks (BitLocker, sometimes TPM) need administrator rights; without them they show "Unknown".
Outgoing connections are allowed by default in Windows Firewall, so "allowed" is shown as information, not as a failure.

## Command line
```
SecurityTest.exe --silent [--json] [--out report.html] [--lang el|en] [--no-history] [--offline]
```
Exit code: 0 = no failed check, 1 = at least one failed check, 2 = error.

## Build
```
dotnet build SecurityTest/SecurityTest.vbproj
dotnet test tests/SecurityTest.Tests/SecurityTest.Tests.vbproj
```
The EICAR string is the standard antivirus test file; it is not a virus.
