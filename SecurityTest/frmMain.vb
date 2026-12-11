Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Windows.Forms

Public Class frmMain

    <DllImport("dwmapi.dll")>
    Private Shared Function DwmSetWindowAttribute(hwnd As IntPtr, attr As Integer, ByRef attrValue As Integer, attrSize As Integer) As Integer
    End Function

    Private _cts As CancellationTokenSource
    Private _last As RunReport
    Private _update As UpdateInfo
    Private ReadOnly _settings As AppSettings = AppSettings.Load()
    Private _pal As Palette = Palette.Dark

    Public Sub New()
        InitializeComponent()
        Try
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath)
        Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is IO.IOException
            ' Keep the default icon.
        End Try
        Text = "Security Test " & RunReport.AppVer()
        lblTitle.Text = "Security Test"
        btnStart.Text = Loc.T("Start test", "Έναρξη ελέγχου")
        chkOffline.Text = Loc.T("Skip internet tests", "Χωρίς τεστ internet")
        chkOffline.Checked = _settings.SkipInternet
        btnCopy.Text = Loc.T("Copy report", "Αντιγραφή")
        btnSave.Text = Loc.T("Save report...", "Αποθήκευση...")
        btnHistory.Text = Loc.T("History", "Ιστορικό")
        SetReportButtons(False)
        RefreshIgnoredButton()
        ApplyTheme()
        ShowStart()
    End Sub

    ' ---------- start screen / theme ----------

    Private Sub ShowStart()
        lblSubtitle.Text = Environment.MachineName & "   |   " & RuntimeInformation.OSDescription & "   |   " &
                           Loc.T("no test run yet", "δεν έχει γίνει έλεγχος ακόμη")
        gauge.SetScore(-1, Loc.T("score", "βαθμός"), Palette.Dark.Note, _pal.HeaderBack)
        sumBar.SetValues(0, 0, 0, False, _pal)
        lstResults.SetEmpty(Loc.T("Press ""Start test"" to check your antivirus, firewall and Windows protection.",
                                  "Πατήστε «Έναρξη ελέγχου» για να ελέγξετε το antivirus, το τείχος προστασίας και την προστασία των Windows."), _pal)
    End Sub

    Private Sub ApplyTheme()
        _pal = Palette.ForName(_settings.Theme)
        BackColor = _pal.Background
        ForeColor = _pal.Text
        pnlHeader.BackColor = _pal.HeaderBack
        pnlTop.BackColor = _pal.Background
        pnlTop.ForeColor = _pal.Text
        chkOffline.ForeColor = _pal.Text
        pnlDetail.BackColor = _pal.Surface
        pnlDetailButtons.BackColor = _pal.Surface
        lblDetailTitle.ForeColor = _pal.Text
        lblDetailText.ForeColor = _pal.Text
        lblDetailHint.ForeColor = _pal.Caution
        lnkUpdate.BackColor = _pal.Background
        lnkUpdate.LinkColor = _pal.Note
        StyleButton(btnStart, _pal, True)
        For Each b In {btnCopy, btnSave, btnHistory, btnIgnored, btnTheme, btnIgnore}
            StyleButton(b, _pal, False)
        Next
        StyleButton(btnFix, _pal, True)
        btnTheme.Text = If(_settings.Theme = "light", Loc.T("Dark theme", "Σκούρο θέμα"), Loc.T("Light theme", "Φωτεινό θέμα"))
        SetDarkTitleBar(_settings.Theme <> "light")
        pnlDetail.Invalidate()
        If _last Is Nothing Then
            gauge.SetScore(-1, Loc.T("score", "βαθμός"), Palette.Dark.Note, _pal.HeaderBack)
            sumBar.SetValues(0, 0, 0, False, _pal)
            lstResults.SetEmpty(Loc.T("Press ""Start test"" to check your antivirus, firewall and Windows protection.",
                                      "Πατήστε «Έναρξη ελέγχου» για να ελέγξετε το antivirus, το τείχος προστασίας και την προστασία των Windows."), _pal)
        Else
            RenderReport(_last)
        End If
    End Sub

    Private Sub SetDarkTitleBar(dark As Boolean)
        If Not IsHandleCreated Then Return
        Dim v As Integer = If(dark, 1, 0)
        Try
            DwmSetWindowAttribute(Handle, 20, v, 4)
        Catch ex As Exception When TypeOf ex Is DllNotFoundException OrElse TypeOf ex Is EntryPointNotFoundException
            ' Older Windows: keep the normal title bar.
        End Try
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        SetDarkTitleBar(_settings.Theme <> "light")
    End Sub

    Private Sub btnTheme_Click(sender As Object, e As EventArgs) Handles btnTheme.Click
        _settings.Theme = If(_settings.Theme = "light", "dark", "light")
        _settings.Save()
        ApplyTheme()
    End Sub

    Private Sub chkOffline_CheckedChanged(sender As Object, e As EventArgs) Handles chkOffline.CheckedChanged
        _settings.SkipInternet = chkOffline.Checked
        _settings.Save()
    End Sub

    Private Sub SetReportButtons(enabled As Boolean)
        btnCopy.Enabled = enabled
        btnSave.Enabled = enabled
    End Sub

    ' ---------- test run ----------

    Private Async Sub btnStart_Click(sender As Object, e As EventArgs) Handles btnStart.Click
        btnStart.Enabled = False
        SetReportButtons(False)
        prgRun.Visible = True
        gauge.SetScore(-1, Loc.T("testing...", "έλεγχος..."), Palette.Dark.Note, _pal.HeaderBack)
        lstResults.SetEmpty(Loc.T("Testing... this takes about 10 seconds.", "Έλεγχος... διαρκεί περίπου 10 δευτερόλεπτα."), _pal)
        _cts = New CancellationTokenSource()
        Try
            _last = Await Runner.RunAllAsync(_cts.Token, chkOffline.Checked)
            HistoryStore.Add(_last)
            RenderReport(_last)
            SetReportButtons(True)
        Catch ex As OperationCanceledException
            ' The window was closed during the test.
        Finally
            _cts.Dispose()
            _cts = Nothing
            If Not IsDisposed Then
                prgRun.Visible = False
                btnStart.Enabled = True
            End If
        End Try
    End Sub

    Private Sub RenderReport(r As RunReport)
        Dim ring As Color = If(r.Score >= 85, Palette.Dark.Good, If(r.Score >= 60, Palette.Dark.Caution, Palette.Dark.Bad))
        gauge.SetScore(r.Score, r.Label, ring, _pal.HeaderBack)
        sumBar.SetValues(r.Pass, r.Warn, r.Fail, True, _pal)
        lblSubtitle.Text = r.Machine & "   |   " & r.Windows & "   |   " & Loc.T("tested ", "έλεγχος ") & r.Time.ToString("yyyy-MM-dd HH:mm")
        lstResults.SetData(r.Results, r.Changes, _pal)
    End Sub

    ' ---------- details, Fix and Ignore ----------

    Private Sub lstResults_SelectionChanged(sender As Object, e As EventArgs) Handles lstResults.SelectionChanged
        ShowDetail(lstResults.SelectedResult())
    End Sub

    Private Sub ShowDetail(c As CheckResult)
        If c Is Nothing Then
            lblDetailTitle.Text = If(_last Is Nothing, "", Loc.T("Select a result to see the details.", "Επιλέξτε ένα αποτέλεσμα για λεπτομέρειες."))
            lblDetailText.Text = ""
            lblDetailHint.Text = ""
            btnFix.Visible = False
            btnIgnore.Visible = False
            Return
        End If
        Dim issue As Boolean = (c.Result = Outcome.Fail OrElse c.Result = Outcome.Warn)
        lblDetailTitle.Text = RunReport.Symbol(c) & "  " & c.Title
        lblDetailText.Text = c.Detail & If(c.Seconds.HasValue, $"   ({c.Seconds.Value:0.0} s)", "")
        lblDetailHint.Text = If(c.Hint.Length > 0, "→  " & c.Hint, "")
        btnFix.Visible = issue AndAlso c.Fix.Length > 0 AndAlso Not c.Ignored
        btnFix.Tag = c.Fix
        btnIgnore.Visible = c.Ignored OrElse issue OrElse c.Result = Outcome.Unknown
        btnIgnore.Text = If(c.Ignored, Loc.T("Stop ignoring", "Να μην αγνοείται"), Loc.T("Ignore this result", "Παράβλεψη αποτελέσματος"))
        btnIgnore.Tag = c.Id
    End Sub

    Private Sub pnlDetail_Paint(sender As Object, e As PaintEventArgs) Handles pnlDetail.Paint
        Using pen As New Pen(_pal.Border)
            e.Graphics.DrawLine(pen, 0, 0, pnlDetail.Width, 0)
        End Using
    End Sub

    Private Sub btnFix_Click(sender As Object, e As EventArgs) Handles btnFix.Click
        Launcher.Open(Convert.ToString(btnFix.Tag))
    End Sub

    Private Sub btnIgnore_Click(sender As Object, e As EventArgs) Handles btnIgnore.Click
        Dim id As String = Convert.ToString(btnIgnore.Tag)
        If _settings.Ignored.Contains(id) Then
            _settings.Ignored.Remove(id)
        Else
            _settings.Ignored.Add(id)
        End If
        _settings.Save()
        Rescore()
    End Sub

    Private Sub Rescore()
        RefreshIgnoredButton()
        If _last Is Nothing Then Return
        _last.Rescore(_settings.Ignored)
        RenderReport(_last)
    End Sub

    Private Sub RefreshIgnoredButton()
        btnIgnored.Text = Loc.T("Ignored (", "Αγνοημένα (") & _settings.Ignored.Count & ")"
    End Sub

    Private Sub btnIgnored_Click(sender As Object, e As EventArgs) Handles btnIgnored.Click
        Dim titles As New Dictionary(Of String, String)
        If _last IsNot Nothing Then
            For Each c In _last.Results
                titles(c.Id) = c.Title
            Next
        End If
        Using f As New frmIgnored(_settings, titles)
            f.ShowDialog(Me)
        End Using
        Rescore()
    End Sub

    ' ---------- report buttons ----------

    Private Sub btnCopy_Click(sender As Object, e As EventArgs) Handles btnCopy.Click
        If _last Is Nothing Then Return
        Clipboard.SetText(_last.ToText())
    End Sub

    Private Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        If _last Is Nothing Then Return
        Using dlg As New SaveFileDialog()
            dlg.Filter = "Text (*.txt)|*.txt|HTML (*.html)|*.html|JSON (*.json)|*.json"
            dlg.FileName = $"SecurityTest-{_last.Time:yyyyMMdd-HHmm}"
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Try
                    _last.Save(dlg.FileName)
                Catch ex As Exception When TypeOf ex Is IO.IOException OrElse TypeOf ex Is UnauthorizedAccessException
                    MessageBox.Show(Me, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End Try
            End If
        End Using
    End Sub

    Private Sub btnHistory_Click(sender As Object, e As EventArgs) Handles btnHistory.Click
        Using f As New frmHistory()
            f.ShowDialog(Me)
        End Using
    End Sub

    ' ---------- self-update ----------

    Private Async Sub frmMain_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
        Using cts As New CancellationTokenSource(TimeSpan.FromSeconds(15))
            _update = Await Updater.CheckAsync(Version.Parse(RunReport.AppVer()), cts.Token)
        End Using
        If _update IsNot Nothing AndAlso Not IsDisposed Then
            lnkUpdate.Text = Loc.T($"Version {_update.Version} is available - click to update.", $"Διαθέσιμη η έκδοση {_update.Version} - πατήστε για ενημέρωση.")
            lnkUpdate.Visible = True
        End If
    End Sub

    Private Async Sub lnkUpdate_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles lnkUpdate.LinkClicked
        If _update Is Nothing Then Return
        lnkUpdate.Enabled = False
        lnkUpdate.Text = Loc.T("Downloading the update...", "Λήψη της ενημέρωσης...")
        Try
            Await Updater.DownloadAndStartAsync(_update, CancellationToken.None)
            Application.Exit()
        Catch ex As Exception When TypeOf ex Is Net.Http.HttpRequestException OrElse TypeOf ex Is IO.IOException OrElse TypeOf ex Is UnauthorizedAccessException
            lnkUpdate.Enabled = True
            lnkUpdate.Text = Loc.T("The update failed: ", "Η ενημέρωση απέτυχε: ") & ex.Message
        End Try
    End Sub

    Private Sub frmMain_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        _cts?.Cancel()
    End Sub

End Class
