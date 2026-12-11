Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

' Colours for the dark and light theme.
Friend NotInheritable Class Palette
    Friend ReadOnly Background As Color
    Friend ReadOnly Surface As Color
    Friend ReadOnly Border As Color
    Friend ReadOnly Text As Color
    Friend ReadOnly Muted As Color
    Friend ReadOnly Accent As Color
    Friend ReadOnly Selected As Color
    Friend ReadOnly Hover As Color
    Friend ReadOnly Good As Color
    Friend ReadOnly Bad As Color
    Friend ReadOnly Caution As Color
    Friend ReadOnly Note As Color
    Friend ReadOnly HeaderBack As Color

    Private Sub New(dark As Boolean)
        If dark Then
            Background = Color.FromArgb(24, 25, 28)
            Surface = Color.FromArgb(36, 38, 43)
            Border = Color.FromArgb(58, 61, 68)
            Text = Color.FromArgb(232, 234, 238)
            Muted = Color.FromArgb(145, 150, 160)
            Accent = Color.FromArgb(47, 124, 246)
            Selected = Color.FromArgb(40, 56, 84)
            Hover = Color.FromArgb(33, 35, 40)
            Good = Color.FromArgb(63, 185, 80)
            Bad = Color.FromArgb(248, 81, 73)
            Caution = Color.FromArgb(240, 170, 40)
            Note = Color.FromArgb(79, 172, 254)
            HeaderBack = Color.FromArgb(14, 30, 54)
        Else
            Background = Color.FromArgb(242, 244, 247)
            Surface = Color.White
            Border = Color.FromArgb(221, 225, 231)
            Text = Color.FromArgb(31, 35, 40)
            Muted = Color.FromArgb(100, 108, 120)
            Accent = Color.FromArgb(0, 102, 204)
            Selected = Color.FromArgb(220, 234, 252)
            Hover = Color.FromArgb(234, 239, 246)
            Good = Color.FromArgb(26, 127, 55)
            Bad = Color.FromArgb(207, 34, 46)
            Caution = Color.FromArgb(176, 118, 0)
            Note = Color.FromArgb(9, 105, 218)
            HeaderBack = Color.FromArgb(18, 44, 80)
        End If
    End Sub

    Friend Shared ReadOnly Dark As New Palette(True)
    Friend Shared ReadOnly Light As New Palette(False)

    Friend Shared Function ForName(name As String) As Palette
        Return If(String.Equals(name, "light", StringComparison.OrdinalIgnoreCase), Light, Dark)
    End Function

    Friend Function ColorOf(o As Outcome) As Color
        Select Case o
            Case Outcome.Pass : Return Good
            Case Outcome.Fail : Return Bad
            Case Outcome.Warn : Return Caution
            Case Outcome.Info : Return Note
            Case Else : Return Muted
        End Select
    End Function
End Class

Friend Module Gfx

    Friend Function RoundRect(r As Rectangle, radius As Integer) As GraphicsPath
        Dim p As New GraphicsPath()
        Dim d As Integer = radius * 2
        p.AddArc(r.Left, r.Top, d, d, 180, 90)
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90)
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90)
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90)
        p.CloseFigure()
        Return p
    End Function

    Friend Function Shade(c As Color, amount As Integer) As Color
        Dim r As Integer = Math.Max(0, Math.Min(255, c.R + amount))
        Dim g As Integer = Math.Max(0, Math.Min(255, c.G + amount))
        Dim b As Integer = Math.Max(0, Math.Min(255, c.B + amount))
        Return Color.FromArgb(r, g, b)
    End Function

    ' Flat, modern button: filled with the accent colour when primary, outlined otherwise.
    Friend Sub StyleButton(b As Button, pal As Palette, primary As Boolean)
        b.FlatStyle = FlatStyle.Flat
        b.Cursor = Cursors.Hand
        b.UseVisualStyleBackColor = False
        b.FlatAppearance.BorderSize = If(primary, 0, 1)
        b.FlatAppearance.BorderColor = pal.Border
        b.BackColor = If(primary, pal.Accent, pal.Surface)
        b.ForeColor = If(primary, Color.White, pal.Text)
        b.FlatAppearance.MouseOverBackColor = If(primary, Shade(pal.Accent, 22), pal.Hover)
        b.FlatAppearance.MouseDownBackColor = If(primary, Shade(pal.Accent, -18), pal.Selected)
        b.MinimumSize = New Size(0, 34)
    End Sub

End Module
