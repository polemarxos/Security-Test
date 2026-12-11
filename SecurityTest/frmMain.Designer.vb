<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class frmMain
    Inherits System.Windows.Forms.Form

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        pnlHeader = New System.Windows.Forms.Panel()
        lblTitle = New System.Windows.Forms.Label()
        lblSubtitle = New System.Windows.Forms.Label()
        gauge = New ScoreGauge()
        sumBar = New SummaryBar()
        pnlTop = New System.Windows.Forms.FlowLayoutPanel()
        btnStart = New System.Windows.Forms.Button()
        chkOffline = New System.Windows.Forms.CheckBox()
        btnCopy = New System.Windows.Forms.Button()
        btnSave = New System.Windows.Forms.Button()
        btnHistory = New System.Windows.Forms.Button()
        btnIgnored = New System.Windows.Forms.Button()
        btnTheme = New System.Windows.Forms.Button()
        prgRun = New System.Windows.Forms.ProgressBar()
        lstResults = New ResultsList()
        pnlDetail = New System.Windows.Forms.Panel()
        lblDetailTitle = New System.Windows.Forms.Label()
        lblDetailText = New System.Windows.Forms.Label()
        lblDetailHint = New System.Windows.Forms.Label()
        pnlDetailButtons = New System.Windows.Forms.FlowLayoutPanel()
        btnFix = New System.Windows.Forms.Button()
        btnIgnore = New System.Windows.Forms.Button()
        lnkUpdate = New System.Windows.Forms.LinkLabel()
        pnlHeader.SuspendLayout()
        pnlTop.SuspendLayout()
        pnlDetail.SuspendLayout()
        pnlDetailButtons.SuspendLayout()
        SuspendLayout()
        '
        'pnlHeader
        '
        pnlHeader.Controls.Add(lblTitle)
        pnlHeader.Controls.Add(lblSubtitle)
        pnlHeader.Controls.Add(gauge)
        pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
        pnlHeader.Name = "pnlHeader"
        pnlHeader.Size = New System.Drawing.Size(900, 118)
        pnlHeader.TabIndex = 6
        '
        'lblTitle
        '
        lblTitle.AutoSize = True
        lblTitle.Font = New System.Drawing.Font("Segoe UI Semibold", 20.0!)
        lblTitle.ForeColor = System.Drawing.Color.White
        lblTitle.Location = New System.Drawing.Point(24, 20)
        lblTitle.Name = "lblTitle"
        lblTitle.Text = "Security Test"
        '
        'lblSubtitle
        '
        lblSubtitle.AutoSize = True
        lblSubtitle.Font = New System.Drawing.Font("Segoe UI", 9.5!)
        lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(190, 202, 220)
        lblSubtitle.Location = New System.Drawing.Point(27, 68)
        lblSubtitle.Name = "lblSubtitle"
        '
        'gauge
        '
        gauge.Dock = System.Windows.Forms.DockStyle.Right
        gauge.Name = "gauge"
        gauge.Size = New System.Drawing.Size(140, 118)
        gauge.TabStop = False
        '
        'sumBar
        '
        sumBar.Dock = System.Windows.Forms.DockStyle.Top
        sumBar.Name = "sumBar"
        sumBar.Size = New System.Drawing.Size(900, 84)
        sumBar.TabStop = False
        '
        'pnlTop
        '
        pnlTop.AutoSize = True
        pnlTop.Controls.Add(btnStart)
        pnlTop.Controls.Add(chkOffline)
        pnlTop.Controls.Add(btnCopy)
        pnlTop.Controls.Add(btnSave)
        pnlTop.Controls.Add(btnHistory)
        pnlTop.Controls.Add(btnIgnored)
        pnlTop.Controls.Add(btnTheme)
        pnlTop.Dock = System.Windows.Forms.DockStyle.Top
        pnlTop.Name = "pnlTop"
        pnlTop.Padding = New System.Windows.Forms.Padding(20, 6, 20, 10)
        pnlTop.TabIndex = 5
        '
        'btnStart
        '
        btnStart.AutoSize = True
        btnStart.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        btnStart.Name = "btnStart"
        btnStart.Padding = New System.Windows.Forms.Padding(14, 2, 14, 2)
        btnStart.TabIndex = 0
        btnStart.Text = "Start"
        '
        'chkOffline
        '
        chkOffline.AutoSize = True
        chkOffline.Margin = New System.Windows.Forms.Padding(8, 8, 12, 0)
        chkOffline.Name = "chkOffline"
        chkOffline.TabIndex = 1
        chkOffline.Text = "Skip internet tests"
        chkOffline.UseVisualStyleBackColor = True
        '
        'btnCopy
        '
        btnCopy.AutoSize = True
        btnCopy.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        btnCopy.Name = "btnCopy"
        btnCopy.Padding = New System.Windows.Forms.Padding(8, 2, 8, 2)
        btnCopy.TabIndex = 2
        btnCopy.Text = "Copy"
        '
        'btnSave
        '
        btnSave.AutoSize = True
        btnSave.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        btnSave.Name = "btnSave"
        btnSave.Padding = New System.Windows.Forms.Padding(8, 2, 8, 2)
        btnSave.TabIndex = 3
        btnSave.Text = "Save"
        '
        'btnHistory
        '
        btnHistory.AutoSize = True
        btnHistory.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        btnHistory.Name = "btnHistory"
        btnHistory.Padding = New System.Windows.Forms.Padding(8, 2, 8, 2)
        btnHistory.TabIndex = 4
        btnHistory.Text = "History"
        '
        'btnIgnored
        '
        btnIgnored.AutoSize = True
        btnIgnored.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        btnIgnored.Name = "btnIgnored"
        btnIgnored.Padding = New System.Windows.Forms.Padding(8, 2, 8, 2)
        btnIgnored.TabIndex = 5
        btnIgnored.Text = "Ignored"
        '
        'btnTheme
        '
        btnTheme.AutoSize = True
        btnTheme.Margin = New System.Windows.Forms.Padding(0, 0, 0, 0)
        btnTheme.Name = "btnTheme"
        btnTheme.Padding = New System.Windows.Forms.Padding(8, 2, 8, 2)
        btnTheme.TabIndex = 6
        btnTheme.Text = "Theme"
        '
        'prgRun
        '
        prgRun.Dock = System.Windows.Forms.DockStyle.Top
        prgRun.MarqueeAnimationSpeed = 25
        prgRun.Name = "prgRun"
        prgRun.Size = New System.Drawing.Size(900, 4)
        prgRun.Style = System.Windows.Forms.ProgressBarStyle.Marquee
        prgRun.Visible = False
        '
        'lstResults
        '
        lstResults.Dock = System.Windows.Forms.DockStyle.Fill
        lstResults.Name = "lstResults"
        lstResults.TabIndex = 7
        '
        'pnlDetail
        '
        pnlDetail.Controls.Add(lblDetailTitle)
        pnlDetail.Controls.Add(lblDetailText)
        pnlDetail.Controls.Add(lblDetailHint)
        pnlDetail.Controls.Add(pnlDetailButtons)
        pnlDetail.Dock = System.Windows.Forms.DockStyle.Bottom
        pnlDetail.Name = "pnlDetail"
        pnlDetail.Size = New System.Drawing.Size(900, 154)
        pnlDetail.TabIndex = 8
        '
        'lblDetailTitle
        '
        lblDetailTitle.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        lblDetailTitle.AutoEllipsis = True
        lblDetailTitle.Font = New System.Drawing.Font("Segoe UI Semibold", 11.0!)
        lblDetailTitle.Location = New System.Drawing.Point(20, 12)
        lblDetailTitle.Name = "lblDetailTitle"
        lblDetailTitle.Size = New System.Drawing.Size(860, 26)
        '
        'lblDetailText
        '
        lblDetailText.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        lblDetailText.Location = New System.Drawing.Point(22, 42)
        lblDetailText.Name = "lblDetailText"
        lblDetailText.Size = New System.Drawing.Size(858, 36)
        '
        'lblDetailHint
        '
        lblDetailHint.Anchor = System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left Or System.Windows.Forms.AnchorStyles.Right
        lblDetailHint.Location = New System.Drawing.Point(22, 80)
        lblDetailHint.Name = "lblDetailHint"
        lblDetailHint.Size = New System.Drawing.Size(858, 22)
        '
        'pnlDetailButtons
        '
        pnlDetailButtons.AutoSize = True
        pnlDetailButtons.Controls.Add(btnFix)
        pnlDetailButtons.Controls.Add(btnIgnore)
        pnlDetailButtons.Location = New System.Drawing.Point(20, 108)
        pnlDetailButtons.Name = "pnlDetailButtons"
        '
        'btnFix
        '
        btnFix.AutoSize = True
        btnFix.Margin = New System.Windows.Forms.Padding(0, 0, 8, 0)
        btnFix.Name = "btnFix"
        btnFix.Padding = New System.Windows.Forms.Padding(14, 2, 14, 2)
        btnFix.TabIndex = 0
        btnFix.Text = "Fix..."
        '
        'btnIgnore
        '
        btnIgnore.AutoSize = True
        btnIgnore.Margin = New System.Windows.Forms.Padding(0, 0, 0, 0)
        btnIgnore.Name = "btnIgnore"
        btnIgnore.Padding = New System.Windows.Forms.Padding(14, 2, 14, 2)
        btnIgnore.TabIndex = 1
        btnIgnore.Text = "Ignore"
        '
        'lnkUpdate
        '
        lnkUpdate.Dock = System.Windows.Forms.DockStyle.Bottom
        lnkUpdate.Name = "lnkUpdate"
        lnkUpdate.Padding = New System.Windows.Forms.Padding(20, 6, 0, 6)
        lnkUpdate.Size = New System.Drawing.Size(900, 30)
        lnkUpdate.TabIndex = 9
        lnkUpdate.Visible = False
        '
        'frmMain
        '
        AutoScaleDimensions = New System.Drawing.SizeF(96.0!, 96.0!)
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi
        ClientSize = New System.Drawing.Size(900, 720)
        Controls.Add(lstResults)
        Controls.Add(pnlDetail)
        Controls.Add(lnkUpdate)
        Controls.Add(prgRun)
        Controls.Add(pnlTop)
        Controls.Add(sumBar)
        Controls.Add(pnlHeader)
        Font = New System.Drawing.Font("Segoe UI", 9.5!)
        MinimumSize = New System.Drawing.Size(760, 600)
        Name = "frmMain"
        StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Text = "Security Test"
        pnlHeader.ResumeLayout(False)
        pnlHeader.PerformLayout()
        pnlTop.ResumeLayout(False)
        pnlTop.PerformLayout()
        pnlDetailButtons.ResumeLayout(False)
        pnlDetailButtons.PerformLayout()
        pnlDetail.ResumeLayout(False)
        pnlDetail.PerformLayout()
        ResumeLayout(False)
        PerformLayout()
    End Sub

    Friend WithEvents pnlHeader As System.Windows.Forms.Panel
    Friend WithEvents lblTitle As System.Windows.Forms.Label
    Friend WithEvents lblSubtitle As System.Windows.Forms.Label
    Friend WithEvents gauge As ScoreGauge
    Friend WithEvents sumBar As SummaryBar
    Friend WithEvents pnlTop As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnStart As System.Windows.Forms.Button
    Friend WithEvents chkOffline As System.Windows.Forms.CheckBox
    Friend WithEvents btnCopy As System.Windows.Forms.Button
    Friend WithEvents btnSave As System.Windows.Forms.Button
    Friend WithEvents btnHistory As System.Windows.Forms.Button
    Friend WithEvents btnIgnored As System.Windows.Forms.Button
    Friend WithEvents btnTheme As System.Windows.Forms.Button
    Friend WithEvents prgRun As System.Windows.Forms.ProgressBar
    Friend WithEvents lstResults As ResultsList
    Friend WithEvents pnlDetail As System.Windows.Forms.Panel
    Friend WithEvents lblDetailTitle As System.Windows.Forms.Label
    Friend WithEvents lblDetailText As System.Windows.Forms.Label
    Friend WithEvents lblDetailHint As System.Windows.Forms.Label
    Friend WithEvents pnlDetailButtons As System.Windows.Forms.FlowLayoutPanel
    Friend WithEvents btnFix As System.Windows.Forms.Button
    Friend WithEvents btnIgnore As System.Windows.Forms.Button
    Friend WithEvents lnkUpdate As System.Windows.Forms.LinkLabel

End Class
