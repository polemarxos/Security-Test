Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

' Custom-drawn controls of the main window. They have no public properties (the WinForms designer rules
' require extra attributes for those); they are set through methods.

Friend NotInheritable Class ScoreGauge
    Inherits Control

    Private _score As Integer = -1
    Private _caption As String = ""
    Private _ring As Color = Color.White
    Private ReadOnly _big As New Font("Segoe UI Semibold", 20.0F)
    Private ReadOnly _small As New Font("Segoe UI", 8.5F)

    Public Sub New()
        DoubleBuffered = True
        SetStyle(ControlStyles.ResizeRedraw, True)
    End Sub

    Friend Sub SetScore(score As Integer, caption As String, ring As Color, back As Color)
        _score = score
        _caption = caption
        _ring = ring
        BackColor = back
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim d As Integer = Math.Min(Width, Height) - 24
        If d < 30 Then Return
        Dim rect As New Rectangle((Width - d) \ 2, (Height - d) \ 2, d, d)
        Using track As New Pen(Color.FromArgb(70, 255, 255, 255), 9.0F)
            g.DrawEllipse(track, rect)
        End Using
        If _score > 0 Then
            Using arc As New Pen(_ring, 9.0F)
                arc.StartCap = LineCap.Round
                arc.EndCap = LineCap.Round
                g.DrawArc(arc, rect, -90.0F, 360.0F * _score / 100.0F)
            End Using
        End If
        Dim fmtCenter As TextFormatFlags = TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding
        TextRenderer.DrawText(g, If(_score < 0, "–", _score.ToString()), _big,
                              New Rectangle(rect.Left, rect.Top + d \ 2 - 24, d, 32), Color.White, fmtCenter)
        TextRenderer.DrawText(g, _caption, _small,
                              New Rectangle(rect.Left, rect.Top + d \ 2 + 8, d, 18), Color.FromArgb(200, 210, 225), fmtCenter)
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _big.Dispose()
            _small.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class

Friend NotInheritable Class SummaryBar
    Inherits Control

    Private _pass As Integer
    Private _warn As Integer
    Private _fail As Integer
    Private _has As Boolean
    Private _pal As Palette = Palette.Dark
    Private ReadOnly _big As New Font("Segoe UI Semibold", 20.0F)
    Private ReadOnly _cap As New Font("Segoe UI", 9.0F)

    Public Sub New()
        DoubleBuffered = True
        SetStyle(ControlStyles.ResizeRedraw, True)
    End Sub

    Friend Sub SetValues(pass As Integer, warn As Integer, fail As Integer, has As Boolean, pal As Palette)
        _pass = pass
        _warn = warn
        _fail = fail
        _has = has
        _pal = pal
        BackColor = pal.Background
        Invalidate()
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        Const padX As Integer = 20
        Const gap As Integer = 12
        Dim w As Integer = (Width - padX * 2 - gap * 2) \ 3
        If w < 60 Then Return
        Dim labels As String() = {Loc.T("Passed", "Επιτυχίες"), Loc.T("Warnings", "Προειδοποιήσεις"), Loc.T("Failed", "Αποτυχίες")}
        Dim values As Integer() = {_pass, _warn, _fail}
        Dim colors As Color() = {_pal.Good, _pal.Caution, _pal.Bad}
        Dim fmtLeft As TextFormatFlags = TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding Or TextFormatFlags.EndEllipsis
        For i As Integer = 0 To 2
            Dim card As New Rectangle(padX + i * (w + gap), 10, w, Height - 20)
            Using path As GraphicsPath = RoundRect(card, 8)
                Using fill As New SolidBrush(_pal.Surface)
                    g.FillPath(fill, path)
                End Using
                Using pen As New Pen(_pal.Border)
                    g.DrawPath(pen, path)
                End Using
            End Using
            Dim stripe As New Rectangle(card.Left + 10, card.Top + 12, 4, card.Height - 24)
            Using path As GraphicsPath = RoundRect(stripe, 2)
                Using b As New SolidBrush(colors(i))
                    g.FillPath(b, path)
                End Using
            End Using
            TextRenderer.DrawText(g, If(_has, values(i).ToString(), "–"), _big,
                                  New Rectangle(card.Left + 24, card.Top + 6, w - 30, 34), colors(i), fmtLeft)
            TextRenderer.DrawText(g, labels(i), _cap,
                                  New Rectangle(card.Left + 26, card.Top + 40, w - 32, 20), _pal.Muted, fmtLeft)
        Next
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _big.Dispose()
            _cap.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class

' A scrolling list of results grouped under headers. Click or use the arrow keys to select a result.
Friend NotInheritable Class ResultsList
    Inherits Panel

    Private NotInheritable Class Row
        Friend Kind As Integer          ' 0 = group header, 1 = change line, 2 = result
        Friend Text As String = ""
        Friend Extra As String = ""
        Friend ExtraColor As Color
        Friend Item As CheckResult
        Friend Top As Integer
        Friend Height As Integer
    End Class

    Friend Event SelectionChanged As EventHandler

    Private Const HeaderH As Integer = 38
    Private Const ChangeH As Integer = 26
    Private Const ItemH As Integer = 56

    Private ReadOnly _rows As New List(Of Row)
    Private _pal As Palette = Palette.Dark
    Private _selId As String
    Private _hover As Integer = -1
    Private _empty As String = ""
    Private ReadOnly _fHead As New Font("Segoe UI Semibold", 10.0F)
    Private ReadOnly _fTitle As New Font("Segoe UI Semibold", 10.0F)
    Private ReadOnly _fText As New Font("Segoe UI", 9.0F)
    Private ReadOnly _fBadge As New Font("Segoe UI Symbol", 10.0F)

    Public Sub New()
        AutoScroll = True
        DoubleBuffered = True
        TabStop = True
        SetStyle(ControlStyles.Selectable Or ControlStyles.ResizeRedraw, True)
    End Sub

    ' ---------- data ----------

    Friend Sub SetEmpty(text As String, pal As Palette)
        _pal = pal
        BackColor = pal.Background
        _rows.Clear()
        _selId = Nothing
        _empty = text
        AutoScrollMinSize = New Size(0, 0)
        Invalidate()
        RaiseEvent SelectionChanged(Me, EventArgs.Empty)
    End Sub

    Friend Sub SetData(results As List(Of CheckResult), changes As List(Of String), pal As Palette)
        _pal = pal
        BackColor = pal.Background
        _rows.Clear()
        _empty = ""
        Dim y As Integer = 6
        If changes IsNot Nothing AndAlso changes.Count > 0 Then
            AddRow(New Row With {.Kind = 0, .Text = Loc.T("Changes since the last run", "Αλλαγές από την προηγούμενη εκτέλεση"), .Height = HeaderH}, y)
            For Each ch In changes
                AddRow(New Row With {.Kind = 1, .Text = ch, .Height = ChangeH}, y)
            Next
        End If
        Dim group As String = Nothing
        For Each c In results
            If c.Group <> group Then
                group = c.Group
                Dim g As String = group
                Dim issues As Integer = results.Where(Function(x) x.Group = g AndAlso Not x.Ignored AndAlso
                                                          (x.Result = Outcome.Fail OrElse x.Result = Outcome.Warn)).Count()
                AddRow(New Row With {
                    .Kind = 0, .Text = group, .Height = HeaderH,
                    .Extra = If(issues = 0, Loc.T("All good", "Όλα εντάξει"), Loc.T($"{issues} to review", $"{issues} προς έλεγχο")),
                    .ExtraColor = If(issues = 0, pal.Good, pal.Caution)}, y)
            End If
            AddRow(New Row With {.Kind = 2, .Item = c, .Height = ItemH}, y)
        Next
        AutoScrollMinSize = New Size(0, y + 8)

        ' keep the selection if the result is still there, else pick the first problem
        If _selId Is Nothing OrElse Not _rows.Any(Function(x) x.Item IsNot Nothing AndAlso x.Item.Id = _selId) Then
            Dim first = _rows.FirstOrDefault(Function(x) x.Item IsNot Nothing AndAlso Not x.Item.Ignored AndAlso
                                                 (x.Item.Result = Outcome.Fail OrElse x.Item.Result = Outcome.Warn))
            _selId = If(first Is Nothing, Nothing, first.Item.Id)
        End If
        Invalidate()
        RaiseEvent SelectionChanged(Me, EventArgs.Empty)
    End Sub

    Private Sub AddRow(r As Row, ByRef y As Integer)
        r.Top = y
        y += r.Height
        _rows.Add(r)
    End Sub

    Friend Function SelectedResult() As CheckResult
        If _selId Is Nothing Then Return Nothing
        Dim r = _rows.FirstOrDefault(Function(x) x.Item IsNot Nothing AndAlso x.Item.Id = _selId)
        Return If(r Is Nothing, Nothing, r.Item)
    End Function

    ' ---------- painting ----------

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim g As Graphics = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        g.Clear(_pal.Background)
        Dim w As Integer = ClientSize.Width
        Dim fmtLeft As TextFormatFlags = TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix
        Dim fmtRight As TextFormatFlags = TextFormatFlags.Right Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding Or TextFormatFlags.NoPrefix
        Dim fmtCenter As TextFormatFlags = TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding

        If _rows.Count = 0 Then
            TextRenderer.DrawText(g, _empty, _fTitle, ClientRectangle, _pal.Muted, fmtCenter Or TextFormatFlags.WordBreak)
            Return
        End If

        Dim off As Integer = AutoScrollPosition.Y
        For i As Integer = 0 To _rows.Count - 1
            Dim r As Row = _rows(i)
            Dim y As Integer = r.Top + off
            If y + r.Height < 0 OrElse y > ClientSize.Height Then Continue For

            Select Case r.Kind
                Case 0 ' group header
                    TextRenderer.DrawText(g, r.Text.ToUpperInvariant(), _fHead, New Rectangle(20, y + 8, w - 160, HeaderH - 8), _pal.Muted, fmtLeft)
                    If r.Extra.Length > 0 Then
                        TextRenderer.DrawText(g, r.Extra, _fText, New Rectangle(w - 200, y + 8, 180, HeaderH - 8), r.ExtraColor, fmtRight)
                    End If
                    Using pen As New Pen(_pal.Border)
                        g.DrawLine(pen, 20, y + HeaderH - 1, w - 20, y + HeaderH - 1)
                    End Using

                Case 1 ' change line
                    TextRenderer.DrawText(g, "↻  " & r.Text, _fText, New Rectangle(24, y, w - 48, ChangeH), _pal.Caution, fmtLeft)

                Case Else ' result
                    Dim c As CheckResult = r.Item
                    Dim isSel As Boolean = (c.Id = _selId)
                    If isSel OrElse i = _hover Then
                        Using b As New SolidBrush(If(isSel, _pal.Selected, _pal.Hover))
                            g.FillRectangle(b, 0, y, w, ItemH)
                        End Using
                    End If
                    If isSel Then
                        Using b As New SolidBrush(_pal.Accent)
                            g.FillRectangle(b, 0, y, 3, ItemH)
                        End Using
                    End If
                    Dim col As Color = If(c.Ignored, _pal.Muted, _pal.ColorOf(c.Result))
                    Dim badge As New Rectangle(22, y + (ItemH - 28) \ 2, 28, 28)
                    Using b As New SolidBrush(col)
                        g.FillEllipse(b, badge)
                    End Using
                    TextRenderer.DrawText(g, RunReport.Symbol(c), _fBadge, badge, Color.White, fmtCenter)

                    Dim rightPad As Integer = If(c.Seconds.HasValue, 90, 20)
                    TextRenderer.DrawText(g, c.Title, _fTitle, New Rectangle(64, y + 8, w - 64 - rightPad, 22),
                                          If(c.Ignored, _pal.Muted, _pal.Text), fmtLeft)
                    TextRenderer.DrawText(g, c.Detail & If(c.Ignored, Loc.T("  [ignored]", "  [αγνοείται]"), ""), _fText,
                                          New Rectangle(64, y + 30, w - 64 - 20, 18), _pal.Muted, fmtLeft)
                    If c.Seconds.HasValue Then
                        TextRenderer.DrawText(g, c.Seconds.Value.ToString("0.0") & " s", _fText,
                                              New Rectangle(w - 90, y + 8, 70, 22), _pal.Muted, fmtRight)
                    End If
                    Using pen As New Pen(_pal.Border)
                        g.DrawLine(pen, 64, y + ItemH - 1, w - 20, y + ItemH - 1)
                    End Using
            End Select
        Next
    End Sub

    ' ---------- mouse and keyboard ----------

    Private Function RowAt(clientY As Integer) As Integer
        Dim y As Integer = clientY - AutoScrollPosition.Y
        For i As Integer = 0 To _rows.Count - 1
            If y >= _rows(i).Top AndAlso y < _rows(i).Top + _rows(i).Height Then Return i
        Next
        Return -1
    End Function

    Private Sub SelectRow(index As Integer)
        If index < 0 OrElse index >= _rows.Count OrElse _rows(index).Item Is Nothing Then Return
        _selId = _rows(index).Item.Id
        Invalidate()
        RaiseEvent SelectionChanged(Me, EventArgs.Empty)
    End Sub

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        Focus()
        SelectRow(RowAt(e.Y))
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        MyBase.OnMouseMove(e)
        Dim i As Integer = RowAt(e.Y)
        If i >= 0 AndAlso _rows(i).Kind <> 2 Then i = -1
        If i <> _hover Then
            _hover = i
            Invalidate()
        End If
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        MyBase.OnMouseLeave(e)
        If _hover <> -1 Then
            _hover = -1
            Invalidate()
        End If
    End Sub

    Protected Overrides Sub OnScroll(se As ScrollEventArgs)
        MyBase.OnScroll(se)
        Invalidate()
    End Sub

    Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
        Return keyData = Keys.Up OrElse keyData = Keys.Down OrElse MyBase.IsInputKey(keyData)
    End Function

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        MyBase.OnKeyDown(e)
        If e.KeyCode = Keys.Down Then
            MoveSelection(1)
            e.Handled = True
        ElseIf e.KeyCode = Keys.Up Then
            MoveSelection(-1)
            e.Handled = True
        End If
    End Sub

    Private Sub MoveSelection(direction As Integer)
        Dim current As Integer = _rows.FindIndex(Function(x) x.Item IsNot Nothing AndAlso x.Item.Id = _selId)
        Dim j As Integer = current + direction
        While j >= 0 AndAlso j < _rows.Count AndAlso _rows(j).Kind <> 2
            j += direction
        End While
        If j < 0 OrElse j >= _rows.Count Then Return
        SelectRow(j)
        Dim target As Row = _rows(j)
        Dim scrollY As Integer = -AutoScrollPosition.Y
        If target.Top < scrollY Then
            AutoScrollPosition = New Point(0, Math.Max(0, target.Top - 4))
        ElseIf target.Top + target.Height > scrollY + ClientSize.Height Then
            AutoScrollPosition = New Point(0, target.Top + target.Height - ClientSize.Height + 4)
        End If
        Invalidate()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            _fHead.Dispose()
            _fTitle.Dispose()
            _fText.Dispose()
            _fBadge.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
