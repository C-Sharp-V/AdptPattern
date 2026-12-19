#if NETSTANDARD2_0
namespace CSharpV.Adpt.Pattern;

/// <summary>
/// Provides the members of <see cref="char"/> that .NET Standard 2.0 does not have.
/// </summary>
internal static class CharExtensions
{
    extension(char)
    {
        /// <summary>
        /// Checks whether a character is an ASCII digit.
        /// </summary>
        /// <param name="c">The character.</param>
        /// <returns><see langword="true"/> if <paramref name="c"/> is between '0' and '9'; otherwise, <see langword="false"/>.</returns>
        public static bool IsAsciiDigit(char c)
            => c is >= '0' and <= '9';
    }
}
#endif
