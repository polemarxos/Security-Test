Imports System.IO
Imports System.Text.Json

''' <summary>Past results, kept next to the exe (falls back to %LocalAppData% when that folder is read-only).</summary>
Public NotInheritable Class HistoryStore
    Private Const MaxRuns As Integer = 100
    Private Shared ReadOnly Options As New JsonSerializerOptions With {.WriteIndented = True}

    Private Sub New()
    End Sub

    Public Shared Function FilePath() As String
        Return AppData.PathFor("history.json")
    End Function

    Public Shared Function Load() As List(Of RunReport)
        Try
            Dim p As String = FilePath()
            If File.Exists(p) Then
                Dim list = JsonSerializer.Deserialize(Of List(Of RunReport))(File.ReadAllText(p))
                If list IsNot Nothing Then Return list
            End If
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is JsonException OrElse TypeOf ex Is UnauthorizedAccessException
        End Try
        Return New List(Of RunReport)
    End Function

    Public Shared Sub Add(run As RunReport)
        Dim list = Load()
        list.Add(run)
        If list.Count > MaxRuns Then list.RemoveRange(0, list.Count - MaxRuns)
        Save(list)
    End Sub

    Public Shared Sub Clear()
        Save(New List(Of RunReport))
    End Sub

    Private Shared Sub Save(list As List(Of RunReport))
        Try
            File.WriteAllText(FilePath(), JsonSerializer.Serialize(list, Options))
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ' History is a convenience; never stop the app for it.
        End Try
    End Sub
End Class
