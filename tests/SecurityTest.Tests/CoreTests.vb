Imports Xunit

Public Class CoreTests

    Public Sub New()
        Loc.Greek = False
    End Sub

    <Fact>
    Public Sub SecurityCenter_decodes_product_state()
        Dim ps = SecurityCenter.Parse("[{""displayName"":""A"",""productState"":397568},{""displayName"":""B"",""productState"":266256},{""displayName"":""C"",""productState"":262144}]")
        Assert.True(ps(0).Enabled AndAlso ps(0).UpToDate)
        Assert.True(ps(1).Enabled AndAlso Not ps(1).UpToDate)
        Assert.False(ps(2).Enabled)
        Assert.Null(SecurityCenter.Parse(""))
    End Sub

    <Fact>
    Public Sub Defender_off_is_fine_when_another_antivirus_is_active()
        Dim off = "[{""RealTimeProtectionEnabled"":false,""AntivirusSignatureAge"":30}]"
        Assert.Equal(Outcome.Info, AntivirusChecks.DefenderResults(off, True).Single().Result)
        Assert.Equal(Outcome.Fail, AntivirusChecks.DefenderResults(off, False).Single().Result)
    End Sub

    <Fact>
    Public Sub Firewall_profiles_are_judged_by_state_and_default_action()
        Dim json = "[{""Name"":""Domain"",""Enabled"":""True"",""In"":""Block"",""Out"":""Allow""},{""Name"":""Private"",""Enabled"":""False"",""In"":""Block"",""Out"":""Allow""},{""Name"":""Public"",""Enabled"":""True"",""In"":""Allow"",""Out"":""Allow""}]"
        Dim r = FirewallChecks.ProfileResults(json, False)
        Assert.Equal(Outcome.Pass, r(0).Result)
        Assert.Equal(Outcome.Fail, r(1).Result)
        Assert.Equal(Outcome.Warn, r(2).Result)
        Assert.Equal(Outcome.Info, FirewallChecks.ProfileResults(json, True)(1).Result)
    End Sub

    <Fact>
    Public Sub Score_counts_warnings_as_half_and_ignores_info()
        Dim rs As New List(Of CheckResult) From {
            CheckResult.Make("A", "1", "p1", Outcome.Pass, ""), CheckResult.Make("A", "2", "p2", Outcome.Pass, ""),
            CheckResult.Make("B", "3", "p3", Outcome.Pass, ""), CheckResult.Make("B", "4", "w", Outcome.Warn, ""),
            CheckResult.Make("B", "5", "f", Outcome.Fail, ""), CheckResult.Make("B", "6", "i", Outcome.Info, "")}
        Dim rep = RunReport.Create(rs)
        Assert.Equal(70, rep.Score)
        Assert.Equal(1, rep.ExitCode)
        Assert.Equal(0, RunReport.Create(New List(Of CheckResult)).Score)
    End Sub

    <Fact>
    Public Sub Report_formats_round_trip_and_escape_html()
        Dim rs As New List(Of CheckResult) From {CheckResult.Make("G", "x", "<b>t</b>", Outcome.Warn, "d", "hint")}
        Dim rep = RunReport.Create(rs)
        Assert.Contains("&lt;b&gt;", rep.ToHtml())
        Assert.DoesNotContain("<b>t</b>", rep.ToHtml())
        Dim back = System.Text.Json.JsonSerializer.Deserialize(Of RunReport)(rep.ToJson())
        Assert.Equal(Outcome.Warn, back.Results.Single().Result)
    End Sub

    <Fact>
    Public Sub Updater_picks_the_right_edition_and_compares_versions_numerically()
        Dim rel = "{""tag_name"":""v2.10.0"",""assets"":[{""name"":""SecurityTest.exe"",""browser_download_url"":""https://x/a.exe""},{""name"":""SecurityTest-standalone.exe"",""browser_download_url"":""https://x/b.exe""}]}"
        Assert.Equal("https://x/a.exe", Updater.Pick(rel, New Version(2, 9, 0), False).DownloadUrl)
        Assert.Equal("https://x/b.exe", Updater.Pick(rel, New Version(2, 9, 0), True).DownloadUrl)
        Assert.Null(Updater.Pick(rel, New Version(2, 10, 0), False))
    End Sub

    <Fact>
    Public Sub Ransomware_shield_is_not_judged_when_a_third_party_antivirus_is_active()
        Dim r = ExposureChecks.RansomwareResult(Nothing, "Acme AV")
        Assert.Equal(Outcome.Info, r.Result)
        Assert.Contains("Acme AV", r.Detail)
        Assert.Equal(Outcome.Pass, ExposureChecks.RansomwareResult("[{""CFA"":""Enabled""}]", Nothing).Result)
        Assert.Equal(Outcome.Warn, ExposureChecks.RansomwareResult("[{""CFA"":""Disabled""}]", Nothing).Result)
    End Sub

    <Fact>
    Public Sub Startup_programs_warn_only_when_something_is_unsigned()
        Assert.Equal(Outcome.Warn, ExposureChecks.StartupResult("[{""Name"":""a"",""Sig"":""Valid""},{""Name"":""b"",""Sig"":""NotSigned""}]").Result)
        Assert.Equal(Outcome.Pass, ExposureChecks.StartupResult("[{""Name"":""a"",""Sig"":""Valid""}]").Result)
        Assert.Equal(Outcome.Pass, ExposureChecks.StartupResult("[null]").Result)
    End Sub

    <Fact>
    Public Sub Ignored_results_are_not_scored()
        Dim rs As New List(Of CheckResult) From {
            CheckResult.Make("A", "1", "p", Outcome.Pass, ""), CheckResult.Make("A", "2", "f", Outcome.Fail, "")}
        Dim rep = RunReport.Create(rs, {"2"})
        Assert.Equal(100, rep.Score)
        Assert.Equal(0, rep.ExitCode)
        rep.Rescore(Nothing)
        Assert.Equal(50, rep.Score)
        Assert.Equal(1, rep.ExitCode)
    End Sub

    <Fact>
    Public Sub Changes_since_the_last_run_list_outcome_differences()
        Dim before = RunReport.Create(New List(Of CheckResult) From {CheckResult.Make("A", "1", "w", Outcome.Pass, "")})
        Dim after = RunReport.Create(New List(Of CheckResult) From {CheckResult.Make("A", "1", "w", Outcome.Warn, "")})
        Dim ch = after.ChangesFrom(before)
        Assert.Contains(ch, Function(x) x.Contains("w:"))
        Assert.Empty(after.ChangesFrom(Nothing))
    End Sub

    <Fact>
    Public Sub Settings_fall_back_to_defaults_and_round_trip()
        Assert.Equal("dark", AppSettings.FromJson("not json").Theme)
        Dim st = AppSettings.FromJson("{""Theme"":""light"",""SkipInternet"":true,""Ignored"":[""x""]}")
        Assert.Equal("light", st.Theme)
        Assert.Single(AppSettings.FromJson(st.ToJson()).Ignored)
    End Sub

End Class
