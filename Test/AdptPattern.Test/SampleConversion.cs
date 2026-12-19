namespace CSharpV.Adpt.Pattern.Test;

using System.Collections.Immutable;

internal static class SampleConversion
{
    public const string NullDescription = """<paramref name="text" /> is null.""";
    public const string NullCondition = "text is not null";
    public const string NoReceiver = "";

    public static string Convert(PatternList list, string description, params ImmutableArray<string> parameters)
        => list.TryConvert(description, parameters.Contains, NoReceiver, out _, out string Condition) ? Condition : NoMatch;

    public static string ConvertText(PatternList list, string description)
        => Convert(list, description, "text");

    public static string ToPattern(string description, params ImmutableArray<string> parameters)
    {
        _ = PatternList.Empty.TryConvert(description, parameters.Contains, NoReceiver, out string Pattern, out _);
        return Pattern;
    }

    public const string NoMatch = "(no match)";
}
