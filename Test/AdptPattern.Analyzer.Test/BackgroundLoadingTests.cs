namespace CSharpV.Adpt.Pattern.Analyzer.Test;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

[TestFixture]
[Category("Analyzer")]
internal sealed class BackgroundLoadingTests
{
    // A pattern file as the analyzer would read it from the additional files of a project, with the quotes of the pattern escaped for JSON.
    private const string Version = "1.0";
    private const string Pattern = """<paramref name=\"|P1|\"/> is not valid.""";
    private const string Condition = "|P1|.IsValid";
    private const string Json = $$"""{"FormatVersion":"{{Version}}","Patterns":[{"Pattern":"{{Pattern}}","Condition":"{{Condition}}"}]}""";

    [Test]
    public async Task TestLoadOnThread()
    {
        List<string> ProblemList = [];
        IMethodSymbol Method = SampleSource.Method("Read");

        PatternFile File = await Task.Run(LoadAdditionalFileAsync).ConfigureAwait(false);
        bool IsCreated = PatternList.TryCreate(File, ProblemList.Add, out PatternList List);
        bool IsConverted = List.TryConvert(SampleSource.ExceptionElements(Method).Single(), SampleSource.ParameterPredicate(Method), SampleSource.NoReceiver, out _, out string Result);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsCreated, Is.True);
        Assert.That(ProblemList, Is.Empty);
        Assert.That(IsConverted, Is.True);
        Assert.That(Result, Is.EqualTo("text.IsValid"));
    }

    [Test]
    public async Task TestLoadDefaultOnThread()
    {
        PatternFile File = await Task.Run(() => PatternFile.LoadDefaultAsync()).ConfigureAwait(false);

        Assert.That(File.Patterns, Has.Length.EqualTo(PatternList.Default.Count));
    }

    [Test]
    public async Task TestDefaultFromSeveralThreads()
    {
        const int ThreadCount = 8;

        PatternList[] ResultList = await Task.WhenAll(Enumerable.Range(0, ThreadCount).Select(i => Task.Run(() => PatternList.Default))).ConfigureAwait(false);

        Assert.That(ResultList, Is.All.SameAs(PatternList.Default));
    }

    private static async Task<PatternFile> LoadAdditionalFileAsync()
    {
        using MemoryStream Stream = new(Encoding.UTF8.GetBytes(Json));
        return await PatternFile.LoadAsync(Stream).ConfigureAwait(false);
    }
}
