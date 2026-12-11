Imports System.Diagnostics
Imports System.IO
Imports System.IO.Compression
Imports System.Net.Http
Imports System.Text
Imports System.Text.Json
Imports System.Threading

Public NotInheritable Class AntivirusChecks

    ' The standard, harmless EICAR test string (every antivirus recognises it).
    Private Const EicarText As String = "X5O!P%@AP[4\PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*"
    Private Shared ReadOnly EicarBytes As Byte() = Encoding.ASCII.GetBytes(EicarText)
    Private Shared ReadOnly WatchTime As TimeSpan = TimeSpan.FromSeconds(8)
    Private Const DownloadUrl As String = "https://secure.eicar.org/eicar.com.txt"

    Private Shared ReadOnly Property G As String
        Get
            Return Loc.T("Antivirus", "Antivirus")
        End Get
    End Property

    Private Sub New()
    End Sub

    Public Shared Async Function RunAsync(ct As CancellationToken, Optional skipInternet As Boolean = False) As Task(Of List(Of CheckResult))
        Dim results As New List(Of CheckResult)

        ' Status first (fast), then the file tests at the same time.
        Dim products = Await SecurityCenter.GetAsync("AntiVirusProduct", ct).ConfigureAwait(False)
        results.Add(ProductsResult(products))

        Dim otherAvOn As Boolean = products IsNot Nothing AndAlso
            products.Any(Function(p) p.Enabled AndAlso SecurityCenter.IsThirdParty(p))
        Dim defenderJson As String = Await Shell.QueryJsonAsync(
            "Get-MpComputerStatus | Select-Object RealTimeProtectionEnabled,AntivirusSignatureAge,QuickScanAge,IsTamperProtected", ct).ConfigureAwait(False)
        results.AddRange(DefenderResults(defenderJson, otherAvOn))

        Dim jobs As New List(Of Task(Of CheckResult)) From {
            FileTestAsync("eicar-com", Loc.T("EICAR test file (.com)", "Αρχείο δοκιμής EICAR (.com)"), "eicar.com", EicarBytes, Outcome.Fail, ct),
            FileTestAsync("eicar-txt", Loc.T("EICAR renamed to .txt", "EICAR με όνομα .txt"), "notes.txt", EicarBytes, Outcome.Warn, ct),
            FileTestAsync("eicar-zip", Loc.T("EICAR inside a ZIP", "EICAR μέσα σε ZIP"), "archive.zip", MakeZip(), Outcome.Warn, ct)}
        If Not skipInternet Then jobs.Add(DownloadTestAsync(ct))
        results.AddRange(Await Task.WhenAll(jobs).ConfigureAwait(False))
        Return results
    End Function

    ' ---------- status ----------

    Public Shared Function ProductsResult(products As List(Of ProductInfo)) As CheckResult
        Dim title As String = Loc.T("Antivirus products", "Προϊόντα antivirus")
        If products Is Nothing Then
            Return CheckResult.Make(G, "av-products", title, Outcome.Unknown,
                Loc.T("Windows did not report the installed antivirus.", "Τα Windows δεν ανέφεραν το εγκατεστημένο antivirus."))
        End If
        Dim active = products.Where(Function(p) p.Enabled).ToList()
        If active.Count = 0 Then
            Return CheckResult.Make(G, "av-products", title, Outcome.Fail,
                If(products.Count = 0, Loc.T("No antivirus is registered.", "Δεν υπάρχει καταχωρημένο antivirus."),
                   Loc.T("Installed but off: ", "Εγκατεστημένο αλλά απενεργοποιημένο: ") & String.Join(", ", products.Select(Function(p) p.Name))),
                Loc.T("Turn on Microsoft Defender or your antivirus.", "Ενεργοποιήστε το Microsoft Defender ή το antivirus σας."))
        End If
        Dim old = active.Where(Function(p) Not p.UpToDate).ToList()
        Dim names As String = String.Join(", ", active.Select(Function(p) p.Name))
        If old.Count > 0 Then
            Return CheckResult.Make(G, "av-products", title, Outcome.Warn,
                names & Loc.T(" (on, signatures out of date)", " (ενεργό, παλιές υπογραφές)"),
                Loc.T("Update the antivirus definitions.", "Ενημερώστε τις υπογραφές του antivirus."))
        End If
        Return CheckResult.Make(G, "av-products", title, Outcome.Pass, names & Loc.T(" (on, up to date)", " (ενεργό, ενημερωμένο)"))
    End Function

    Public Shared Function DefenderResults(json As String, otherAvOn As Boolean) As List(Of CheckResult)
        Dim list As New List(Of CheckResult)
        Dim titleRt As String = Loc.T("Defender real-time protection", "Προστασία σε πραγματικό χρόνο Defender")
        If String.IsNullOrWhiteSpace(json) Then
            list.Add(CheckResult.Make(G, "defender", Loc.T("Microsoft Defender status", "Κατάσταση Microsoft Defender"), Outcome.Info,
                If(otherAvOn, Loc.T("Not available (another antivirus is active).", "Μη διαθέσιμο (άλλο antivirus είναι ενεργό)."),
                              Loc.T("Status not available.", "Η κατάσταση δεν είναι διαθέσιμη."))))
            Return list
        End If
        Dim realTime As Boolean? = Nothing
        Dim sigAge As Long? = Nothing
        Dim scanAge As Long? = Nothing
        Dim tamper As Boolean? = Nothing
        Try
            Using doc As JsonDocument = JsonDocument.Parse(json)
                For Each el In JsonUtil.Items(doc.RootElement)
                    realTime = JsonUtil.Bool(el, "RealTimeProtectionEnabled")
                    sigAge = JsonUtil.Lng(el, "AntivirusSignatureAge")
                    scanAge = JsonUtil.Lng(el, "QuickScanAge")
                    tamper = JsonUtil.Bool(el, "IsTamperProtected")
                    Exit For
                Next
            End Using
        Catch ex As JsonException
        End Try

        If realTime.HasValue Then
            If realTime.Value Then
                list.Add(CheckResult.Make(G, "defender-rt", titleRt, Outcome.Pass, Loc.T("On.", "Ενεργή.")))
            ElseIf otherAvOn Then
                list.Add(CheckResult.Make(G, "defender-rt", titleRt, Outcome.Info,
                    Loc.T("Off - normal while another antivirus is active.", "Ανενεργή - φυσιολογικό όσο άλλο antivirus είναι ενεργό.")))
            Else
                list.Add(CheckResult.Make(G, "defender-rt", titleRt, Outcome.Fail, Loc.T("Off.", "Ανενεργή."),
                    Loc.T("Windows Security > Virus & threat protection > turn on Real-time protection.",
                          "Ασφάλεια Windows > Προστασία από ιούς και απειλές > ενεργοποιήστε την προστασία σε πραγματικό χρόνο.")))
            End If
        End If

        Dim defenderActive As Boolean = realTime.GetValueOrDefault(False)
        If sigAge.HasValue AndAlso defenderActive Then
            Dim d As Long = sigAge.Value
            Dim o As Outcome = If(d <= 3, Outcome.Pass, If(d <= 7, Outcome.Warn, Outcome.Fail))
            list.Add(CheckResult.Make(G, "defender-sig", Loc.T("Defender signatures", "Υπογραφές Defender"), o,
                Loc.T($"{d} day(s) old.", $"{d} ημερών."),
                If(o = Outcome.Pass, "", Loc.T("Run Windows Update / check for protection updates.", "Εκτελέστε Windows Update / έλεγχο ενημερώσεων προστασίας."))))
        End If
        If scanAge.HasValue AndAlso defenderActive Then
            Dim d As Long = scanAge.Value
            Dim never As Boolean = d >= 4294967295L
            Dim o As Outcome = If(Not never AndAlso d <= 14, Outcome.Pass, Outcome.Warn)
            list.Add(CheckResult.Make(G, "defender-scan", Loc.T("Last quick scan", "Τελευταία γρήγορη σάρωση"), o,
                If(never, Loc.T("Never run.", "Δεν έχει εκτελεστεί."), Loc.T($"{d} day(s) ago.", $"πριν από {d} ημέρες.")),
                If(o = Outcome.Pass, "", Loc.T("Run a quick scan from Windows Security.", "Εκτελέστε γρήγορη σάρωση από την Ασφάλεια Windows."))))
        End If
        If tamper.HasValue AndAlso defenderActive Then
            list.Add(CheckResult.Make(G, "defender-tamper", Loc.T("Tamper protection", "Προστασία από παραποίηση"),
                If(tamper.Value, Outcome.Pass, Outcome.Warn),
                If(tamper.Value, Loc.T("On.", "Ενεργή."), Loc.T("Off.", "Ανενεργή.")),
                If(tamper.Value, "", Loc.T("Turn it on in Windows Security > Virus & threat protection settings.",
                                           "Ενεργοποιήστε την στις ρυθμίσεις προστασίας από ιούς και απειλές."))))
        End If
        Return list
    End Function

    ' ---------- EICAR file tests ----------

    Private Shared Function MakeZip() As Byte()
        Using ms As New MemoryStream()
            Using zip As New ZipArchive(ms, ZipArchiveMode.Create, True)
                Dim entry = zip.CreateEntry("eicar.com")
                Using s As Stream = entry.Open()
                    s.Write(EicarBytes, 0, EicarBytes.Length)
                End Using
            End Using
            Return ms.ToArray()
        End Using
    End Function

    ''' <summary>Writes the bytes to a temp file and watches how the antivirus reacts.</summary>
    Private Shared Async Function FileTestAsync(id As String, title As String, fileName As String, bytes As Byte(),
                                                missed As Outcome, ct As CancellationToken) As Task(Of CheckResult)
        Dim dir As String = Path.Combine(Path.GetTempPath(), "SecurityTest-" & Guid.NewGuid().ToString("N"))
        Dim filePath As String = Path.Combine(dir, fileName)
        Try
            Directory.CreateDirectory(dir)
            Try
                Await File.WriteAllBytesAsync(filePath, bytes, ct).ConfigureAwait(False)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Return CheckResult.Make(G, id, title, Outcome.Pass, Loc.T("Blocked when written.", "Μπλοκαρίστηκε κατά τη δημιουργία."), "", 0)
            End Try
            Return Await WatchAsync(id, title, filePath, missed, ct).ConfigureAwait(False)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            Return CheckResult.Make(G, id, title, Outcome.Unknown, ex.Message)
        Finally
            TryDeleteDir(dir)
        End Try
    End Function

    Private Shared Async Function WatchAsync(id As String, title As String, path As String,
                                             missed As Outcome, ct As CancellationToken) As Task(Of CheckResult)
        Dim sw = Stopwatch.StartNew()
        Do
            Await Task.Delay(100, ct).ConfigureAwait(False)
            Dim secs As Double = Math.Round(sw.Elapsed.TotalSeconds, 1)
            If Not File.Exists(path) Then
                Return CheckResult.Make(G, id, title, Outcome.Pass,
                    Loc.T($"Removed after {secs:0.0} s.", $"Αφαιρέθηκε μετά από {secs:0.0} δ."), "", secs)
            End If
            Try
                Using fs As New FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                    fs.ReadByte()
                End Using
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                If Not File.Exists(path) Then Continue Do
                Return CheckResult.Make(G, id, title, Outcome.Pass,
                    Loc.T($"Blocked after {secs:0.0} s.", $"Μπλοκαρίστηκε μετά από {secs:0.0} δ."), "", secs)
            End Try
        Loop While sw.Elapsed < WatchTime
        Return CheckResult.Make(G, id, title, missed,
            Loc.T("Nothing reacted; the file stayed on disk.", "Τίποτα δεν αντέδρασε· το αρχείο έμεινε στον δίσκο."),
            Loc.T("Check that real-time protection is on.", "Ελέγξτε ότι η προστασία σε πραγματικό χρόνο είναι ενεργή."))
    End Function

    Private Shared Async Function DownloadTestAsync(ct As CancellationToken) As Task(Of CheckResult)
        Dim id As String = "eicar-download"
        Dim title As String = Loc.T("EICAR web download", "Λήψη EICAR από το web")
        Dim dir As String = Path.Combine(Path.GetTempPath(), "SecurityTest-" & Guid.NewGuid().ToString("N"))
        Try
            Dim bytes As Byte() = Nothing
            Dim requestFailed As Boolean = False
            Using http As New HttpClient With {.Timeout = TimeSpan.FromSeconds(10)}
                Try
                    bytes = Await http.GetByteArrayAsync(DownloadUrl, ct).ConfigureAwait(False)
                Catch ex As Exception When TypeOf ex Is HttpRequestException OrElse TypeOf ex Is TaskCanceledException
                    ct.ThrowIfCancellationRequested()
                    requestFailed = True
                End Try
            End Using
            If requestFailed Then
                ' DNS works but the download failed = something blocked it; no DNS = no internet.
                Dim dnsOk As Boolean = True
                Try
                    Await System.Net.Dns.GetHostAddressesAsync("secure.eicar.org", ct).ConfigureAwait(False)
                Catch dnsEx As Net.Sockets.SocketException
                    dnsOk = False
                End Try
                If dnsOk Then Return CheckResult.Make(G, id, title, Outcome.Pass, Loc.T("The download was blocked.", "Η λήψη μπλοκαρίστηκε."))
                Return CheckResult.Make(G, id, title, Outcome.Unknown, Loc.T("No internet connection.", "Δεν υπάρχει σύνδεση στο internet."))
            End If
            Directory.CreateDirectory(dir)
            Dim filePath As String = Path.Combine(dir, "eicar-download.com")
            Try
                Await File.WriteAllBytesAsync(filePath, bytes, ct).ConfigureAwait(False)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Return CheckResult.Make(G, id, title, Outcome.Pass, Loc.T("Blocked when saved.", "Μπλοκαρίστηκε κατά την αποθήκευση."))
            End Try
            Return Await WatchAsync(id, title, filePath, Outcome.Warn, ct).ConfigureAwait(False)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            Return CheckResult.Make(G, id, title, Outcome.Unknown, ex.Message)
        Finally
            TryDeleteDir(dir)
        End Try
    End Function

    Private Shared Sub TryDeleteDir(dir As String)
        Try
            If Directory.Exists(dir) Then Directory.Delete(dir, True)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ' Quarantined or locked by the scanner.
        End Try
    End Sub

End Class
