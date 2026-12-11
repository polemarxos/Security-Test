Imports System.Threading

Public NotInheritable Class Runner
    Private Sub New()
    End Sub

    ' Runs every check group at the same time, keeps the group order, applies the ignore list,
    ' adds the Fix targets and compares with the previous run.
    Public Shared Async Function RunAllAsync(ct As CancellationToken, Optional skipInternet As Boolean = False) As Task(Of RunReport)
        Dim av = Guarded(Loc.T("Antivirus", "Antivirus"), AntivirusChecks.RunAsync(ct, skipInternet))
        Dim fw = Guarded(Loc.T("Firewall", "Τείχος προστασίας"), FirewallChecks.RunAsync(ct, skipInternet))
        Dim sys = Guarded(Loc.T("Windows protection", "Προστασία Windows"), SystemChecks.RunAsync(ct))
        Dim exp = Guarded(Loc.T("Ransomware", "Ransomware"), ExposureChecks.RunAsync(ct))
        Dim all = Await Task.WhenAll(av, fw, sys, exp).ConfigureAwait(False)

        Dim results As New List(Of CheckResult)
        For Each g In all
            results.AddRange(g)
        Next
        ' "Exploit protection" belongs with the Windows protection group, so keep groups together.
        results = results.GroupBy(Function(c) c.Group).SelectMany(Function(g) g).ToList()
        For Each c In results
            c.Fix = Launcher.FixFor(c.Id)
        Next

        Dim report As RunReport = RunReport.Create(results, AppSettings.Load().Ignored)
        report.Changes = report.ChangesFrom(HistoryStore.Load().LastOrDefault())
        Return report
    End Function

    Private Shared Async Function Guarded(group As String, work As Task(Of List(Of CheckResult))) As Task(Of List(Of CheckResult))
        Try
            Return Await work.ConfigureAwait(False)
        Catch ex As OperationCanceledException
            Throw
        Catch ex As Exception
            ' One broken group must not hide the others.
            Return New List(Of CheckResult) From {CheckResult.Make(group, "error", group, Outcome.Unknown, ex.GetType().Name & ": " & ex.Message)}
        End Try
    End Function
End Class
