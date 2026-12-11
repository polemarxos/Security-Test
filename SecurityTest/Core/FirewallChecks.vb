Imports System.Net.NetworkInformation
Imports System.Net.Sockets
Imports System.Text.Json
Imports System.Threading
Imports Microsoft.Win32

Public NotInheritable Class FirewallChecks

    Private Shared ReadOnly ConnectTimeout As TimeSpan = TimeSpan.FromSeconds(5)

    Private Shared ReadOnly Property G As String
        Get
            Return Loc.T("Firewall", "Τείχος προστασίας")
        End Get
    End Property

    Private Sub New()
    End Sub

    Public Shared Async Function RunAsync(ct As CancellationToken, Optional skipInternet As Boolean = False) As Task(Of List(Of CheckResult))
        Dim results As New List(Of CheckResult)

        Dim products = Await SecurityCenter.GetAsync("FirewallProduct", ct).ConfigureAwait(False)
        results.Add(ProductsResult(products))
        Dim thirdParty As Boolean = products IsNot Nothing AndAlso
            products.Any(Function(p) p.Enabled AndAlso SecurityCenter.IsThirdParty(p))

        Dim profilesJson As String = Await Shell.QueryJsonAsync(
            "Get-NetFirewallProfile | Select-Object Name," &
            "@{n='Enabled';e={""$($_.Enabled)""}},@{n='In';e={""$($_.DefaultInboundAction)""}},@{n='Out';e={""$($_.DefaultOutboundAction)""}}", ct).ConfigureAwait(False)
        results.AddRange(ProfileResults(profilesJson, thirdParty))

        ' Outgoing connections. Allowed is normal for Windows Firewall (its default), so it is only information.
        If Not skipInternet Then
            Dim ports = Await Task.WhenAll(
                OutgoingAsync("www.google.com", 80, ct),
                OutgoingAsync("www.google.com", 443, ct),
                OutgoingAsync("portquiz.net", 21, ct),
                OutgoingAsync("portquiz.net", 22, ct),
                OutgoingAsync("portquiz.net", 25, ct),
                OutgoingAsync("portquiz.net", 3389, ct)).ConfigureAwait(False)
            results.AddRange(ports)
        End If

        results.Add(ProxyVpnResult())
        Return results
    End Function

    ' ---------- products and profiles ----------

    Public Shared Function ProductsResult(products As List(Of ProductInfo)) As CheckResult
        Dim title As String = Loc.T("Firewall products", "Προϊόντα τείχους προστασίας")
        If products Is Nothing Then
            Return CheckResult.Make(G, "fw-products", title, Outcome.Info,
                Loc.T("Windows did not report the installed firewall (some products do not register).",
                      "Τα Windows δεν ανέφεραν το τείχος προστασίας (ορισμένα προϊόντα δεν καταχωρούνται)."))
        End If
        Dim active = products.Where(Function(p) p.Enabled).ToList()
        If active.Count = 0 Then
            Return CheckResult.Make(G, "fw-products", title, Outcome.Fail,
                If(products.Count = 0, Loc.T("No firewall is registered.", "Δεν υπάρχει καταχωρημένο τείχος προστασίας."),
                   Loc.T("Installed but off: ", "Εγκατεστημένο αλλά απενεργοποιημένο: ") & String.Join(", ", products.Select(Function(p) p.Name))),
                Loc.T("Turn on Windows Firewall or your firewall product.", "Ενεργοποιήστε το Τείχος προστασίας των Windows ή το προϊόν σας."))
        End If
        Return CheckResult.Make(G, "fw-products", title, Outcome.Pass, String.Join(", ", active.Select(Function(p) p.Name)) & Loc.T(" (on)", " (ενεργό)"))
    End Function

    Public Shared Function ProfileResults(json As String, thirdPartyActive As Boolean) As List(Of CheckResult)
        Dim list As New List(Of CheckResult)
        If String.IsNullOrWhiteSpace(json) Then
            list.Add(CheckResult.Make(G, "fw-profiles", Loc.T("Windows Firewall profiles", "Προφίλ Τείχους προστασίας Windows"), Outcome.Unknown,
                Loc.T("Status not available.", "Η κατάσταση δεν είναι διαθέσιμη.")))
            Return list
        End If
        Try
            Using doc As JsonDocument = JsonDocument.Parse(json)
                For Each el In JsonUtil.Items(doc.RootElement)
                    Dim name As String = JsonUtil.Str(el, "Name")
                    Dim enabled As Boolean = JsonUtil.Str(el, "Enabled").Equals("True", StringComparison.OrdinalIgnoreCase)
                    Dim inAct As String = JsonUtil.Str(el, "In")
                    Dim outAct As String = JsonUtil.Str(el, "Out")
                    Dim title As String = Loc.T("Windows Firewall - ", "Τείχος προστασίας Windows - ") & name
                    Dim detail As String = If(enabled, Loc.T("on", "ενεργό"), Loc.T("off", "ανενεργό")) &
                        Loc.T(", incoming: ", ", εισερχόμενα: ") & inAct & Loc.T(", outgoing: ", ", εξερχόμενα: ") & outAct
                    If Not enabled Then
                        If thirdPartyActive Then
                            list.Add(CheckResult.Make(G, "fw-" & name.ToLowerInvariant(), title, Outcome.Info,
                                detail & Loc.T(" (normal while a third-party firewall is active)", " (φυσιολογικό όσο ενεργό είναι άλλο τείχος προστασίας)")))
                        Else
                            list.Add(CheckResult.Make(G, "fw-" & name.ToLowerInvariant(), title, Outcome.Fail, detail,
                                Loc.T("Windows Security > Firewall & network protection > turn it on.",
                                      "Ασφάλεια Windows > Τείχος προστασίας και προστασία δικτύου > ενεργοποιήστε το.")))
                        End If
                    ElseIf inAct.Equals("Allow", StringComparison.OrdinalIgnoreCase) Then
                        list.Add(CheckResult.Make(G, "fw-" & name.ToLowerInvariant(), title, Outcome.Warn, detail,
                            Loc.T("Incoming connections are allowed by default; set the default to Block.",
                                  "Οι εισερχόμενες συνδέσεις επιτρέπονται από προεπιλογή· ορίστε το σε Block.")))
                    Else
                        list.Add(CheckResult.Make(G, "fw-" & name.ToLowerInvariant(), title, Outcome.Pass, detail))
                    End If
                Next
            End Using
        Catch ex As JsonException
            list.Add(CheckResult.Make(G, "fw-profiles", Loc.T("Windows Firewall profiles", "Προφίλ Τείχους προστασίας Windows"), Outcome.Unknown, ex.Message))
        End Try
        Return list
    End Function

    ' ---------- outgoing connections ----------

    Private Shared Async Function OutgoingAsync(host As String, port As Integer, ct As CancellationToken) As Task(Of CheckResult)
        Dim id As String = $"out-{host}-{port}"
        Dim title As String = Loc.T($"Outgoing connection to {host}:{port}", $"Εξερχόμενη σύνδεση προς {host}:{port}")
        Try
            Dim addresses = Await System.Net.Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(False)
            If addresses.Length = 0 Then
                Return CheckResult.Make(G, id, title, Outcome.Unknown, Loc.T("Could not resolve the host.", "Δεν βρέθηκε ο διακομιστής."))
            End If
            Using timeout = CancellationTokenSource.CreateLinkedTokenSource(ct)
                timeout.CancelAfter(ConnectTimeout)
                Using client As New TcpClient()
                    Try
                        Await client.ConnectAsync(addresses(0), port, timeout.Token).ConfigureAwait(False)
                        Return CheckResult.Make(G, id, title, Outcome.Info,
                            Loc.T("Allowed (Windows Firewall allows outgoing by default).", "Επιτρέπεται (το Τείχος προστασίας Windows επιτρέπει τα εξερχόμενα από προεπιλογή)."))
                    Catch ex As OperationCanceledException When Not ct.IsCancellationRequested
                        Return CheckResult.Make(G, id, title, Outcome.Pass, Loc.T("Blocked or timed out.", "Μπλοκαρίστηκε ή έληξε ο χρόνος."))
                    End Try
                End Using
            End Using
        Catch ex As SocketException When ex.SocketErrorCode = SocketError.ConnectionRefused OrElse
                                         ex.SocketErrorCode = SocketError.TimedOut OrElse
                                         ex.SocketErrorCode = SocketError.AccessDenied
            Return CheckResult.Make(G, id, title, Outcome.Pass, Loc.T("Refused (blocked).", "Απορρίφθηκε (μπλοκαρίστηκε)."))
        Catch ex As SocketException
            Return CheckResult.Make(G, id, title, Outcome.Unknown, Loc.T("No network: ", "Χωρίς δίκτυο: ") & ex.SocketErrorCode.ToString())
        End Try
    End Function

    ' ---------- proxy / VPN ----------

    Private Shared Function ProxyVpnResult() As CheckResult
        Dim title As String = Loc.T("Proxy / VPN", "Proxy / VPN")
        Dim found As New List(Of String)
        Try
            For Each nic In NetworkInterface.GetAllNetworkInterfaces()
                If nic.OperationalStatus <> OperationalStatus.Up Then Continue For
                Dim n As String = nic.Name & " " & nic.Description
                If nic.NetworkInterfaceType = NetworkInterfaceType.Tunnel OrElse nic.NetworkInterfaceType = NetworkInterfaceType.Ppp OrElse
                   n.Contains("VPN", StringComparison.OrdinalIgnoreCase) OrElse n.Contains("WireGuard", StringComparison.OrdinalIgnoreCase) OrElse
                   n.Contains("TAP-", StringComparison.OrdinalIgnoreCase) OrElse n.Contains("OpenVPN", StringComparison.OrdinalIgnoreCase) Then
                    found.Add(nic.Name)
                End If
            Next
            If OperatingSystem.IsWindows() Then
                Using key = Registry.CurrentUser.OpenSubKey("Software\Microsoft\Windows\CurrentVersion\Internet Settings")
                    If key IsNot Nothing AndAlso Convert.ToInt32(key.GetValue("ProxyEnable", 0)) = 1 Then
                        found.Add("proxy " & Convert.ToString(key.GetValue("ProxyServer", "")))
                    End If
                End Using
            End If
        Catch ex As Exception When TypeOf ex Is NetworkInformationException OrElse TypeOf ex Is InvalidCastException OrElse TypeOf ex Is UnauthorizedAccessException
        End Try
        Return CheckResult.Make(G, "proxy-vpn", title, Outcome.Info,
            If(found.Count = 0, Loc.T("None detected.", "Δεν εντοπίστηκε."), String.Join(", ", found)))
    End Function

End Class
