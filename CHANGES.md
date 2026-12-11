# Changes

## 2.3.0
- New professional window: dark header with a score ring, summary cards (passed / warnings / failed), grouped results list with status badges, a details panel for the selected result with Fix and Ignore buttons, flat modern buttons, progress bar while testing.
- Keyboard: Up / Down arrows move through the results.
- Dark title bar in the dark theme (Windows 10 2004 and later).

## 2.2.0
- Ransomware: Controlled folder access state. With a third-party antivirus it shows information with the product name (Defender's shield is inactive then), not a failure. Also shows whether Documents are backed up by OneDrive.
- Exposure checks: Remote Desktop, SMBv1, Guest account, unsigned startup programs; exploit protection (DEP, ASLR, SEHOP).
- "Changes since the last run" (outcome and score differences) in the window and in all reports.
- Fix buttons that open the right Windows Security / Settings page; Ignore button (and an Ignored list) for results that are expected; ignored results are shown but not scored.
- Score chart in the History window.
- Dark and light theme, bigger window, "Skip internet tests" switch (also `--offline`).
- Fix: the project did not import System.Windows.Forms / System.Drawing (build errors in 2.1.0).
- Release workflow can sign the exes with SignPath once its variables and secret exist.

## 2.1.0
- Rewritten for .NET 10 (was .NET Framework 4.5): async checks, no `On Error`, no `C:\` writes, no administrator rights needed.
- Antivirus: products and state from Windows Security Center (third-party products included), Microsoft Defender status (real-time, signatures, last scan, tamper protection), EICAR as .com, as .txt, inside a ZIP and as a web download, with the detection time.
- Firewall: products from Security Center (third-party included), Windows Firewall profiles with default actions, outgoing connection tests (ports 80, 443, 21, 22, 25, 3389), proxy / VPN detection.
- Windows protection: UAC, SmartScreen, Secure Boot, BitLocker, TPM, restart pending.
- Score (0-100) with a hint for each problem; Copy / Save report (TXT, HTML, JSON); history of past runs.
- Command line: `SecurityTest.exe --silent [--json] [--out file] [--lang el|en] [--no-history]`; exit code 0 / 1 / 2.
- Greek and English interface (follows Windows, or `--lang`).
- Self-update from GitHub Releases; automatic build and release workflow.

## 1.0
- First version: EICAR file test and one outgoing connection test.
