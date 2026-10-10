// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.Angels.Editor;
using Geurts.GameForge.Angels.Tests;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Angels.Tests
{
/// <summary>Regression checks of the remaining Angels compliance gaps, using production methods and retained regression-fixture cleanup.</summary>
public sealed class AngelsRemainingComplianceTests
{
    private AngelsAutoSortTests _fixture;
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static Type Owner(string name) => typeof(AngelsAutoSort).Assembly.GetType("Geurts.GameForge.Angels.Editor." + name, true);
    private static object Invoke(Type type, object target, string method, params object[] args)
    {
        var selected = type.GetMethods(All).Single(m => m.Name == method && m.GetParameters().Length == args.Length);
        try { return selected.Invoke(target, args); } catch (TargetInvocationException error) { throw error.InnerException; }
    }
    private object Fixture(string method, params object[] args) => Invoke(typeof(AngelsAutoSortTests), _fixture, method, args);
    private string Source => (string)typeof(AngelsAutoSortTests).GetField("_source", All).GetValue(_fixture);
    private string CachePath => (string)typeof(AngelsAutoSortTests).GetField("_cachePath", All).GetValue(_fixture);
    private static object Field(object obj, string name) => obj.GetType().GetField(name, All).GetValue(obj);
    private static void Field(object obj, string name, object value) => obj.GetType().GetField(name, All).SetValue(obj, value);
    private AngelsRenameRules Rules => (AngelsRenameRules)Fixture("CodexRules");
    /// <summary>Retains the disposable project's state before each diagnostic.</summary>
    [SetUp] public void Setup() { _fixture = new AngelsAutoSortTests(); _fixture.Setup(); }
    /// <summary>Clears owned requests and restores all fixture settings, scenes, context and asset identities.</summary>
    [TearDown] public void Cleanup() { _fixture.Cleanup(); }
    [Serializable] private sealed class ReplyBody
    { public string Decision = "rename", Type, Category, Description, Reason; }
    private static object Reply(string type, string category, string description, string reason)
    {
        var response = Activator.CreateInstance(Owner("AngelsCodexReply"), true);
        Field(response, "Json", JsonUtility.ToJson(new ReplyBody { Type = type, Category = category, Description = description, Reason = reason }));
        return response;
    }
    private void SaveEvidence(object evidence)
    {
        var cacheType = typeof(AngelsAutoSort).GetNestedType("Cache", BindingFlags.NonPublic);
        object cache = JsonUtility.FromJson(File.ReadAllText(CachePath), cacheType);
        var array = Array.CreateInstance(evidence.GetType(), 1); array.SetValue(evidence, 0);
        Field(cache, "CodexNames", array); File.WriteAllText(CachePath, JsonUtility.ToJson(cache));
    }
    private IDisposable Reload() => (IDisposable)Invoke(typeof(AngelsAutoSort), null, "Attach", BrickHost.Current.Settings);

    /// <summary>Checks whether a valid long numbered suggestion remains valid when its saved history is restored.</summary>
    [Test] public void LongNumberedNameRemainsReloadable()
    {
        Fixture("EnableCodex"); string path = (string)Fixture("Icon", null, "numbered probe"); var rules = Rules;
        var input = Invoke(typeof(AngelsCodexNaming), null, "Prepare", path, rules);
        string category = "C" + new string('a', 39), description = "D" + new string('a', 79);
        var proof = Invoke(typeof(AngelsCodexNaming), null, "Complete", input, Reply("TEX", category, description, "Observed image"), rules);
        string stem = (string)Field(proof, "Name");
        string[] reserved = new[] { Source + "/" + stem + ".png" }.Concat(Enumerable.Range(0, 1000).Select(n => Source + "/" + stem + "_" + n + ".png")).ToArray();
        Invoke(Owner("AngelsNamingDestination"), null, "Allocate", path, Source, proof, reserved);
        Assert.That(((string)Field(proof, "Name")).Length, Is.EqualTo(130));
        Invoke(Owner("AngelsAssetNames"), null, "ValidateCodexName", path, rules, Field(proof, "Name"));
        SaveEvidence(proof);
        using (Reload())
        {
            var state = AngelsAutoRename.Inspect(); Assert.That(state.Paused, Is.False); Assert.That(state.Detail, Does.Not.Contain("history is malformed"));
            TestContext.WriteLine("Valid numbered name remains supported on reload: " + state.Detail);
        }
    }
    /// <summary>Checks whether appending genuine audio coverage exceeds the saved-reason bound despite a valid model response.</summary>
    [Test] public void AudioCoverageRemainsSeparateAndReloadable()
    {
        Fixture("EnableCodex"); var rules = Rules;
        byte[] wav = (byte[])Invoke(Owner("AngelsAudioSamples"), null, "Wave", new short[24000], 1);
        string path = Source + "/audio probe.wav"; File.WriteAllBytes(path, wav); AssetDatabase.ImportAsset(path); Fixture("Track", path);
        var clip = AudioClip.Create("coverage probe", 24000, 1, 24000, false);
        try
        {
            var packet = Invoke(Owner("AngelsAudioSamples"), null, "Encode", clip, CancellationToken.None);
            var input = Invoke(typeof(AngelsCodexNaming), null, "Prepare", path, rules);
            Field(Field(input, "Evidence"), "AudioCoverage", Field(packet, "Coverage"));
            var proof = Invoke(typeof(AngelsCodexNaming), null, "Complete", input, Reply("SND", "Environment", "MetallicImpact", new string('R', 240)), rules);
            int length = ((string)Field(proof, "Reason")).Length; Assert.That(length, Is.EqualTo(240)); Assert.That(Field(proof, "AudioCoverage"), Is.EqualTo(Field(packet, "Coverage"))); SaveEvidence(proof);
            using (Reload()) { Assert.That(AngelsAutoRename.Inspect().Paused, Is.False); TestContext.WriteLine("Bounded response retained " + length + " characters after coverage; reload: " + AngelsAutoRename.Inspect().Detail); }
        }
        finally { Object.DestroyImmediate(clip); }
    }
    /// <summary>Measures spurious audible energy introduced while downsampling a high-frequency source recording.</summary>
    [Test] public void DownsamplingSuppressesAn18KhzAlias()
    {
        var clip = AudioClip.Create("alias probe", 48000, 1, 48000, false);
        try
        {
            var input = new float[48000]; for (int n = 0; n < input.Length; n++) input[n] = (float)(.5 * Math.Sin(2 * Math.PI * 18000 * n / 48000));
            clip.SetData(input, 0); var packet = Invoke(Owner("AngelsAudioSamples"), null, "Encode", clip, CancellationToken.None);
            var wav = (byte[])Field(packet, "Wav"); double re = 0, im = 0; int frames = (wav.Length - 44) / 2;
            for (int n = 0; n < frames; n++) { double sample = BitConverter.ToInt16(wav, 44 + n * 2) / 32767d, angle = 2 * Math.PI * 6000 * n / 24000; re += sample * Math.Cos(angle); im += sample * Math.Sin(angle); }
            double amplitude = 2 * Math.Sqrt(re * re + im * im) / frames;
            Assert.That(amplitude, Is.LessThan(.01)); TestContext.WriteLine("48 kHz / 18 kHz source becomes a 24 kHz WAV with 6 kHz amplitude " + amplitude.ToString("F4"));
        }
        finally { Object.DestroyImmediate(clip); }
    }
    private void PrimaryScope() { Fixture("UsePrimaryScope"); Fixture("IgnoreOutsideTestScope"); }
    private string Material(string name) => (string)Fixture("Material", null, name);
    private static void SaveIgnoreIds(string[] ids) => Invoke(typeof(AngelsAutoSort), null, "SaveIgnores", (object)ids);
    private static string[] IgnoreIds() => AngelsAssetBatch.InspectIgnoredAssetGuids();
    private static IEnumerator Finish()
    {
        double limit = EditorApplication.timeSinceStartup + 30;
        while (AngelsAssetBatch.Running && EditorApplication.timeSinceStartup < limit) { Invoke(typeof(AngelsAssetBatch), null, "Tick"); yield return null; }
        Assert.That(AngelsAssetBatch.Running, Is.False);
    }
    /// <summary>Checks whether the source-only ignore guard admits a move into an explicitly ignored destination folder.</summary>
    /// <returns>Editor frames until the isolated reorganisation completes.</returns>
    [UnityTest] public IEnumerator ReorganisationRejectsAnIgnoredDestination()
    {
        PrimaryScope(); string path = Material("raw destination probe"), guid = AssetDatabase.AssetPathToGUID(path);
        SaveIgnoreIds(IgnoreIds().Concat(new[] { AssetDatabase.AssetPathToGUID("Assets/_Project/Materials") }).ToArray());
        Assert.That(AngelsAssetBatch.ReorganiseCurrent(true), Is.True); yield return Finish();
        string destination = AssetDatabase.GUIDToAssetPath(guid);
        Assert.That(destination, Is.EqualTo(path));
        Assert.That(AngelsAssetBatch.InspectReorganising().Failed, Is.EqualTo(1));
        TestContext.WriteLine("Ignored destination retained its original source: " + destination);
    }
    /// <summary>Checks cancellation of one asset entering an ignored folder without reusing its completed result for the next asset.</summary>
    /// <returns>Editor frames until both owned requests have been observed and the batch completes.</returns>
    [UnityTest] public IEnumerator MovingActiveAssetIntoIgnoreRetiresItsReplyAndContinues()
    {
        PrimaryScope(); string first = Material("A first"), second = Material("B second");
        AssetDatabase.CreateFolder(Source, "Ignored"); SaveIgnoreIds(IgnoreIds().Concat(new[] { AssetDatabase.AssetPathToGUID(Source + "/Ignored") }).ToArray());
        Type replyType = Owner("AngelsCodexReply"), completionType = typeof(TaskCompletionSource<>).MakeGenericType(replyType);
        object completion = Activator.CreateInstance(completionType), task = completionType.GetProperty("Task").GetValue(completion);
        
        int calls = 0;
        AngelsCodexNaming.TransportForTests = (input, cancellation) => { calls++; return calls == 1 ? (Task<AngelsCodexReply>)task : Task.FromResult((AngelsCodexReply)Reply("MAT", "Environment", "ObservedMaterial", "Estimated next material")); };
        Assert.That(AngelsAssetBatch.RenameCurrent(Rules, true), Is.True); Invoke(typeof(AngelsAssetBatch), null, "Tick");
        object activeInput = typeof(AngelsAssetBatch).GetField("_input", All).GetValue(null);
        var activeTask = (Task)typeof(AngelsAssetBatch).GetField("_task", All).GetValue(null);
        object validReply = Reply("MAT", "Environment", "ObservedMaterial", "Estimated material");
        object validProof = Invoke(typeof(AngelsCodexNaming), null, "Complete", activeInput, validReply, Rules);
        Assert.That(Field(validProof, "Name"), Is.EqualTo("MAT_Environment_ObservedMaterial"));
        Assert.That(AssetDatabase.MoveAsset(first, Source + "/Ignored/" + Path.GetFileName(first)), Is.Empty);
        EditorApplication.update -= (EditorApplication.CallbackFunction)Delegate.CreateDelegate(typeof(EditorApplication.CallbackFunction), typeof(AngelsAssetBatch).GetMethod("Tick", All));
        completionType.GetMethod("SetResult").Invoke(completion, new[] { validReply });
        double replyLimit = EditorApplication.timeSinceStartup + 30;
        while (!activeTask.IsCompleted && EditorApplication.timeSinceStartup < replyLimit) yield return null;
        Assert.That(activeTask.IsCompleted, Is.True);
        Invoke(typeof(AngelsAssetBatch), null, "Tick");
        Assert.That(AngelsAssetBatch.InspectRenaming().Completed, Is.EqualTo(1));
        Assert.That(typeof(AngelsAssetBatch).GetField("_input", All).GetValue(null), Is.Null);
        Assert.That(typeof(AngelsAssetBatch).GetField("_task", All).GetValue(null), Is.Null);
        yield return Finish(); var state = AngelsAssetBatch.InspectRenaming();
        Assert.That(state.Completed, Is.EqualTo(2)); Assert.That(state.Failed, Is.Zero); Assert.That(calls, Is.EqualTo(2)); Assert.That(File.Exists(Source + "/MAT_Environment_ObservedMaterial.mat"), Is.True);
        TestContext.WriteLine("After the active file entered an ignored folder, the next file completed with its own request: " + state.Detail);
    }
    /// <summary>Checks whether a paused automatic import reports its remaining percentage or an earlier completed scan.</summary>
    /// <returns>Editor frames until the initial isolated scan completes.</returns>
    [UnityTest] public IEnumerator PausedImportDisplaysItsOwnPendingProgress()
    {
        PrimaryScope(); Material("prior scan probe"); Assert.That(AngelsAssetBatch.ReorganiseCurrent(true), Is.True); yield return Finish();
        Assert.That(AngelsAssetBatch.InspectReorganising().Percentage, Is.EqualTo(100));
        Fixture("Enable", true); Material("pending import probe"); AssetDatabase.CreateFolder(Source, "NewIgnore");
        SaveIgnoreIds(IgnoreIds().Concat(new[] { AssetDatabase.AssetPathToGUID(Source + "/NewIgnore") }).ToArray());
        var policy = AngelsAutoSort.Inspect(); Assert.That(policy.Paused, Is.True); Assert.That(policy.Pending, Is.GreaterThan(0));
        var progress = AngelsAssetBatch.InspectReorganising(); Assert.That(progress.Percentage, Is.LessThan(100)); Assert.That(progress.Pending, Is.EqualTo(policy.Pending)); Assert.That(progress.Paused, Is.True); Assert.That(progress.Running, Is.False);
        TestContext.WriteLine("Paused import with " + policy.Pending + " pending displays " + progress.Percentage + "% and current detail: " + progress.Detail);
    }
}
}
