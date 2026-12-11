Imports System.Drawing
Imports System.Windows.Forms

' The results the user marked as expected. Select some and press Remove to score them again.
Public Class frmIgnored
    Inherits Form

    Private ReadOnly _settings As AppSettings
    Private ReadOnly _titles As Dictionary(Of String, String)
    Private ReadOnly _list As New ListBox()
    Private ReadOnly _remove As New Button()
    Private ReadOnly _info As New Label()

    Public Sub New(settings As AppSettings, titles As Dictionary(Of String, String))
        _settings = settings
        _titles = titles
        Text = Loc.T("Ignored results", "Αγνοημένα αποτελέσματα")
        StartPosition = FormStartPosition.CenterParent
        Size = New Size(520, 380)
        MinimumSize = New Size(380, 260)
        AutoScaleMode = AutoScaleMode.Dpi

        _info.Text = Loc.T("These results are shown but not counted in the score. Select and remove to count them again.",
                           "Αυτά τα αποτελέσματα εμφανίζονται αλλά δεν μετρούν στον βαθμό. Επιλέξτε και αφαιρέστε για να μετρούν ξανά.")
        _info.Dock = DockStyle.Top
        _info.Height = 44
        _info.Padding = New Padding(8, 8, 8, 0)

        _list.Dock = DockStyle.Fill
        _list.SelectionMode = SelectionMode.MultiExtended

        _remove.Text = Loc.T("Remove selected", "Αφαίρεση επιλεγμένων")
        _remove.AutoSize = True
        _remove.Dock = DockStyle.Bottom

        Controls.Add(_list)
        Controls.Add(_info)
        Controls.Add(_remove)
        AddHandler _remove.Click, AddressOf OnRemove
        Fill()
    End Sub

    Private Sub Fill()
        _list.Items.Clear()
        For Each id In _settings.Ignored
            Dim title As String = Nothing
            _list.Items.Add(If(_titles.TryGetValue(id, title), title & "  (" & id & ")", id))
        Next
    End Sub

    Private Sub OnRemove(sender As Object, e As EventArgs)
        Dim remove As New List(Of Integer)
        For Each i As Integer In _list.SelectedIndices
            remove.Add(i)
        Next
        For Each i In remove.OrderByDescending(Function(x) x)
            _settings.Ignored.RemoveAt(i)
        Next
        _settings.Save()
        Fill()
    End Sub
End Class
