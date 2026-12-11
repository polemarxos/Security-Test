Imports System.IO

''' <summary>Where the app keeps its files: next to the exe, or %LocalAppData%\SecurityTest when that folder is read-only.</summary>
Public NotInheritable Class AppData
    Private Shared _folder As String

    Private Sub New()
    End Sub

    Public Shared Function PathFor(fileName As String) As String
        If _folder Is Nothing Then
            Try
                Dim test As String = Path.Combine(AppContext.BaseDirectory, ".write-test")
                File.WriteAllText(test, "")
                File.Delete(test)
                _folder = AppContext.BaseDirectory
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                _folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SecurityTest")
                Directory.CreateDirectory(_folder)
            End Try
        End If
        Return Path.Combine(_folder, fileName)
    End Function
End Class
