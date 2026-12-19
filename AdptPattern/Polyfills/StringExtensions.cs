#if NETSTANDARD2_0
namespace CSharpV.Adpt.Pattern;

using System;
using System.Diagnostics;

/// <summary>
/// Provides the members of <see cref="string"/> that .NET Standard 2.0 does not have.
/// </summary>
internal static class StringExtensions
{
    extension(string text)
    {
        /// <summary>
        /// Checks whether a string occurs in the text.
        /// </summary>
        /// <param name="value">The string to find.</param>
        /// <param name="comparisonType">The comparison.</param>
        /// <returns><see langword="true"/> if <paramref name="value"/> occurs in the text; otherwise, <see langword="false"/>.</returns>
        public bool Contains(string value, StringComparison comparisonType)
            => text.IndexOf(value, comparisonType) >= 0;

        /// <summary>
        /// Replaces all occurrences of a string in the text.
        /// </summary>
        /// <param name="oldValue">The string to replace.</param>
        /// <param name="newValue">The replacement.</param>
        /// <param name="comparisonType">The comparison, which must be <see cref="StringComparison.Ordinal"/>.</param>
        /// <returns>The text with all occurrences of <paramref name="oldValue"/> replaced.</returns>
        public string Replace(string oldValue, string newValue, StringComparison comparisonType)
        {
            // The library only compares strings ordinally, which is what the replacement of .NET Standard 2.0 does.
            Debug.Assert(comparisonType == StringComparison.Ordinal, "Only ordinal replacement is supported.");

            return text.Replace(oldValue, newValue);
        }
    }
}
#endif
