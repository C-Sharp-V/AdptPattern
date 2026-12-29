namespace CSharpV.Adpt.Pattern.Analyzer.Test;

using System;
using System.Globalization;
using NUnit.Framework;

// Shows in the log of a build whether the tests started and ended, to diagnose a run that hangs.
[SetUpFixture]
internal sealed class TestRunMessages
{
    [OneTimeSetUp]
    public void ReportStart()
        => Report("started");

    [OneTimeTearDown]
    public void ReportEnd()
        => Report("ended");

    // Unlike TestContext.Progress, the error output is shown by dotnet test as soon as it is written.
    private static void Report(string state)
        => Console.Error.WriteLine($"{DateTime.UtcNow.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)} Analyzer tests {state}.");
}
