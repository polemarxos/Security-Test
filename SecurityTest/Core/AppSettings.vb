Imports System.IO
Imports System.Text.Json

Public NotInheritable Class AppSettings
    Public Property Theme As String = "dark"
    Public Property SkipInternet As Boolean
    ''' <summary>Result ids the user marked as expected.</summary>
    Public Property Ignored As New List(Of String)

    Private Shared ReadOnly Options As New JsonSerializerOptions With {.WriteIndented = True}

    Public Shared Function FromJson(json As String) As AppSettings
        Try
            Dim s = JsonSerializer.Deserialize(Of AppSettings)(json)
            If s IsNot Nothing Then
                If s.Ignored Is Nothing Then s.Ignored = New List(Of String)
                Return s
            End If
        Catch ex As JsonException
        End Try
        Return New AppSettings()
    End Function

    Public Function ToJson() As String
        Return JsonSerializer.Serialize(Me, Options)
    End Function

    Public Shared Function Load() As AppSettings
        Try
            Dim p As String = AppData.PathFor("settings.json")
            If File.Exists(p) Then Return FromJson(File.ReadAllText(p))
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
        End Try
        Return New AppSettings()
    End Function

    Public Sub Save()
        Try
            File.WriteAllText(AppData.PathFor("settings.json"), ToJson())
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ' Settings are a convenience; never stop the app for them.
        End Try
    End Sub
End Class
