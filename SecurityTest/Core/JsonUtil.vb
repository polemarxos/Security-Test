Imports System.Text.Json

Friend Module JsonUtil

    ''' <summary>The objects of a JSON array (or the object itself).</summary>
    Friend Function Items(root As JsonElement) As List(Of JsonElement)
        Dim list As New List(Of JsonElement)
        If root.ValueKind = JsonValueKind.Array Then
            For Each e In root.EnumerateArray()
                If e.ValueKind = JsonValueKind.Object Then list.Add(e)
            Next
        ElseIf root.ValueKind = JsonValueKind.Object Then
            list.Add(root)
        End If
        Return list
    End Function

    Friend Function Str(el As JsonElement, name As String) As String
        Dim v As JsonElement
        If el.TryGetProperty(name, v) Then
            Select Case v.ValueKind
                Case JsonValueKind.String : Return If(v.GetString(), "")
                Case JsonValueKind.True : Return "True"
                Case JsonValueKind.False : Return "False"
                Case JsonValueKind.Number : Return v.GetRawText()
            End Select
        End If
        Return ""
    End Function

    Friend Function Lng(el As JsonElement, name As String) As Long?
        Dim v As JsonElement
        If el.TryGetProperty(name, v) Then
            Dim n As Long
            If v.ValueKind = JsonValueKind.Number AndAlso v.TryGetInt64(n) Then Return n
            If v.ValueKind = JsonValueKind.String AndAlso Long.TryParse(v.GetString(), n) Then Return n
        End If
        Return Nothing
    End Function

    Friend Function Bool(el As JsonElement, name As String) As Boolean?
        Dim v As JsonElement
        If el.TryGetProperty(name, v) Then
            If v.ValueKind = JsonValueKind.True Then Return True
            If v.ValueKind = JsonValueKind.False Then Return False
            If v.ValueKind = JsonValueKind.String Then
                Dim b As Boolean
                If Boolean.TryParse(v.GetString(), b) Then Return b
            End If
        End If
        Return Nothing
    End Function

End Module
