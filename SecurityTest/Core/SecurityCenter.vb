Imports System.Text.Json
Imports System.Threading

Public NotInheritable Class ProductInfo
    Public Property Name As String = ""
    Public Property Enabled As Boolean
    Public Property UpToDate As Boolean = True
End Class

''' <summary>Antivirus / firewall products registered in Windows Security Center (works for third-party products).</summary>
Public NotInheritable Class SecurityCenter
    Private Sub New()
    End Sub

    Public Shared Async Function GetAsync(kind As String, ct As CancellationToken) As Task(Of List(Of ProductInfo))
        ' kind = "AntiVirusProduct" or "FirewallProduct"
        Dim json As String = Await Shell.QueryJsonAsync(
            "Get-CimInstance -Namespace root/SecurityCenter2 -ClassName " & kind & " | Select-Object displayName,productState", ct)
        Return Parse(json)
    End Function

    ''' <summary>Nothing = could not ask Windows; empty list = nothing registered.</summary>
    Public Shared Function Parse(json As String) As List(Of ProductInfo)
        If String.IsNullOrWhiteSpace(json) Then Return Nothing
        Dim list As New List(Of ProductInfo)
        Try
            Using doc As JsonDocument = JsonDocument.Parse(json)
                For Each el In JsonUtil.Items(doc.RootElement)
                    Dim name As String = JsonUtil.Str(el, "displayName")
                    Dim state As Long = If(JsonUtil.Lng(el, "productState"), 0L)
                    If name.Length = 0 Then Continue For
                    ' productState: byte 2 = 0x10/0x11 means "on"; last byte 0x00 means "up to date".
                    Dim b2 As Long = (state >> 8) And &HFFL
                    list.Add(New ProductInfo With {
                        .Name = name,
                        .Enabled = (b2 = &H10L OrElse b2 = &H11L),
                        .UpToDate = ((state And &HFFL) = 0L)})
                Next
            End Using
        Catch ex As JsonException
            Return Nothing
        End Try
        Return list
    End Function

    Public Shared Function IsThirdParty(p As ProductInfo) As Boolean
        Return Not (p.Name.Contains("Windows Defender", StringComparison.OrdinalIgnoreCase) OrElse
                    p.Name.Contains("Microsoft Defender", StringComparison.OrdinalIgnoreCase) OrElse
                    p.Name.Equals("Windows Firewall", StringComparison.OrdinalIgnoreCase))
    End Function
End Class
