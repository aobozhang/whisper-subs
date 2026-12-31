using System.Collections.Generic;
using System.Linq;
using WhisperSubs.Configuration;
using WhisperSubs.Controller;
using WhisperSubs.Controller.Workers;
using WhisperSubs.Providers;
using WhisperSubs.Setup;
using Xunit;

namespace WhisperSubs.Tests;

/// <summary>
/// Worker-only translation targets (e.g. Chinese) on OpenAI-dialect workers: the fork's
/// whisper-server accepts a target_language form field and translates return text into that language.
/// </summary>
public class WorkerOnlyTargetTests
{
    [Fact]
    public void ForRow_OpenAiDialect_KeepsWorkerOnlyTarget_StillDropsCanaryOnlyTargets()
    {
        var row = new WhisperWorker { TranslateTargets = new List<string> { "en", "ZH", "nl", "ja" }, Dialect = "openai" };
        Assert.True(WorkerTargets.ForRow(row).SetEquals(new[] { "en", "zh" }));
    }

    [Fact]
    public void Validate_OpenAiRowWithChinese_IsOk_AndCanaryOnlyTargetStillRejected()
    {
        var ok = new WhisperWorker { ApiUrl = "http://worker.example:9010", Dialect = "openai", TranslateTargets = new List<string> { "en", "zh" } };
        Assert.True(WorkerConfigValidation.Validate(ok).Ok);
        var nl = new WhisperWorker { ApiUrl = "http://worker.example:9010", Dialect = "openai", TranslateTargets = new List<string> { "en", "nl" } };
        Assert.False(WorkerConfigValidation.Validate(nl).Ok);
    }

    [Fact]
    public void OpenAiDialect_WorkerTarget_SendsTargetLanguageToTranscriptionsRoute()
    {
        var (path, fields) = RemoteWhisperProvider.BuildTranscriptionRequest("openai", "m", "srt", "en", translate: true, "zh");
        Assert.Equal("/v1/audio/transcriptions", path);
        Assert.Equal(new[] { "model=m", "response_format=srt", "language=en", "target_language=zh" },
            fields.Select(f => $"{f.Name}={f.Value}").ToArray());
    }

    [Fact]
    public void OpenAiDialect_EnglishTranslation_StillUsesTranslationsRoute()
    {
        var (path, fields) = RemoteWhisperProvider.BuildTranscriptionRequest("openai", "m", "srt", "es", translate: true, null);
        Assert.Equal("/v1/audio/translations", path);
        Assert.Equal(new[] { "model=m", "response_format=srt" }, fields.Select(f => $"{f.Name}={f.Value}").ToArray());
    }

    [Fact]
    public void TranslationRoute_WorkerOnlyTarget_IsWorkerTarget_AndNeedsAWorker()
    {
        var routed = TranslationRoute.Decide("en", "zh", canaryAvailable: true);
        Assert.Equal(TranslationEngine.WorkerTarget, routed.Engine);

        var missing = TranslationRoute.Decide("en", "zh", canaryAvailable: false);
        Assert.Equal(TranslationEngine.EngineMissing, missing.Engine);
        Assert.Contains("worker row", missing.Reason);
    }

    [Theory]
    [InlineData("fr")]
    [InlineData("ja")]
    [InlineData("auto")]
    [InlineData("")]
    public void TranslationRoute_WorkerOnlyTarget_AcceptsAnySourceLanguage(string source)
    {
        var routed = TranslationRoute.Decide(source, "zh", canaryAvailable: true);
        Assert.Equal(TranslationEngine.WorkerTarget, routed.Engine);
    }

    [Fact]
    public void Plan_WorkerOnlyTarget_LeavesOutcomeToTheRun()
    {
        var plan = Assert.Single(SubtitleManager.PlanTranslationTargets(
            new[] { "zh" }, new HashSet<string> { "en" }, "en", _ => true, _ => false, _ => false, force: false));
        Assert.Null(plan.SkipReason);
        Assert.Equal(TranslationEngine.WorkerTarget, plan.Route.Engine);
        Assert.Null(SubtitleManager.PlannedOutcome(plan));

        var fromJapanese = Assert.Single(SubtitleManager.PlanTranslationTargets(
            new[] { "zh" }, new HashSet<string> { "ja" }, "ja", _ => true, _ => false, _ => false, force: false));
        Assert.Null(fromJapanese.SkipReason);
        Assert.Equal(TranslationEngine.WorkerTarget, fromJapanese.Route.Engine);
    }

    [Fact]
    public void NormalizeTranslationTarget_AcceptsWorkerOnlyTarget()
        => Assert.Equal("zh", RequestValidation.NormalizeTranslationTarget(" ZH "));

    [Fact]
    public void RequestableTargets_IncludeWorkerOnlyTarget()
        => Assert.Contains(CanaryCatalog.RequestableTargets, t => t.Code == "zh");

    [Fact]
    public void ConfigPage_Validator_AllowsWorkerOnlyTargetOnOpenAiRow()
    {
        var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "WhisperSubs.csproj"))) dir = dir.Parent;
        var html = System.IO.File.ReadAllText(System.IO.Path.Combine(dir!.FullName, "Web", "configPage.html"));
        var start = html.IndexOf("validateWorkerTargets: function", System.StringComparison.Ordinal);
        Assert.True(start >= 0);
        var block = html.Substring(start, html.IndexOf("collectWorkers:", start, System.StringComparison.Ordinal) - start);
        Assert.Contains("var workerOnly = ['zh'];", block);
        Assert.Contains("c !== 'en' && workerOnly.indexOf(c) < 0", block);
    }
}
