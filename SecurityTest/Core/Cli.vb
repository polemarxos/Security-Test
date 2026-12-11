Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Threading

''' <summary>
''' Command line mode:  SecurityTest.exe --silent [--json] [--out file] [--lang el|en] [--no-history] [--offline]
''' Exit code: 0 = no failed check, 1 = at least one failed check, 2 = the run itself broke.
''' </summary>
Public NotInheritable Class Cli
    <DllImport("kernel32.dll", SetLastError:=True)>
    Private Shared Function AttachConsole(processId As Integer) As Boolean
    End Function

    Private Sub New()
    End Sub

    Public Shared Function IsCliRequest(args As String()) As Boolean
        Return args.Any(Function(a) a.Equals("--silent", StringComparison.OrdinalIgnoreCase) OrElse
                                    a.Equals("--json", StringComparison.OrdinalIgnoreCase) OrElse
                                    a.Equals("--help", StringComparison.OrdinalIgnoreCase) OrElse
                                    a.Equals("-?", StringComparison.OrdinalIgnoreCase))
    End Function

    Public Shared Function Run(args As String()) As Integer
        If OperatingSystem.IsWindows() Then AttachConsole(-1) ' show output in the console that started us
        Dim stdout As New StreamWriter(Console.OpenStandardOutput(), New UTF8Encoding(False)) With {.AutoFlush = True}

        Dim json As Boolean = False
        Dim noHistory As Boolean = False
        Dim offline As Boolean = False
        Dim outFile As String = Nothing
        Dim i As Integer = 0
        While i < args.Length
            Select Case args(i).ToLowerInvariant()
                Case "--json" : json = True
                Case "--no-history" : noHistory = True
                Case "--offline" : offline = True
                Case "--out" : i += 1 : If i < args.Length Then outFile = args(i)
                Case "--lang" : i += 1 : If i < args.Length Then Loc.Greek = args(i).StartsWith("el", StringComparison.OrdinalIgnoreCase)
                Case "--help", "-?"
                    stdout.WriteLine("SecurityTest.exe --silent [--json] [--out <file.txt|.html|.json>] [--lang el|en] [--no-history] [--offline]")
                    stdout.WriteLine("Exit code: 0 = no failed check, 1 = at least one failed check, 2 = error")
                    Return 0
            End Select
            i += 1
        End While

        Try
            Dim report As RunReport = Runner.RunAllAsync(CancellationToken.None, offline).GetAwaiter().GetResult()
            If Not noHistory Then HistoryStore.Add(report)
            If outFile IsNot Nothing Then report.Save(outFile)
            stdout.WriteLine(If(json, report.ToJson(), report.ToText()))
            Return report.ExitCode
        Catch ex As Exception
            stdout.WriteLine("Error: " & ex.Message)
            Return 2
        End Try
    End Function
End Class
