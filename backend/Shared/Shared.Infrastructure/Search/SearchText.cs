using System.Globalization;
using System.Text;

namespace Shared.Infrastructure.Search;

/// <summary>
/// The one definition of how smart search compares text: lower case, no diacritics, and
/// "dj" written as "d", so "Šabac" matches "sabac" and "Đerdap" matches "djerdap".
/// </summary>
public static class SearchText
{
    /// <summary>
    /// Normalizes text in C#, and inside a LINQ query becomes
    /// <c>replace(unaccent(lower(text)), 'dj', 'd')</c> in SQL, because
    /// <see cref="SearchModelBuilderExtensions.UseSmartSearch"/> registers that translation.
    /// </summary>
    public static string Normalize(string text)
    {
        var lower = text.ToLowerInvariant().Replace('đ', 'd');
        var withoutDiacritics = new StringBuilder(lower.Length);
        foreach (var character in lower.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                withoutDiacritics.Append(character);
            }
        }

        return withoutDiacritics.ToString().Normalize(NormalizationForm.FormC).Replace("dj", "d");
    }
}
