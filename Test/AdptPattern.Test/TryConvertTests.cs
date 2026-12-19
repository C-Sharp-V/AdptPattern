namespace CSharpV.Adpt.Pattern.Test;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Xml.Linq;
using NUnit.Framework;

[TestFixture]
internal sealed class TryConvertTests
{
    private static readonly ImmutableArray<string> CopyParameterList = ["buffer", "offset", "count"];

    private static readonly object[] KnownPatternCaseList =
    [
        new object[]
        {
            """<paramref name="buffer" /> is null.""",
            "buffer is not null",
        },
        new object[]
        {
            """<paramref name="offset" /> is null.""",
            "offset is not null",
        },
        new object[]
        {
            """<paramref name="offset" /> was outside the bounds of <paramref name="buffer" />, or <paramref name="count" /> was negative, or the range specified by the combination of <paramref name="offset" /> and <paramref name="count" /> exceed the length of <paramref name="buffer" />.""",
            "offset >= 0 && count >= 0 && offset + count <= buffer.Length",
        },
        new object[]
        {
            """<paramref name="offset" /> is outside the bounds of <paramref name="buffer" />. -or- <paramref name="count" /> is negative. -or- The range specified by the combination of <paramref name="offset" /> and <paramref name="count" /> exceeds the length of <paramref name="buffer" />.""",
            "offset >= 0 && count >= 0 && offset + count <= buffer.Length",
        },
        new object[]
        {
            """The sum of <paramref name="offset" /> and <paramref name="count" /> is larger than the <paramref name="buffer" /> length.""",
            "offset + count <= buffer.Length",
        },
        new object[]
        {
            """<paramref name="offset" /> or <paramref name="count" /> is negative.""",
            "offset >= 0 && count >= 0",
        },
        new object[]
        {
            """<paramref name="buffer" /> is negative or zero.""",
            "buffer > 0",
        },
        new object[]
        {
            """<paramref name="offset" /> is negative, or is greater than the length of <paramref name="buffer" />.""",
            "offset >= 0 && offset <= buffer.Length",
        },
    ];

    private static readonly string[] KeywordList =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum",
        "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto",
        "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace",
        "new", "null", "object", "operator", "out", "override", "params", "private", "protected", "public",
        "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string",
        "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked",
        "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
    ];

    [TestCaseSource(nameof(KnownPatternCaseList))]
    public void TestKnownPattern(string description, string condition)
        => Assert.That(SampleConversion.Convert(SamplePatterns.Known, description, CopyParameterList), Is.EqualTo(condition));

    [TestCase("buffer")]
    [TestCase("offset")]
    [TestCase("count")]
    public void TestNullCheckOnAnyParameter(string name)
    {
        string Description = $"""<paramref name="{name}" /> is null.""";

        Assert.That(SampleConversion.Convert(SamplePatterns.Known, Description, CopyParameterList), Is.EqualTo($"{name} is not null"));
    }

    [Test]
    public void TestSameSentenceOnDifferentParametersIsOnePattern()
    {
        const string BufferDescription = """<paramref name="buffer" /> is null.""";
        const string CountDescription = """<paramref name="count" /> is null.""";
        const string Pattern = """<paramref name="|P1|"/> is null.""";

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(SampleConversion.ToPattern(BufferDescription, CopyParameterList), Is.EqualTo(Pattern));
        Assert.That(SampleConversion.ToPattern(CountDescription, CopyParameterList), Is.EqualTo(Pattern));
    }

    [Test]
    public void TestParametersNumberedInOrderOfFirstAppearance()
    {
        const string Description = """<paramref name="count" /> exceeds <paramref name="offset" /> and <paramref name="count" />.""";
        const string Pattern = """<paramref name="|P1|"/> exceeds <paramref name="|P2|"/> and <paramref name="|P1|"/>.""";

        Assert.That(SampleConversion.ToPattern(Description, CopyParameterList), Is.EqualTo(Pattern));
    }

    [TestCase("""<paramref name="other" /> or <paramref name="text" /> is negative.""",
              """<paramref name="other" /> or <paramref name="|P1|"/> is negative.""")]
    [TestCase("""<paramref name="" /> or <paramref name="text" /> is negative.""",
              """<paramref name="" /> or <paramref name="|P1|"/> is negative.""")]
    public void TestUnknownNameNotNumberedInPattern(string description, string pattern)
        => Assert.That(SampleConversion.ToPattern(description, "text"), Is.EqualTo(pattern));

    [TestCase("""<paramref name="text"/> is null.""")]
    [TestCase("""<paramref name="text"   /> is null.""")]
    [TestCase("""<paramref name="text" /> is <see langword="null" />.""")]
    [TestCase("""<paramref name="text" /> is <see langword="null"/>.""")]
    [TestCase("""<paramref name="text" /> is <see langword="null"   />.""")]
    [TestCase("""  <paramref name="text" />   is    null.  """)]
    [TestCase("""
        <paramref name="text" />
            is null.
        """)]
    public void TestNormalizedPattern(string description)
        => Assert.That(SampleConversion.ConvertText(SamplePatterns.Known, description), Is.EqualTo(SampleConversion.NullCondition));

    [TestCase("""<paramref name="other" /> is null.""")]
    [TestCase("""<paramref name="text">text</paramref> is null.""")]
    [TestCase("""<paramref name="text" /> is <see langword="void" />.""")]
    [TestCase("""<paramref name="text" /> is Null.""")]
    public void TestUnmatchedPattern(string description)
    {
        bool IsConverted = SamplePatterns.Known.TryConvert(description, IsText, SampleConversion.NoReceiver, out _, out string Condition);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.False);
        Assert.That(Condition, Is.Empty);
    }

    [Test]
    public void TestPatternSetWhenUnmatched()
    {
        const string Description = """<paramref name="text" /> is   wrong.""";
        const string Pattern = """<paramref name="|P1|"/> is wrong.""";

        bool IsConverted = SamplePatterns.Known.TryConvert(Description, IsText, SampleConversion.NoReceiver, out string Result, out _);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.False);
        Assert.That(Result, Is.EqualTo(Pattern));
    }

    [Test]
    public void TestPatternSetWhenMatched()
    {
        const string Pattern = """<paramref name="|P1|"/> is null.""";

        bool IsConverted = SamplePatterns.Known.TryConvert(SampleConversion.NullDescription, IsText, SampleConversion.NoReceiver, out string Result, out _);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.True);
        Assert.That(Result, Is.EqualTo(Pattern));
    }

    // Placeholders are written as text, since a <paramref> element is written back with a space before "/>" and would never match.
    [Test]
    public void TestUnassignedPlaceholderNotConsidered()
    {
        const string NoParameterPattern = "|P1| is wrong.";
        const string OneParameterPattern = """<paramref name="|P1|"/> or |P2| is wrong.""";
        const string OneParameterDescription = """<paramref name="text" /> or |P2| is wrong.""";
        const string ControlPattern = "The text is wrong.";

        PatternList Patterns = SamplePatterns.Create(SamplePatterns.File(SamplePatterns.Entry(NoParameterPattern, "false"),
                                                                         SamplePatterns.Entry(OneParameterPattern, "false"),
                                                                         SamplePatterns.Entry(ControlPattern, "true")));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(SampleConversion.ConvertText(Patterns, NoParameterPattern), Is.EqualTo(SampleConversion.NoMatch));
        Assert.That(SampleConversion.ConvertText(Patterns, OneParameterDescription), Is.EqualTo(SampleConversion.NoMatch));
        Assert.That(SampleConversion.ConvertText(Patterns, ControlPattern), Is.EqualTo("true"));
    }

    [TestCaseSource(nameof(KeywordList))]
    public void TestKeywordParameter(string name)
        => Assert.That(SampleConversion.Convert(SamplePatterns.Known, $"""<paramref name="{name}" /> is null.""", name), Is.EqualTo($"@{name} is not null"));

    [TestCase("var")]
    [TestCase("value")]
    [TestCase("nameof")]
    public void TestContextualKeywordParameter(string name)
        => Assert.That(SampleConversion.Convert(SamplePatterns.Known, $"""<paramref name="{name}" /> is null.""", name), Is.EqualTo($"{name} is not null"));

    [Test]
    public void TestLangwordReplacedInPattern()
    {
        const string Description = """<paramref name="text" /> is <see langword="true" />, <see langword="false" /> or <see langword="null" />.""";
        const string Pattern = """<paramref name="|P1|"/> is true, false or null.""";

        Assert.That(SampleConversion.ToPattern(Description, "text"), Is.EqualTo(Pattern));
    }

    [TestCase("""<paramref name="text" /> is <see langword="void" />.""",
              """<paramref name="|P1|"/> is <see langword="void" />.""")]
    [TestCase("""<paramref name="text" /> is <see langword="" />.""",
              """<paramref name="|P1|"/> is <see langword="" />.""")]
    public void TestUnsupportedLangwordNotReplacedInPattern(string description, string pattern)
        => Assert.That(SampleConversion.ToPattern(description, "text"), Is.EqualTo(pattern));

    [Test]
    public void TestAllOccurrencesReplacedInPattern()
    {
        const string Description = """<paramref name="text" /> and <paramref name="text" /> are <see langword="null" /> or <see langword="null" />.""";
        const string Pattern = """<paramref name="|P1|"/> and <paramref name="|P1|"/> are null or null.""";

        Assert.That(SampleConversion.ToPattern(Description, "text"), Is.EqualTo(Pattern));
    }

    [Test]
    public void TestOnlyOccurrencesReplacedInPattern()
    {
        const string Description = """<notparamref name="text" /> and <paramref name="text" /> are <notsee langword="null" /> or <see langword="null" />.""";
        const string Pattern = """<notparamref name="text" /> and <paramref name="|P1|"/> are <notsee langword="null" /> or null.""";

        Assert.That(SampleConversion.ToPattern(Description, "text"), Is.EqualTo(Pattern));
    }

    [Test]
    public void TestNonEmptyElementNotReplacedInPattern()
    {
        const string Description = """<paramref name="text">text</paramref> and <paramref name="text" /> are <see langword="null"></see> or <see langword="null" />.""";
        const string Pattern = """<paramref name="text">text</paramref> and <paramref name="|P1|"/> are <see langword="null"></see> or null.""";

        Assert.That(SampleConversion.ToPattern(Description, "text"), Is.EqualTo(Pattern));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void TestEmptyDescription(string description)
    {
        bool IsConverted = SamplePatterns.Known.TryConvert(description, IsText, SampleConversion.NoReceiver, out string Pattern, out string Condition);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.False);
        Assert.That(Pattern, Is.Empty);
        Assert.That(Condition, Is.Empty);
    }

    [Test]
    public void TestNoKnownPatternInEmptyList()
        => Assert.That(SampleConversion.ConvertText(PatternList.Empty, SampleConversion.NullDescription), Is.EqualTo(SampleConversion.NoMatch));

    [Test]
    public void TestIsParameterCalledForEachOccurrence()
    {
        const string Description = """<paramref name="text" />, <paramref name="other" /> and <paramref name="text" /> are null.""";

        List<string> NameList = [];

        _ = SamplePatterns.Known.TryConvert(Description, p => { NameList.Add(p); return p == "text"; }, SampleConversion.NoReceiver, out _, out _);

        Assert.That(NameList, Is.EqualTo(["text", "other", "text"]));
    }

    [Test]
    public void TestReceiver()
    {
        const string Description = """<paramref name="s" /> is null.""";

        bool IsConverted = SamplePatterns.Known.TryConvert(Description, IsText, "s", out string Pattern, out string Condition);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.True);
        Assert.That(Pattern, Is.EqualTo("""<paramref name="|R|"/> is null."""));
        Assert.That(Condition, Is.EqualTo("s is not null"));
    }

    [Test]
    public void TestKeywordReceiver()
    {
        const string Description = """<paramref name="this" /> is null.""";

        bool IsConverted = SamplePatterns.Known.TryConvert(Description, IsText, "this", out _, out string Condition);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.True);
        Assert.That(Condition, Is.EqualTo("@this is not null"));
    }

    [Test]
    public void TestReceiverAndParameter()
    {
        const string Pattern = """<paramref name="|R|"/> or <paramref name="|P1|"/> is null.""";
        const string Description = """<paramref name="s" /> or <paramref name="text" /> is null.""";

        PatternList List = SamplePatterns.Create(Pattern, "|R| is not null && |P1| is not null");
        bool IsConverted = List.TryConvert(Description, IsText, "s", out _, out string Condition);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.True);
        Assert.That(Condition, Is.EqualTo("s is not null && text is not null"));
    }

    [Test]
    public void TestParameterNamedLikeReceiverIsParameter()
    {
        bool IsConverted = SamplePatterns.Known.TryConvert(SampleConversion.NullDescription, IsText, "text", out string Pattern, out string Condition);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.True);
        Assert.That(Pattern, Is.EqualTo("""<paramref name="|P1|"/> is null."""));
        Assert.That(Condition, Is.EqualTo(SampleConversion.NullCondition));
    }

    // Without a receiver, only a description that contains the placeholder as text gives a pattern with |R|.
    [Test]
    public void TestReceiverPatternNotConsideredWithoutReceiver()
    {
        const string Pattern = "|R| is wrong.";

        PatternList List = SamplePatterns.Create(Pattern, "false");

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(List.TryConvert(Pattern, IsText, SampleConversion.NoReceiver, out _, out _), Is.False);
        Assert.That(List.TryConvert(Pattern, IsText, "s", out _, out string Condition), Is.True);
        Assert.That(Condition, Is.EqualTo("false"));
    }

    [Test]
    public void TestCallbackExceptionNotCaught()
        => Assert.That(() => SamplePatterns.Known.TryConvert(SampleConversion.NullDescription, p => throw new CallbackException(p), SampleConversion.NoReceiver, out _, out _),
                       Throws.TypeOf<CallbackException>());

    [Test]
    public void TestElement()
    {
        XElement Element = XElement.Parse("""<exception cref="T:System.ArgumentNullException">  <paramref name="text" /> is <see langword="null" />.  </exception>""");

        bool IsConverted = SamplePatterns.Known.TryConvert(Element, IsText, SampleConversion.NoReceiver, out string Pattern, out string Condition);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsConverted, Is.True);
        Assert.That(Pattern, Is.EqualTo("""<paramref name="|P1|"/> is null."""));
        Assert.That(Condition, Is.EqualTo(SampleConversion.NullCondition));
    }

    [Test]
    public void TestElementContentWrittenWithoutFormatting()
    {
        const string Pattern = """<paramref name="|P1|"/> is <c>null</c> &amp; <!--x--> wrong.""";

        XElement Element = XElement.Parse("""<other a="1"><paramref name='text'/> is <c>null</c> &amp; <!--x--> wrong.</other>""");
        _ = PatternList.Empty.TryConvert(Element, IsText, SampleConversion.NoReceiver, out string Result, out _);

        Assert.That(Result, Is.EqualTo(Pattern));
    }

    [Test]
    public void TestNullArguments()
    {
        string NullString = Sample.CreateNull<string>();
        XElement NullElement = Sample.CreateNull<XElement>();
        Func<string, bool> NullCallback = Sample.CreateNull<Func<string, bool>>();
        XElement Element = new("exception");
        PatternList List = SamplePatterns.Known;

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => List.TryConvert(NullString, IsText, SampleConversion.NoReceiver, out _, out _),
                    Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("description"));
        Assert.That(() => List.TryConvert(SampleConversion.NullDescription, NullCallback, SampleConversion.NoReceiver, out _, out _),
                    Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("isParameter"));
        Assert.That(() => List.TryConvert(SampleConversion.NullDescription, IsText, NullString, out _, out _),
                    Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("receiver"));
        Assert.That(() => List.TryConvert(NullElement, IsText, SampleConversion.NoReceiver, out _, out _),
                    Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("description"));
        Assert.That(() => List.TryConvert(Element, NullCallback, SampleConversion.NoReceiver, out _, out _),
                    Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("isParameter"));
        Assert.That(() => List.TryConvert(Element, IsText, NullString, out _, out _),
                    Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("receiver"));
    }

    private static bool IsText(string name)
        => name == "text";
}
