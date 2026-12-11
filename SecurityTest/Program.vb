Imports System.Windows.Forms

Friend Module Program

    <STAThread>
    Friend Function Main(args As String()) As Integer
        ' Command line mode (--silent / --json): no window, exit code tells the result.
        If Cli.IsCliRequest(args) Then Return Cli.Run(args)

        For i As Integer = 0 To args.Length - 2
            If args(i).Equals("--lang", StringComparison.OrdinalIgnoreCase) Then
                Loc.Greek = args(i + 1).StartsWith("el", StringComparison.OrdinalIgnoreCase)
            End If
        Next

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.Run(New frmMain())
        Return 0
    End Function

End Module
