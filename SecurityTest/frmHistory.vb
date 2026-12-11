Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms

' A small line chart of the score over the last runs.
Friend Class ChartPanel
    Inherits Panel

    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Scores As New List(Of Integer)

    Public Sub New()
        DoubleBuffered = True
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        Dim r As Rectangle = ClientRectangle
        r.Inflate(-34, -14)
        If Scores.Count < 2 OrElse r.Width < 20 OrElse r.Height < 20 Then
            TextRenderer.DrawText(g, Loc.T("The chart needs at least two runs.", "Το γράφημα χρειάζεται τουλάχιστον δύο εκτελέσεις."), Font, ClientRectangle, SystemColors.GrayText)
            Return
        End If
        Using guide As New Pen(Color.LightGray) With {.DashStyle = Drawing2D.DashStyle.Dash}
            For Each level In {60, 85}
                Dim y As Single = r.Bottom - CSng(level) / 100.0F * r.Height
                g.DrawLine(guide, r.Left, y, r.Right, y)
                TextRenderer.DrawText(g, level.ToString(), Font, New Point(0, CInt(y) - 8), SystemColors.GrayText)
            Next
        End Using
        Dim pts(Scores.Count - 1) As PointF
        For i As Integer = 0 To Scores.Count - 1
            pts(i) = New PointF(r.Left + i * (r.Width / (Scores.Count - 1.0F)), r.Bottom - Scores(i) / 100.0F * r.Height)
        Next
        Using pen As New Pen(Color.SteelBlue, 2.0F)
            g.DrawLines(pen, pts)
        End Using
        For Each p In pts
            g.FillEllipse(Brushes.SteelBlue, p.X - 3, p.Y - 3, 6, 6)
        Next
    End Sub
End Class

' Past runs: a list on the left, the full report of the selected run on the right, a score chart below.
Public Class frmHistory
    Inherits Form

    Private ReadOnly _list As New ListView()
    Private ReadOnly _text As New TextBox()
    Private ReadOnly _clear As New Button()
    Private ReadOnly _chart As New ChartPanel()
    Private _runs As List(Of RunReport)

    Public Sub New()
        Text = Loc.T("History", "Ιστορικό")
        StartPosition = FormStartPosition.CenterParent
        Size = New Size(900, 600)
        MinimumSize = New Size(600, 400)
        AutoScaleMode = AutoScaleMode.Dpi

        _list.View = View.Details
        _list.FullRowSelect = True
        _list.HideSelection = False
        _list.MultiSelect = False
        _list.Dock = DockStyle.Left
        _list.Width = 330
        _list.Columns.Add(Loc.T("Date", "Ημερομηνία"), 140)
        _list.Columns.Add(Loc.T("Score", "Βαθμός"), 55)
        _list.Columns.Add("✔", 40)
        _list.Columns.Add("▲", 40)
        _list.Columns.Add("✖", 40)

        _text.Multiline = True
        _text.ReadOnly = True
        _text.ScrollBars = ScrollBars.Both
        _text.WordWrap = False
        _text.Font = New Font("Consolas", 9.5F)
        _text.Dock = DockStyle.Fill

        _chart.Dock = DockStyle.Bottom
        _chart.Height = 110

        _clear.Text = Loc.T("Clear history", "Εκκαθάριση ιστορικού")
        _clear.AutoSize = True
        _clear.Dock = DockStyle.Bottom

        Controls.Add(_text)
        Controls.Add(_list)
        Controls.Add(_chart)
        Controls.Add(_clear)
        AddHandler _list.SelectedIndexChanged, AddressOf OnSelect
        AddHandler _clear.Click, AddressOf OnClear
        Fill()
    End Sub

    Private Sub Fill()
        _runs = HistoryStore.Load()
        _list.Items.Clear()
        For i As Integer = _runs.Count - 1 To 0 Step -1
            Dim r = _runs(i)
            Dim item As New ListViewItem(r.Time.ToString("yyyy-MM-dd HH:mm")) With {.Tag = r}
            item.SubItems.Add(r.Score.ToString())
            item.SubItems.Add(r.Pass.ToString())
            item.SubItems.Add(r.Warn.ToString())
            item.SubItems.Add(r.Fail.ToString())
            _list.Items.Add(item)
        Next
        _chart.Scores = _runs.Skip(Math.Max(0, _runs.Count - 30)).Select(Function(r) r.Score).ToList()
        _chart.Invalidate()
        If _list.Items.Count > 0 Then
            _list.Items(0).Selected = True
        Else
            _text.Text = Loc.T("No runs yet.", "Δεν υπάρχουν ακόμη εκτελέσεις.")
        End If
    End Sub

    Private Sub OnSelect(sender As Object, e As EventArgs)
        If _list.SelectedItems.Count = 0 Then Return
        Dim r = TryCast(_list.SelectedItems(0).Tag, RunReport)
        If r IsNot Nothing Then _text.Text = r.ToText()
    End Sub

    Private Sub OnClear(sender As Object, e As EventArgs)
        If MessageBox.Show(Me, Loc.T("Delete all saved results?", "Διαγραφή όλων των αποθηκευμένων αποτελεσμάτων;"), Text,
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            HistoryStore.Clear()
            Fill()
        End If
    End Sub
End Class
