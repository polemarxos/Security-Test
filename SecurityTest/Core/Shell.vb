Imports System.Diagnostics
Imports System.Text
Imports System.Threading

Friend NotInheritable Class Shell
    Private Sub New()
    End Sub

    ''' <summary>
    ''' Runs a PowerShell expression and returns its result as JSON text (always an array),
    ''' or Nothing when it failed, timed out or PowerShell is missing.
    ''' </summary>
    Friend Shared Async Function QueryJsonAsync(expression As String, ct As CancellationToken,
                                                Optional timeoutSeconds As Integer = 20) As Task(Of String)
        If Not OperatingSystem.IsWindows() Then Return Nothing
        Dim script As String =
            "$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';" &
            "try{$r=$(" & expression & ");ConvertTo-Json -InputObject @($r) -Compress -Depth 3}catch{'ERR'}"
        Dim psi As New ProcessStartInfo("powershell.exe") With {
            .RedirectStandardOutput = True,
            .RedirectStandardError = True,
            .UseShellExecute = False,
            .CreateNoWindow = True,
            .StandardOutputEncoding = Encoding.UTF8
        }
        For Each a In {"-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command", script}
            psi.ArgumentList.Add(a)
        Next
        Try
            Using p As Process = Process.Start(psi)
                If p Is Nothing Then Return Nothing
                Dim output As Task(Of String) = p.StandardOutput.ReadToEndAsync()
                Using cts = CancellationTokenSource.CreateLinkedTokenSource(ct)
                    cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds))
                    Try
                        Await p.WaitForExitAsync(cts.Token).ConfigureAwait(False)
                    Catch ex As OperationCanceledException
                        Try : p.Kill(True) : Catch : End Try
                        ct.ThrowIfCancellationRequested()
                        Return Nothing
                    End Try
                End Using
                Dim text As String = (Await output.ConfigureAwait(False)).Trim()
                If text.Length = 0 OrElse text = "ERR" Then Return Nothing
                Return text
            End Using
        Catch ex As ComponentModel.Win32Exception
            Return Nothing
        End Try
    End Function

End Class
