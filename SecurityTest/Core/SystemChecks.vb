Imports System.Text.Json
Imports System.Threading
Imports Microsoft.Win32

Public NotInheritable Class SystemChecks

    Private Shared ReadOnly Property G As String
        Get
            Return Loc.T("Windows protection", "Προστασία Windows")
        End Get
    End Property

    Private Sub New()
    End Sub

    Public Shared Async Function RunAsync(ct As CancellationToken) As Task(Of List(Of CheckResult))
        Dim results As New List(Of CheckResult)
        results.Add(Uac())
        results.Add(SmartScreen())
        results.Add(SecureBoot())
        results.Add(RestartPending())
        Dim bitTask As Task(Of String) = Shell.QueryJsonAsync("Get-BitLockerVolume -MountPoint $env:SystemDrive | Select-Object @{n='P';e={""$($_.ProtectionStatus)""}}", ct)
        Dim tpmTask As Task(Of String) = Shell.QueryJsonAsync("Get-Tpm | Select-Object TpmPresent,TpmReady", ct)
        Await Task.WhenAll(bitTask, tpmTask).ConfigureAwait(False)
        results.Add(BitLocker(Await bitTask.ConfigureAwait(False)))
        results.Add(Tpm(Await tpmTask.ConfigureAwait(False)))
        Return results
    End Function

    Friend Shared Function ReadHklm(subKey As String, name As String) As Object
        If Not OperatingSystem.IsWindows() Then Return Nothing
        Try
            Using key = Registry.LocalMachine.OpenSubKey(subKey)
                Return key?.GetValue(name)
            End Using
        Catch ex As Exception When TypeOf ex Is Security.SecurityException OrElse TypeOf ex Is UnauthorizedAccessException
            Return Nothing
        End Try
    End Function

    Private Shared Function KeyExists(subKey As String) As Boolean
        If Not OperatingSystem.IsWindows() Then Return False
        Try
            Using key = Registry.LocalMachine.OpenSubKey(subKey)
                Return key IsNot Nothing
            End Using
        Catch ex As Exception When TypeOf ex Is Security.SecurityException OrElse TypeOf ex Is UnauthorizedAccessException
            Return False
        End Try
    End Function

    Private Shared Function Uac() As CheckResult
        Dim title As String = Loc.T("User Account Control (UAC)", "Έλεγχος λογαριασμού χρήστη (UAC)")
        Dim v As Object = ReadHklm("SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA")
        If v Is Nothing Then Return CheckResult.Make(G, "uac", title, Outcome.Unknown, Loc.T("Not readable.", "Δεν είναι αναγνώσιμο."))
        If Convert.ToInt32(v) = 1 Then Return CheckResult.Make(G, "uac", title, Outcome.Pass, Loc.T("On.", "Ενεργό."))
        Return CheckResult.Make(G, "uac", title, Outcome.Fail, Loc.T("Off.", "Ανενεργό."),
            Loc.T("Turn UAC on in Control Panel > User Accounts.", "Ενεργοποιήστε το UAC από τον Πίνακα Ελέγχου > Λογαριασμοί χρηστών."))
    End Function

    Private Shared Function SmartScreen() As CheckResult
        Dim title As String = "SmartScreen"
        Dim v As Object = ReadHklm("SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer", "SmartScreenEnabled")
        If v Is Nothing Then
            Return CheckResult.Make(G, "smartscreen", title, Outcome.Info, Loc.T("No policy set (Windows default applies).", "Δεν έχει οριστεί πολιτική (ισχύει η προεπιλογή των Windows)."))
        End If
        Dim s As String = Convert.ToString(v)
        If s.Equals("Off", StringComparison.OrdinalIgnoreCase) Then
            Return CheckResult.Make(G, "smartscreen", title, Outcome.Fail, Loc.T("Off.", "Ανενεργό."),
                Loc.T("Windows Security > App & browser control > Reputation-based protection.", "Ασφάλεια Windows > Έλεγχος εφαρμογών και προγράμματος περιήγησης > Προστασία βάσει φήμης."))
        End If
        Return CheckResult.Make(G, "smartscreen", title, Outcome.Pass, Loc.T("On (", "Ενεργό (") & s & ").")
    End Function

    Private Shared Function SecureBoot() As CheckResult
        Dim title As String = "Secure Boot"
        Dim v As Object = ReadHklm("SYSTEM\CurrentControlSet\Control\SecureBoot\State", "UEFISecureBootEnabled")
        If v Is Nothing Then
            Return CheckResult.Make(G, "secureboot", title, Outcome.Unknown, Loc.T("Not supported (legacy BIOS) or not readable.", "Δεν υποστηρίζεται (legacy BIOS) ή δεν είναι αναγνώσιμο."))
        End If
        If Convert.ToInt32(v) = 1 Then Return CheckResult.Make(G, "secureboot", title, Outcome.Pass, Loc.T("On.", "Ενεργό."))
        Return CheckResult.Make(G, "secureboot", title, Outcome.Warn, Loc.T("Off.", "Ανενεργό."),
            Loc.T("Turn it on in the UEFI/BIOS settings.", "Ενεργοποιήστε το από τις ρυθμίσεις UEFI/BIOS."))
    End Function

    Private Shared Function RestartPending() As CheckResult
        Dim title As String = Loc.T("Restart pending", "Εκκρεμεί επανεκκίνηση")
        Dim pending As Boolean =
            KeyExists("SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired") OrElse
            KeyExists("SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending")
        If pending Then
            Return CheckResult.Make(G, "reboot", title, Outcome.Warn, Loc.T("Windows is waiting for a restart (updates not fully applied).", "Τα Windows περιμένουν επανεκκίνηση (οι ενημερώσεις δεν έχουν εφαρμοστεί πλήρως)."),
                Loc.T("Restart the PC.", "Επανεκκινήστε τον υπολογιστή."))
        End If
        Return CheckResult.Make(G, "reboot", title, Outcome.Pass, Loc.T("No restart waiting.", "Δεν εκκρεμεί επανεκκίνηση."))
    End Function

    Public Shared Function BitLocker(json As String) As CheckResult
        Dim title As String = "BitLocker"
        If String.IsNullOrWhiteSpace(json) Then
            Return CheckResult.Make(G, "bitlocker", title, Outcome.Unknown,
                Loc.T("Not readable (needs administrator rights or this Windows edition has no BitLocker).", "Δεν είναι αναγνώσιμο (χρειάζονται δικαιώματα διαχειριστή ή η έκδοση δεν έχει BitLocker)."))
        End If
        Try
            Using doc As JsonDocument = JsonDocument.Parse(json)
                For Each el In JsonUtil.Items(doc.RootElement)
                    Dim p As String = JsonUtil.Str(el, "P")
                    If p.Equals("On", StringComparison.OrdinalIgnoreCase) Then
                        Return CheckResult.Make(G, "bitlocker", title, Outcome.Pass, Loc.T("System drive is encrypted.", "Ο δίσκος συστήματος είναι κρυπτογραφημένος."))
                    End If
                    Return CheckResult.Make(G, "bitlocker", title, Outcome.Warn, Loc.T("System drive is not encrypted.", "Ο δίσκος συστήματος δεν είναι κρυπτογραφημένος."),
                        Loc.T("Consider turning on drive encryption (BitLocker / Device encryption).", "Σκεφτείτε να ενεργοποιήσετε την κρυπτογράφηση δίσκου (BitLocker)."))
                Next
            End Using
        Catch ex As JsonException
        End Try
        Return CheckResult.Make(G, "bitlocker", title, Outcome.Unknown, Loc.T("Not readable.", "Δεν είναι αναγνώσιμο."))
    End Function

    Public Shared Function Tpm(json As String) As CheckResult
        Dim title As String = "TPM"
        If String.IsNullOrWhiteSpace(json) Then
            Return CheckResult.Make(G, "tpm", title, Outcome.Unknown, Loc.T("Not readable.", "Δεν είναι αναγνώσιμο."))
        End If
        Try
            Using doc As JsonDocument = JsonDocument.Parse(json)
                For Each el In JsonUtil.Items(doc.RootElement)
                    Dim present As Boolean = If(JsonUtil.Bool(el, "TpmPresent"), False)
                    Dim ready As Boolean = If(JsonUtil.Bool(el, "TpmReady"), False)
                    If present AndAlso ready Then Return CheckResult.Make(G, "tpm", title, Outcome.Pass, Loc.T("Present and ready.", "Υπάρχει και είναι έτοιμο."))
                    If present Then Return CheckResult.Make(G, "tpm", title, Outcome.Warn, Loc.T("Present but not ready.", "Υπάρχει αλλά δεν είναι έτοιμο."))
                    Return CheckResult.Make(G, "tpm", title, Outcome.Warn, Loc.T("No TPM found.", "Δεν βρέθηκε TPM."))
                Next
            End Using
        Catch ex As JsonException
        End Try
        Return CheckResult.Make(G, "tpm", title, Outcome.Unknown, Loc.T("Not readable.", "Δεν είναι αναγνώσιμο."))
    End Function

End Class
