namespace CSharpV.Adpt.Pattern.Analyzer.Test;

using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

internal static class SampleSource
{
    public const string TypeName = "Sample.Text";
    public const string ExtensionTypeName = "Sample.TextExtensions";
    public const string ExceptionElementName = "exception";
    public const string NoReceiver = "";

    public const string Source = """
        namespace Sample
        {
            using System;

            public static class Text
            {
                /// <summary>Copies bytes.</summary>
                /// <exception cref="ArgumentNullException"><paramref name="buffer"/> is <see langword="null"/>.</exception>
                /// <exception cref="ArgumentOutOfRangeException"><paramref name="offset"/> or <paramref name="count"/> is negative.</exception>
                /// <exception cref="ArgumentException">The sum of <paramref name="offset"/> and <paramref name="count"/> is larger than the <paramref name="buffer"/> length.</exception>
                public static void Copy(byte[] buffer, int offset, int count)
                {
                }

                /// <summary>Uses a value.</summary>
                /// <exception cref="ArgumentNullException"><paramref name="class"/> is <see langword="null"/>.</exception>
                public static void Use(object @class)
                {
                }

                /// <summary>Writes text.</summary>
                /// <exception cref="ArgumentNullException">
                /// <paramref name="text"/> is
                /// <see langword="null"/>.
                /// </exception>
                public static void Write(string text)
                {
                }

                /// <summary>Reads text.</summary>
                /// <exception cref="ArgumentNullException"><paramref name="text"/> is not valid.</exception>
                public static void Read(string text)
                {
                }
            }

            public static class TextExtensions
            {
                extension(string s)
                {
                    /// <summary>Repeats the text.</summary>
                    /// <exception cref="ArgumentNullException"><paramref name="s"/> is <see langword="null"/>.</exception>
                    public string Repeat(int count) => s;
                }
            }
        }
        """;

    public static CSharpCompilation Compilation { get; } = Compile();

    public static IMethodSymbol Method(string name)
        => Compilation.GetTypeByMetadataName(TypeName)?.GetMembers(name).OfType<IMethodSymbol>().Single() ?? throw new InvalidOperationException($"Type '{TypeName}' not found.");

    public static IMethodSymbol ExtensionMethod(string name, out string receiver)
    {
        INamedTypeSymbol ContainingType = Compilation.GetTypeByMetadataName(ExtensionTypeName) ?? throw new InvalidOperationException($"Type '{ExtensionTypeName}' not found.");
        INamedTypeSymbol Extension = ContainingType.GetTypeMembers().Single(p => p.IsExtension);

        receiver = Extension.ExtensionParameter?.Name ?? NoReceiver;
        return Extension.GetMembers(name).OfType<IMethodSymbol>().Single();
    }

    // The documentation comment of a symbol, as the analyzer gets it.
    public static ImmutableArray<XElement> ExceptionElements(ISymbol symbol)
        => [.. XElement.Parse(symbol.GetDocumentationCommentXml() ?? string.Empty).Elements(ExceptionElementName)];

    public static Func<string, bool> ParameterPredicate(IMethodSymbol method)
        => name => method.Parameters.Any(p => p.Name == name);

    // The documentation file, as the compiler writes it and as the core library reads it.
    public static XElement DocumentationFile()
    {
        using MemoryStream PeStream = new();
        using MemoryStream XmlStream = new();

        Microsoft.CodeAnalysis.Emit.EmitResult Result = Compilation.Emit(PeStream, xmlDocumentationStream: XmlStream);
        Assert.That(Result.Diagnostics.Where(p => p.Severity == DiagnosticSeverity.Error), Is.Empty);

        XmlStream.Position = 0;
        return XElement.Load(XmlStream);
    }

    private static CSharpCompilation Compile()
    {
        CSharpParseOptions ParseOptions = new(LanguageVersion.CSharp14, DocumentationMode.Diagnose);
        SyntaxTree Tree = CSharpSyntaxTree.ParseText(Source, ParseOptions);
        MetadataReference[] ReferenceList = [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)];

        return CSharpCompilation.Create("Sample", [Tree], ReferenceList, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
}
