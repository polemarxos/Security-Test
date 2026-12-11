Imports System.Text.Json
Imports System.Threading

''' <summary>Ransomware protection and things that expose the PC (Remote Desktop, SMBv1, Guest, unsigned startup programs).</summary>
Public NotInheritable Class ExposureChecks

    Private Shared ReadOnly Property GR As String
        Get
            Return Loc.T("Ransomware", "Ransomware")
        End Get
    End Property

    Private Shared ReadOnly Property GE As String
        Get
            Return Loc.T("Exposure", "Έκθεση")
        End Get
    End Property

    Private Sub New()
    End Sub

    Public Shared Async Function RunAsync(ct As CancellationToken) As Task(Of List(Of CheckResult))
        Dim results As New List(Of CheckResult)
        Dim products = Await SecurityCenter.GetAsync("AntiVirusProduct", ct).ConfigureAwait(False)
        Dim third As String = products?.FirstOrDefault(Function(p) p.Enabled AndAlso SecurityCenter.IsThirdParty(p))?.Name

        Dim cfa As Task(Of String) = Shell.QueryJsonAsync(
            "Get-MpPreference | Select-Object @{n='CFA';e={""$($_.EnableControlledFolderAccess)""}}", ct)
        Dim exploit As Task(Of String) = Shell.QueryJsonAsync(
            "Get-ProcessMitigation -System | Select-Object @{n='DEP';e={""$($_.DEP.Enable)""}},@{n='ASLR';e={""$($_.ASLR.BottomUp)""}},@{n='SEHOP';e={""$($_.SEHOP.Enable)""}}", ct)
        Dim guest As Task(Of String) = Shell.QueryJsonAsync(
            "Get-LocalUser | Where-Object { $_.SID.Value -like '*-501' } | Select-Object Enabled", ct)
        Dim startup As Task(Of String) = Shell.QueryJsonAsync(StartupScript, ct, 40)
        Await Task.WhenAll(cfa, exploit, guest, startup).ConfigureAwait(False)

        results.Add(RansomwareResult(Await cfa.ConfigureAwait(False), third))
        results.Add(OneDriveResult())
        results.Add(ExploitResult(Await exploit.ConfigureAwait(False)))
        results.Add(RdpResult())
        results.Add(Smb1Result())
        results.Add(GuestResult(Await guest.ConfigureAwait(False)))
        results.Add(StartupResult(Await startup.ConfigureAwait(False)))
        Return results
    End Function

    ' Lists the programs in the two Run keys and the signature state of each exe.
    Private Const StartupScript As String =
        "$o=@(); foreach($k in 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run','HKLM:\Software\Microsoft\Windows\CurrentVersion\Run'){ " &
        "if(Test-Path $k){ $props=(Get-ItemProperty $k).PSObject.Properties | Where-Object { $_.Name -notlike 'PS*' }; " &
        "foreach($p in $props){ $c=[string]$p.Value; if($c -match '^\s*""([^""]+)""'){ $e=$matches[1] } else { $e=($c.Trim() -split ' ')[0] }; " &
        "$e=[Environment]::ExpandEnvironmentVariables($e); " &
        "if(Test-Path -LiteralPath $e){ $s=""$((Get-AuthenticodeSignature -LiteralPath $e).Status)"" } else { $s='Missing' }; " &
        "$o+=[pscustomobject]@{Name=$p.Name;Sig=$s} } } }; $o"

    ' ---------- ransomware ----------

    Public Shared Function RansomwareResult(json As String, thirdPartyName As String) As CheckResult
        Dim title As String = Loc.T("Ransomware protection (Controlled folder access)", "Προστασία από ransomware (Ελεγχόμενη πρόσβαση σε φακέλους)")
        If Not String.IsNullOrEmpty(thirdPartyName) Then
            Return CheckResult.Make(GR, "ransomware", title, Outcome.Info,
                Loc.T($"Defender's ransomware protection is inactive because {thirdPartyName} is your antivirus.",
                      $"Η προστασία ransomware του Defender είναι ανενεργή επειδή το antivirus σας είναι το {thirdPartyName}."),
                Loc.T("Check the ransomware shield inside your antivirus product.", "Ελέγξτε την προστασία ransomware μέσα στο antivirus σας."))
        End If
        If String.IsNullOrWhiteSpace(json) Then
            Return CheckResult.Make(GR, "ransomware", title, Outcome.Unknown, Loc.T("Status not available.", "Η κατάσταση δεν είναι διαθέσιμη."))
        End If
        Dim state As String = ""
        Try
            Using doc As JsonDocument = JsonDocument.Parse(json)
                For Each el In JsonUtil.Items(doc.RootElement)
                    state = JsonUtil.Str(el, "CFA")
                    Exit For
                Next
            End Using
        Catch ex As JsonException
        End Try
        Select Case state.ToLowerInvariant()
            Case "enabled", "1"
                Return CheckResult.Make(GR, "ransomware", title, Outcome.Pass, Loc.T("On.", "Ενεργή."))
            Case "auditmode", "2"
                Return CheckResult.Make(GR, "ransomware", title, Outcome.Warn, Loc.T("Audit mode: it logs attempts but does not block them.", "Λειτουργία ελέγχου: καταγράφει αλλά δεν μπλοκάρει."),
                    Loc.T("Switch Controlled folder access to On.", "Ορίστε την Ελεγχόμενη πρόσβαση σε φακέλους σε Ενεργή."))
            Case "disabled", "0"
                Return CheckResult.Make(GR, "ransomware", title, Outcome.Warn, Loc.T("Off (this is the Windows default).", "Ανενεργή (προεπιλογή των Windows)."),
                    Loc.T("Windows Security > Virus & threat protection > Ransomware protection > turn it on.", "Ασφάλεια Windows > Προστασία από ιούς > Προστασία από ransomware > ενεργοποιήστε την."))
            Case Else
                Return CheckResult.Make(GR, "ransomware", title, Outcome.Unknown, Loc.T("Status not available.", "Η κατάσταση δεν είναι διαθέσιμη."))
        End Select
    End Function

    ' The Documents folder lives inside OneDrive when "Back up folders" (Known Folder Move) is on.
    Private Shared Function OneDriveResult() As CheckResult
        Dim title As String = Loc.T("Cloud backup of Documents", "Αντίγραφο ασφαλείας Εγγράφων στο cloud")
        Dim docs As String = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        If docs.Contains("OneDrive", StringComparison.OrdinalIgnoreCase) Then
            Return CheckResult.Make(GR, "backup", title, Outcome.Info, Loc.T("Documents are backed up by OneDrive.", "Τα Έγγραφα αποθηκεύονται αντίγραφα στο OneDrive."))
        End If
        Return CheckResult.Make(GR, "backup", title, Outcome.Info, Loc.T("Documents are not backed up by OneDrive.", "Τα Έγγραφα δεν έχουν αντίγραφο στο OneDrive."),
            Loc.T("A backup (cloud or external disk) is the best recovery from ransomware.", "Ένα αντίγραφο ασφαλείας (cloud ή εξωτερικός δίσκος) είναι η καλύτερη ανάκτηση από ransomware."))
    End Function

    ' ---------- exploit protection ----------

    Public Shared Function ExploitResult(json As String) As CheckResult
        Dim title As String = Loc.T("Exploit protection (DEP, ASLR, SEHOP)", "Προστασία από exploits (DEP, ASLR, SEHOP)")
        If String.IsNullOrWhiteSpace(json) Then
            Return CheckResult.Make(Loc.T("Windows protection", "Προστασία Windows"), "exploit", title, Outcome.Unknown, Loc.T("Not readable.", "Δεν είναι αναγνώσιμο."))
        End If
        Dim off As New List(Of String)
        Try
            Using doc As JsonDocument = JsonDocument.Parse(json)
                For Each el In JsonUtil.Items(doc.RootElement)
                    For Each name In {"DEP", "ASLR", "SEHOP"}
                        If JsonUtil.Str(el, name).Equals("OFF", StringComparison.OrdinalIgnoreCase) Then off.Add(name)
                    Next
                    Exit For
                Next
            End Using
        Catch ex As JsonException
            Return CheckResult.Make(Loc.T("Windows protection", "Προστασία Windows"), "exploit", title, Outcome.Unknown, ex.Message)
        End Try
        If off.Count = 0 Then Return CheckResult.Make(Loc.T("Windows protection", "Προστασία Windows"), "exploit", title, Outcome.Pass, Loc.T("System defaults are on.", "Οι προεπιλογές του συστήματος είναι ενεργές."))
        Return CheckResult.Make(Loc.T("Windows protection", "Προστασία Windows"), "exploit", title, Outcome.Warn, Loc.T("Turned off: ", "Απενεργοποιημένα: ") & String.Join(", ", off),
            Loc.T("Windows Security > App & browser control > Exploit protection settings.", "Ασφάλεια Windows > Έλεγχος εφαρμογών > Ρυθμίσεις προστασίας από exploits."))
    End Function

    ' ---------- exposure ----------

    Private Shared Function RdpResult() As CheckResult
        Dim title As String = Loc.T("Remote Desktop", "Απομακρυσμένη επιφάνεια εργασίας")
        Dim v As Object = SystemChecks.ReadHklm("SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections")
        If v Is Nothing Then Return CheckResult.Make(GE, "rdp", title, Outcome.Unknown, Loc.T("Not readable.", "Δεν είναι αναγνώσιμο."))
        If Convert.ToInt32(v) = 1 Then Return CheckResult.Make(GE, "rdp", title, Outcome.Pass, Loc.T("Off (no remote connections accepted).", "Ανενεργή (δεν δέχεται απομακρυσμένες συνδέσεις)."))
        Return CheckResult.Make(GE, "rdp", title, Outcome.Warn, Loc.T("On: this PC accepts Remote Desktop connections.", "Ενεργή: ο υπολογιστής δέχεται συνδέσεις Remote Desktop."),
            Loc.T("Turn it off unless you need it, and never expose it to the internet.", "Απενεργοποιήστε την αν δεν τη χρειάζεστε και μην την εκθέτετε στο internet."))
    End Function

    Private Shared Function Smb1Result() As CheckResult
        Dim title As String = Loc.T("SMBv1 file sharing (old, insecure)", "Πρωτόκολλο SMBv1 (παλιό, ανασφαλές)")
        Dim v As Object = SystemChecks.ReadHklm("SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1")
        If v Is Nothing Then Return CheckResult.Make(GE, "smb1", title, Outcome.Info, Loc.T("No explicit setting (Windows default applies; SMBv1 is off on current Windows).", "Δεν υπάρχει ρητή ρύθμιση (ισχύει η προεπιλογή· το SMBv1 είναι ανενεργό στα τρέχοντα Windows)."))
        If Convert.ToInt32(v) = 0 Then Return CheckResult.Make(GE, "smb1", title, Outcome.Pass, Loc.T("Off.", "Ανενεργό."))
        Return CheckResult.Make(GE, "smb1", title, Outcome.Warn, Loc.T("On.", "Ενεργό."),
            Loc.T("Turn off SMB 1.0/CIFS in Windows Features.", "Απενεργοποιήστε το SMB 1.0/CIFS από τις Λειτουργίες των Windows."))
    End Function

    Public Shared Function GuestResult(json As String) As CheckResult
        Dim title As String = Loc.T("Guest account", "Λογαριασμός επισκέπτη")
        If String.IsNullOrWhiteSpace(json) Then Return CheckResult.Make(GE, "guest", title, Outcome.Unknown, Loc.T("Not readable.", "Δεν είναι αναγνώσιμο."))
        Try
            Using doc As JsonDocument = JsonDocument.Parse(json)
                For Each el In JsonUtil.Items(doc.RootElement)
                    Dim enabled As Boolean? = JsonUtil.Bool(el, "Enabled")
                    If enabled.HasValue Then
                        If enabled.Value Then
                            Return CheckResult.Make(GE, "guest", title, Outcome.Warn, Loc.T("Enabled.", "Ενεργός."), Loc.T("Disable the Guest account.", "Απενεργοποιήστε τον λογαριασμό επισκέπτη."))
                        End If
                        Return CheckResult.Make(GE, "guest", title, Outcome.Pass, Loc.T("Disabled.", "Απενεργοποιημένος."))
                    End If
                Next
            End Using
        Catch ex As JsonException
        End Try
        Return CheckResult.Make(GE, "guest", title, Outcome.Unknown, Loc.T("Not readable.", "Δεν είναι αναγνώσιμο."))
    End Function

    Public Shared Function StartupResult(json As String) As CheckResult
        Dim title As String = Loc.T("Startup programs (signed?)", "Προγράμματα εκκίνησης (υπογεγραμμένα;)")
        If String.IsNullOrWhiteSpace(json) Then Return CheckResult.Make(GE, "startup", title, Outcome.Unknown, Loc.T("Not readable.", "Δεν είναι αναγνώσιμο."))
        Dim total As Integer = 0
        Dim unsigned As New List(Of String)
        Try
            Using doc As JsonDocument = JsonDocument.Parse(json)
                For Each el In JsonUtil.Items(doc.RootElement)
                    Dim sig As String = JsonUtil.Str(el, "Sig")
                    If sig.Equals("Missing", StringComparison.OrdinalIgnoreCase) Then Continue For
                    total += 1
                    If Not sig.Equals("Valid", StringComparison.OrdinalIgnoreCase) Then unsigned.Add(JsonUtil.Str(el, "Name"))
                Next
            End Using
        Catch ex As JsonException
            Return CheckResult.Make(GE, "startup", title, Outcome.Unknown, ex.Message)
        End Try
        If unsigned.Count = 0 Then
            Return CheckResult.Make(GE, "startup", title, Outcome.Pass,
                If(total = 0, Loc.T("No startup programs in the Run keys.", "Δεν υπάρχουν προγράμματα στα κλειδιά Run."),
                              Loc.T($"{total} startup program(s), all signed.", $"{total} πρόγραμμα(τα) εκκίνησης, όλα υπογεγραμμένα.")))
        End If
        Dim shown As String = String.Join(", ", unsigned.Take(5)) & If(unsigned.Count > 5, ", ...", "")
        Return CheckResult.Make(GE, "startup", title, Outcome.Warn,
            Loc.T($"{unsigned.Count} of {total} not validly signed: ", $"{unsigned.Count} από {total} χωρίς έγκυρη υπογραφή: ") & shown,
            Loc.T("Unsigned is not always bad, but check that you know these programs (Task Manager > Startup).", "Το χωρίς υπογραφή δεν είναι πάντα κακό, αλλά βεβαιωθείτε ότι τα γνωρίζετε (Διαχείριση εργασιών > Εκκίνηση)."))
    End Function

End Class
