namespace CSharpV.Adpt.Pattern;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Xml.Linq;

/// <content>
/// Contains the conversion of descriptions to conditions.
/// </content>
public sealed partial class PatternList
{
    /// <summary>
    /// Converts a description to a condition, if its pattern matches a pattern of the list.
    /// </summary>
    /// <param name="description">The description, as written in the documentation file between the tags of its element. It is trimmed before it is converted.</param>
    /// <param name="isParameter">The callback that tells whether a name is that of a parameter.</param>
    /// <param name="receiver">The name of the receiver, or the empty string if there is none.</param>
    /// <param name="pattern">The pattern obtained from the description.</param>
    /// <param name="condition">The condition if the pattern matches a pattern of the list; otherwise, the empty string.</param>
    /// <returns><see langword="true"/> if the pattern matches a pattern of the list; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="description"/>, <paramref name="isParameter"/> or <paramref name="receiver"/> is <see langword="null"/>.</exception>
    public bool TryConvert(string description, Func<string, bool> isParameter, string receiver, out string pattern, out string condition)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(isParameter);
        ArgumentNullException.ThrowIfNull(receiver);

        pattern = PatternNormalizer.ToPattern(description.Trim(), isParameter, receiver, out List<string> ReferencedParameterList);
        condition = string.Empty;

        // Without a receiver, only a description that contains the placeholder literally gives such a pattern.
        // A known pattern is in canonical form: if it contains a placeholder with no parameter assigned, it contains the first one.
        if (!ConditionTable.TryGetValue(pattern, out string? Condition) ||
            (receiver.Length == 0 && pattern.Contains(PatternNormalizer.ReceiverPlaceholder, StringComparison.Ordinal)) ||
            pattern.Contains(PatternNormalizer.Placeholder(ReferencedParameterList.Count), StringComparison.Ordinal))
        {
            return false;
        }

        condition = ToCondition(Condition, ReferencedParameterList, receiver);
        return true;
    }

    /// <summary>
    /// Converts the content of an element to a condition, if its pattern matches a pattern of the list.
    /// </summary>
    /// <param name="description">The element, typically an <c>&lt;exception&gt;</c> element, whose content is the description. Its name and attributes are ignored.</param>
    /// <param name="isParameter">The callback that tells whether a name is that of a parameter.</param>
    /// <param name="receiver">The name of the receiver, or the empty string if there is none.</param>
    /// <param name="pattern">The pattern obtained from the description.</param>
    /// <param name="condition">The condition if the pattern matches a pattern of the list; otherwise, the empty string.</param>
    /// <returns><see langword="true"/> if the pattern matches a pattern of the list; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="description"/>, <paramref name="isParameter"/> or <paramref name="receiver"/> is <see langword="null"/>.</exception>
    public bool TryConvert(XElement description, Func<string, bool> isParameter, string receiver, out string pattern, out string condition)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(isParameter);
        ArgumentNullException.ThrowIfNull(receiver);

        return TryConvert(ReadContent(description), isParameter, receiver, out pattern, out condition);
    }

    private static string ReadContent(XElement element)
        => string.Concat(element.Nodes().Select(p => p.ToString(SaveOptions.DisableFormatting)));

    private static string ToCondition(string condition, List<string> referencedParameterList, string receiver)
    {
        string Result = condition;

        for (int i = 0; i < referencedParameterList.Count; i++)
            Result = Result.Replace(PatternNormalizer.Placeholder(i), ToExpressionName(referencedParameterList[i]), StringComparison.Ordinal);

        if (receiver.Length > 0)
            Result = Result.Replace(PatternNormalizer.ReceiverPlaceholder, ToExpressionName(receiver), StringComparison.Ordinal);

        return Result;
    }

    private static string ToExpressionName(string parameterName)
    {
        Debug.Assert(parameterName.Length > 0, "The parameter or receiver name is never empty.");
        return KeywordSet.Contains(parameterName) ? $"@{parameterName}" : parameterName;
    }

    // The keyword production of the C# language definition. Contextual keywords are not included.
    private static readonly FrozenSet<string> KeywordSet = new[]
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum",
        "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto",
        "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace",
        "new", "null", "object", "operator", "out", "override", "params", "private", "protected", "public",
        "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string",
        "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked",
        "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
    }.ToFrozenSet(StringComparer.Ordinal);
}
