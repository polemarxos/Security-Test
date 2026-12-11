Imports System.Net
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Text.Json

Public NotInheritable Class RunReport
    Public Property Time As DateTime
    Public Property Machine As String = ""
    Public Property Windows As String = ""
    Public Property AppVersion As String = ""
    Public Property Score As Integer
    Public Property Pass As Integer
    Public Property Fail As Integer
    Public Property Warn As Integer
    Public Property Changes As New List(Of String)
    Public Property Results As New List(Of CheckResult)

    Public Shared Function AppVer() As String
        Dim v = Assembly.GetEntryAssembly()?.GetName().Version
        Return If(v Is Nothing, "0.0.0", $"{v.Major}.{v.Minor}.{v.Build}")
    End Function

    ' Makes a report. Ignored ids are shown but not scored. Warn counts half.
    Public Shared Function Create(results As List(Of CheckResult), Optional ignored As IEnumerable(Of String) = Nothing) As RunReport
        Dim r As New RunReport With {
            .Time = DateTime.Now,
            .Machine = Environment.MachineName,
            .Windows = RuntimeInformation.OSDescription,
            .AppVersion = AppVer(),
            .Results = results}
        r.Rescore(ignored)
        Return r
    End Function

    ' Recounts after the ignore list changed.
    Public Sub Rescore(ignored As IEnumerable(Of String))
        Dim skip As New HashSet(Of String)(If(ignored, Enumerable.Empty(Of String)()))
        For Each c In Results
            c.Ignored = skip.Contains(c.Id)
        Next
        Dim counted = Results.Where(Function(c) Not c.Ignored).ToList()
        Pass = counted.Where(Function(c) c.Result = Outcome.Pass).Count()
        Fail = counted.Where(Function(c) c.Result = Outcome.Fail).Count()
        Warn = counted.Where(Function(c) c.Result = Outcome.Warn).Count()
        Dim total As Integer = Pass + Fail + Warn
        Score = If(total = 0, 0, CInt(Math.Round(100.0 * (Pass + 0.5 * Warn) / total)))
    End Sub

    Public ReadOnly Property Label As String
        Get
            Return If(Score >= 85, Loc.T("Good", "Καλή"), If(Score >= 60, Loc.T("Fair", "Μέτρια"), Loc.T("Poor", "Χαμηλή")))
        End Get
    End Property

    Public ReadOnly Property ExitCode As Integer
        Get
            Return If(Fail > 0, 1, 0)
        End Get
    End Property

    Public Shared Function Symbol(c As CheckResult) As String
        If c.Ignored Then Return "–"
        Select Case c.Result
            Case Outcome.Pass : Return "✔"
            Case Outcome.Fail : Return "✖"
            Case Outcome.Warn : Return "▲"
            Case Outcome.Info : Return "●"
            Case Else : Return "?"
        End Select
    End Function

    Public Shared Function OutcomeName(o As Outcome) As String
        Select Case o
            Case Outcome.Pass : Return Loc.T("passed", "επιτυχία")
            Case Outcome.Fail : Return Loc.T("failed", "αποτυχία")
            Case Outcome.Warn : Return Loc.T("warning", "προειδοποίηση")
            Case Outcome.Info : Return Loc.T("info", "πληροφορία")
            Case Else : Return Loc.T("unknown", "άγνωστο")
        End Select
    End Function

    ' What changed compared with the previous run (same result id, different outcome).
    Public Function ChangesFrom(prev As RunReport) As List(Of String)
        Dim list As New List(Of String)
        If prev Is Nothing Then Return list
        If prev.Score <> Score Then list.Add(Loc.T("Score: ", "Βαθμός: ") & $"{prev.Score} → {Score}")
        For Each c In Results
            Dim id As String = c.Id
            Dim p = prev.Results.FirstOrDefault(Function(x) x.Id = id)
            If p Is Nothing OrElse p.Result = c.Result Then Continue For
            Dim quiet As Func(Of Outcome, Boolean) = Function(o) o = Outcome.Info OrElse o = Outcome.Unknown
            If quiet(p.Result) AndAlso quiet(c.Result) Then Continue For
            list.Add($"{c.Title}: {OutcomeName(p.Result)} → {OutcomeName(c.Result)}")
        Next
        Return list
    End Function

    ' ---------- formats ----------

    Public Function ToText() As String
        Dim sb As New StringBuilder()
        sb.AppendLine("Security Test " & AppVersion)
        sb.AppendLine($"{Time:yyyy-MM-dd HH:mm}  |  {Machine}  |  {Windows}")
        sb.AppendLine(Loc.T("Security score: ", "Βαθμός ασφάλειας: ") & $"{Score}/100 ({Label})  -  " &
                      Loc.T($"{Pass} passed, {Warn} warnings, {Fail} failed", $"{Pass} επιτυχίες, {Warn} προειδοποιήσεις, {Fail} αποτυχίες"))
        If Changes.Count > 0 Then
            sb.AppendLine()
            sb.AppendLine("== " & Loc.T("Changes since the last run", "Αλλαγές από την προηγούμενη εκτέλεση") & " ==")
            For Each ch In Changes
                sb.AppendLine("  * " & ch)
            Next
        End If
        Dim group As String = Nothing
        For Each c In Results
            If c.Group <> group Then
                group = c.Group
                sb.AppendLine()
                sb.AppendLine("== " & group & " ==")
            End If
            sb.Append($" {Symbol(c)} {c.Title}: {c.Detail}")
            If c.Ignored Then sb.Append(Loc.T(" [ignored]", " [αγνοείται]"))
            If c.Hint.Length > 0 Then sb.Append("  -> " & c.Hint)
            sb.AppendLine()
        Next
        Return sb.ToString()
    End Function

    Private Shared ReadOnly JsonOptions As New JsonSerializerOptions With {.WriteIndented = True}

    Public Function ToJson() As String
        Return JsonSerializer.Serialize(Me, JsonOptions)
    End Function

    Public Function ToHtml() As String
        Dim sb As New StringBuilder()
        sb.AppendLine("<!DOCTYPE html><html><head><meta charset=""utf-8""><title>Security Test</title><style>")
        sb.AppendLine("body{font-family:Segoe UI,Arial,sans-serif;margin:2em;max-width:900px}h1{margin-bottom:0}.meta{color:#666}")
        sb.AppendLine(".score{font-size:1.4em;margin:.6em 0}table{border-collapse:collapse;width:100%}td,th{padding:6px 10px;border-bottom:1px solid #ddd;text-align:left}")
        sb.AppendLine(".Pass{color:#1a8f3c}.Fail{color:#d11}.Warn{color:#d98200}.Info{color:#1976d2}.Unknown{color:#888}.hint{color:#666;font-size:.9em}.ign{opacity:.55}</style></head><body>")
        sb.AppendLine("<h1>Security Test</h1>")
        sb.AppendLine($"<div class=""meta"">{WebUtility.HtmlEncode($"{Time:yyyy-MM-dd HH:mm} | {Machine} | {Windows} | v{AppVersion}")}</div>")
        sb.AppendLine($"<div class=""score"">{WebUtility.HtmlEncode(Loc.T("Security score: ", "Βαθμός ασφάλειας: "))}<b>{Score}/100</b> ({WebUtility.HtmlEncode(Label)})</div>")
        If Changes.Count > 0 Then
            sb.AppendLine($"<h2>{WebUtility.HtmlEncode(Loc.T("Changes since the last run", "Αλλαγές από την προηγούμενη εκτέλεση"))}</h2><ul>")
            For Each ch In Changes
                sb.AppendLine($"<li>{WebUtility.HtmlEncode(ch)}</li>")
            Next
            sb.AppendLine("</ul>")
        End If
        Dim group As String = Nothing
        For Each c In Results
            If c.Group <> group Then
                If group IsNot Nothing Then sb.AppendLine("</table>")
                group = c.Group
                sb.AppendLine($"<h2>{WebUtility.HtmlEncode(group)}</h2><table>")
            End If
            sb.Append($"<tr{If(c.Ignored, " class=""ign""", "")}><td class=""{c.Result}"">{Symbol(c)}</td><td>{WebUtility.HtmlEncode(c.Title)}</td><td>{WebUtility.HtmlEncode(c.Detail)}")
            If c.Ignored Then sb.Append(WebUtility.HtmlEncode(Loc.T(" [ignored]", " [αγνοείται]")))
            If c.Hint.Length > 0 Then sb.Append($"<div class=""hint"">{WebUtility.HtmlEncode(c.Hint)}</div>")
            sb.AppendLine("</td></tr>")
        Next
        If group IsNot Nothing Then sb.AppendLine("</table>")
        sb.AppendLine("</body></html>")
        Return sb.ToString()
    End Function

    ' Saves as .json, .html or text, chosen by the file extension.
    Public Sub Save(path As String)
        Dim ext As String = IO.Path.GetExtension(path).ToLowerInvariant()
        Dim content As String = If(ext = ".json", ToJson(), If(ext = ".html" OrElse ext = ".htm", ToHtml(), ToText()))
        IO.File.WriteAllText(path, content, New UTF8Encoding(True))
    End Sub
End Class
