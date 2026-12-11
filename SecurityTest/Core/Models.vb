Imports System.Globalization
Imports System.Text.Json.Serialization

''' <summary>How one check ended.</summary>
Public Enum Outcome
    Pass       ' protection works
    Fail       ' protection missing or not reacting
    Warn       ' partly protected / worth a look
    Info       ' just information, not scored
    Unknown    ' could not be decided
End Enum

Public NotInheritable Class CheckResult
    Public Property Group As String = ""
    Public Property Id As String = ""
    Public Property Title As String = ""
    <JsonConverter(GetType(JsonStringEnumConverter(Of Outcome)))>
    Public Property Result As Outcome
    Public Property Detail As String = ""
    Public Property Hint As String = ""
    Public Property Seconds As Double?
    ' The user marked this result as expected: it is shown but not scored.
    Public Property Ignored As Boolean
    ' What the Fix button opens (a Windows settings page); not stored in reports.
    <JsonIgnore>
    Public Property Fix As String = ""

    Public Shared Function Make(group As String, id As String, title As String, result As Outcome,
                                detail As String, Optional hint As String = "",
                                Optional seconds As Double? = Nothing) As CheckResult
        Return New CheckResult With {.Group = group, .Id = id, .Title = title, .Result = result,
                                     .Detail = detail, .Hint = hint, .Seconds = seconds}
    End Function
End Class

''' <summary>English / Greek texts. The language follows Windows, or --lang el|en.</summary>
Public Module Loc
    Public Property Greek As Boolean = (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "el")

    Public Function T(en As String, el As String) As String
        Return If(Greek, el, en)
    End Function
End Module
