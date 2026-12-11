Imports System.Diagnostics
Imports System.IO
Imports System.Net.Http
Imports System.Text.Json
Imports System.Threading

Public NotInheritable Class UpdateInfo
    Public Property Version As Version
    Public Property DownloadUrl As String = ""
End Class

''' <summary>Self-update from GitHub Releases (the repository must be public).</summary>
Public NotInheritable Class Updater
    Public Const Repo As String = "polemarxos/Security-Test"

    Private Sub New()
    End Sub

    Public Shared ReadOnly Property IsStandalone As Boolean
        Get
#If STANDALONE Then
            Return True
#Else
            Return False
#End If
        End Get
    End Property

    Private Shared Function NewClient() As HttpClient
        Dim http As New HttpClient With {.Timeout = TimeSpan.FromSeconds(60)}
        http.DefaultRequestHeaders.UserAgent.ParseAdd("SecurityTest-Updater")
        Return http
    End Function

    ''' <summary>Nothing when up to date or when the check failed (an update check must never bother the user).</summary>
    Public Shared Async Function CheckAsync(current As Version, ct As CancellationToken) As Task(Of UpdateInfo)
        Try
            Using http = NewClient()
                Dim json As String = Await http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest", ct).ConfigureAwait(False)
                Return Pick(json, current, IsStandalone)
            End Using
        Catch ex As Exception When TypeOf ex Is HttpRequestException OrElse TypeOf ex Is TaskCanceledException OrElse TypeOf ex Is JsonException
            Return Nothing
        End Try
    End Function

    Public Shared Function Pick(json As String, current As Version, standalone As Boolean) As UpdateInfo
        Using doc As JsonDocument = JsonDocument.Parse(json)
            Dim tag As String = JsonUtil.Str(doc.RootElement, "tag_name").TrimStart("v"c, "V"c)
            Dim latest As Version = Nothing
            If Not Version.TryParse(tag, latest) OrElse latest <= current Then Return Nothing

            Dim wanted As String = If(standalone, "SecurityTest-standalone.exe", "SecurityTest.exe")
            Dim fallback As String = Nothing
            Dim assets As JsonElement
            If doc.RootElement.TryGetProperty("assets", assets) AndAlso assets.ValueKind = JsonValueKind.Array Then
                For Each a In JsonUtil.Items(assets)
                    Dim name As String = JsonUtil.Str(a, "name")
                    Dim url As String = JsonUtil.Str(a, "browser_download_url")
                    If name.Equals(wanted, StringComparison.OrdinalIgnoreCase) Then
                        Return New UpdateInfo With {.Version = latest, .DownloadUrl = url}
                    End If
                    If name.Equals("SecurityTest-standalone.exe", StringComparison.OrdinalIgnoreCase) Then fallback = url
                Next
            End If
            ' The normal edition falls back to the standalone exe when its own file is missing.
            If fallback IsNot Nothing AndAlso Not standalone Then Return New UpdateInfo With {.Version = latest, .DownloadUrl = fallback}
        End Using
        Return Nothing
    End Function

    ''' <summary>Downloads the new exe and starts a script that replaces this exe after it has exited. The caller then closes the app.</summary>
    Public Shared Async Function DownloadAndStartAsync(info As UpdateInfo, ct As CancellationToken) As Task
        Dim exe As String = Environment.ProcessPath
        Dim fresh As String = exe & ".new"
        Using http = NewClient()
            http.Timeout = TimeSpan.FromMinutes(10)
            Using src As Stream = Await http.GetStreamAsync(info.DownloadUrl, ct).ConfigureAwait(False)
                Using dst As New FileStream(fresh, FileMode.Create, FileAccess.Write)
                    Await src.CopyToAsync(dst, ct).ConfigureAwait(False)
                End Using
            End Using
        End Using
        Dim script As String =
            $"Wait-Process -Id {Environment.ProcessId} -ErrorAction SilentlyContinue; " &
            $"Move-Item -LiteralPath '{fresh.Replace("'", "''")}' -Destination '{exe.Replace("'", "''")}' -Force; " &
            $"Start-Process -FilePath '{exe.Replace("'", "''")}'"
        Dim psi As New ProcessStartInfo("powershell.exe") With {.UseShellExecute = False, .CreateNoWindow = True}
        For Each a In {"-NoProfile", "-WindowStyle", "Hidden", "-Command", script}
            psi.ArgumentList.Add(a)
        Next
        Process.Start(psi)
    End Function
End Class
