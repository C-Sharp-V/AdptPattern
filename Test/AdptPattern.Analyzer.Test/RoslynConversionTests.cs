namespace CSharpV.Adpt.Pattern.Analyzer.Test;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

[TestFixture]
[Category("Analyzer")]
internal sealed class RoslynConversionTests
{
    private const string MemberElementName = "member";
    private const string NameAttributeName = "name";

    [Test]
    public void TestCopy()
    {
        string[] Expected =
        [
            "buffer is not null",
            "offset >= 0 && count >= 0",
            "offset + count <= buffer.Length",
        ];

        Assert.That(ConvertAll(SampleSource.Method("Copy"), SampleSource.NoReceiver), Is.EqualTo(Expected));
    }

    [Test]
    public void TestKeywordParameter()
        => Assert.That(ConvertAll(SampleSource.Method("Use"), SampleSource.NoReceiver), Is.EqualTo(["@class is not null"]));

    [Test]
    public void TestMultilineDescription()
        => Assert.That(ConvertAll(SampleSource.Method("Write"), SampleSource.NoReceiver), Is.EqualTo(["text is not null"]));

    [Test]
    public void TestUnmatchedDescription()
    {
        IMethodSymbol Method = SampleSource.Method("Read");
        XElement Exception = SampleSource.ExceptionElements(Method).Single();

        bool IsConverted = PatternList.Default.TryConvert(Exception, SampleSource.ParameterPredicate(Method), SampleSource.NoReceiver, out string Pattern, out string Condition);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.False);
        Assert.That(Pattern, Is.EqualTo("""<paramref name="|P1|"/> is not valid."""));
        Assert.That(Condition, Is.Empty);
    }

    [Test]
    public void TestExtensionReceiver()
    {
        IMethodSymbol Method = SampleSource.ExtensionMethod("Repeat", out string Receiver);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Receiver, Is.EqualTo("s"));
        Assert.That(ConvertAll(Method, Receiver), Is.EqualTo(["s is not null"]));
    }

    // The analyzer reads the documentation comment of a symbol, and the core library the documentation file: both must give the same patterns.
    // The text of a description can differ in the whitespace of its line breaks, since the compiler indents the members of the documentation file.
    [TestCase("Copy")]
    [TestCase("Use")]
    [TestCase("Write")]
    [TestCase("Read")]
    public void TestSameAsDocumentationFile(string name)
    {
        IMethodSymbol Method = SampleSource.Method(name);
        string Id = Method.GetDocumentationCommentId() ?? string.Empty;
        XElement FileMember = SampleSource.DocumentationFile().Descendants(MemberElementName).Single(p => p.Attribute(NameAttributeName)?.Value == Id);
        ImmutableArray<XElement> SymbolExceptions = SampleSource.ExceptionElements(Method);
        ImmutableArray<XElement> FileExceptions = [.. FileMember.Elements(SampleSource.ExceptionElementName)];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(SymbolExceptions, Is.Not.Empty);
        Assert.That(SymbolExceptions.Select(p => ToPattern(Method, p)), Is.EqualTo(FileExceptions.Select(p => ToPattern(Method, p))));
    }

    [Test]
    public void TestLineBreakIndentationDiffers()
    {
        IMethodSymbol Method = SampleSource.Method("Write");
        string Id = Method.GetDocumentationCommentId() ?? string.Empty;
        XElement FileMember = SampleSource.DocumentationFile().Descendants(MemberElementName).Single(p => p.Attribute(NameAttributeName)?.Value == Id);
        string SymbolContent = ReadContent(SampleSource.ExceptionElements(Method).Single());
        string FileContent = ReadContent(FileMember.Elements(SampleSource.ExceptionElementName).Single());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(SymbolContent, Is.Not.EqualTo(FileContent));
        Assert.That(ToPattern(Method, SampleSource.ExceptionElements(Method).Single()), Is.EqualTo("""<paramref name="|P1|"/> is null."""));
    }

    private static List<string> ConvertAll(IMethodSymbol method, string receiver)
    {
        List<string> ConditionList = [];

        foreach (XElement Exception in SampleSource.ExceptionElements(method))
            if (PatternList.Default.TryConvert(Exception, SampleSource.ParameterPredicate(method), receiver, out _, out string Condition))
                ConditionList.Add(Condition);

        return ConditionList;
    }

    private static string ToPattern(IMethodSymbol method, XElement exception)
    {
        _ = PatternList.Default.TryConvert(exception, SampleSource.ParameterPredicate(method), SampleSource.NoReceiver, out string Pattern, out _);
        return Pattern;
    }

    // As the core library reads an exception description.
    private static string ReadContent(XElement element)
        => string.Concat(element.Nodes().Select(p => p.ToString(SaveOptions.DisableFormatting))).Trim();
}
