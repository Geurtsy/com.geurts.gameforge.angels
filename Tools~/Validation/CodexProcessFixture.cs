// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

/// <summary>Disposable executable for opt-in release tests of actual child cancellation, output draining and timeout; makes no account requests.</summary>
internal static class CodexProcessFixture
{
    /// <summary>Signals only the explicitly selected fixture readiness file, fills both redirected streams, then waits for owned termination.</summary>
    /// <returns>Zero if termination is not required.</returns>
    private static int Main()
    {
        string readiness = Environment.GetEnvironmentVariable("GGF_CODEX_PROCESS_READY");
        if (string.IsNullOrEmpty(readiness)) return 2;
        Console.In.ReadToEnd();
        File.WriteAllText(readiness + ".tmp", Process.GetCurrentProcess().Id.ToString());
        File.Move(readiness + ".tmp", readiness);
        Console.Out.Write(new string('O', 20000)); Console.Out.Flush();
        Console.Error.Write(new string('E', 20000)); Console.Error.Flush();
        Thread.Sleep(Timeout.Infinite);
        return 0;
    }
}
