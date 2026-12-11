Imports System.Diagnostics

''' <summary>Opens a Windows settings page for the Fix buttons.</summary>
Public NotInheritable Class Launcher
    Private Sub New()
    End Sub

    ''' <summary>Fix target for a result id (a windowsdefender: / ms-settings: link or a small system tool). Empty = no fix page.</summary>
    Public Shared Function FixFor(id As String) As String
        Select Case True
            Case id = "defender-rt" OrElse id = "defender-tamper" : Return "windowsdefender://threatsettings"
            Case id = "av-products" OrElse id.StartsWith("defender") OrElse id.StartsWith("eicar") : Return "windowsdefender://threat"
            Case id = "ransomware" : Return "windowsdefender://RansomwareProtection"
            Case id.StartsWith("fw-") : Return "windowsdefender://network"
            Case id = "smartscreen" : Return "windowsdefender://appbrowser"
            Case id = "uac" : Return "UserAccountControlSettings.exe"
            Case id = "reboot" : Return "ms-settings:windowsupdate"
            Case id = "bitlocker" : Return "ms-settings:deviceencryption"
            Case id = "rdp" : Return "ms-settings:remotedesktop"
            Case id = "startup" : Return "ms-settings:startupapps"
            Case id = "smb1" : Return "optionalfeatures.exe"
            Case Else : Return ""
        End Select
    End Function

    Public Shared Sub Open(target As String)
        If String.IsNullOrWhiteSpace(target) Then Return
        Try
            Process.Start(New ProcessStartInfo(target) With {.UseShellExecute = True})
        Catch ex As ComponentModel.Win32Exception
            ' The page does not exist on this Windows edition.
        End Try
    End Sub
End Class
