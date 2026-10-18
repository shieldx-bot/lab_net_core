using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace EPU.Research.UI.WinForms.Controls;

public enum CitationStyle
{
    Apa7th,
    BibTeX
}

/// <summary>
/// Academic citation generator for APA 7th Edition and BibTeX (.bib).
/// Conforms to EPU Design System and screen_03_citation_popover specifications.
/// </summary>
public static class CitationFormatter
{
    private static readonly Regex TitlePrefixRegex = new(
        @"\b(PGS\.TS\.|GS\.TS\.|PGS\.|GS\.|TS\.|ThS\.|SV\.|KS\.|CN\.)\s*",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RoleSuffixRegex = new(
        @"\s*(\([^\)]*\)|\*|\[[^\]]*\])\s*",
        RegexOptions.Compiled);

    /// <summary>
    /// Formats citation according to APA 7th Edition:
    /// "{Authors} ({Year}). {Title}. {Venue}, {Volume}({Issue}), {Pages}. https://doi.org/{Doi}"
    /// </summary>
    public static string FormatApa(
        string title,
        string venue,
        int year,
        string authorsBrief,
        string? volume = null,
        string? issue = null,
        string? pages = null,
        string? doi = null,
        Guid? pubId = null)
    {
        var sb = new StringBuilder();

        // 1. Authors
        var formattedAuthors = FormatAuthorsForApa(authorsBrief);
        sb.Append(formattedAuthors);
        if (!formattedAuthors.EndsWith(".")) sb.Append('.');
        sb.Append(' ');

        // 2. Year
        sb.Append($"({year}). ");

        // 3. Title
        var cleanTitle = title.Trim();
        sb.Append(cleanTitle);
        if (!cleanTitle.EndsWith(".")) sb.Append('.');
        sb.Append(' ');

        // 4. Venue & Volume/Issue/Pages
        sb.Append(venue.Trim());

        bool hasVol = !string.IsNullOrWhiteSpace(volume);
        bool hasIssue = !string.IsNullOrWhiteSpace(issue);
        bool hasPages = !string.IsNullOrWhiteSpace(pages);

        if (hasVol && hasIssue)
        {
            sb.Append($", {volume!.Trim()}({issue!.Trim()})");
        }
        else if (hasVol)
        {
            sb.Append($", {volume!.Trim()}");
        }

        if (hasPages)
        {
            sb.Append($", {pages!.Trim()}");
        }

        sb.Append('.');

        // 5. DOI or URL
        if (!string.IsNullOrWhiteSpace(doi))
        {
            var cleanDoi = doi.Trim();
            if (cleanDoi.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                cleanDoi.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                sb.Append($" {cleanDoi}");
            }
            else
            {
                if (cleanDoi.StartsWith("doi:", StringComparison.OrdinalIgnoreCase))
                    cleanDoi = cleanDoi[4..].Trim();
                sb.Append($" https://doi.org/{cleanDoi}");
            }
        }
        else if (pubId.HasValue && pubId.Value != Guid.Empty)
        {
            sb.Append($" https://epu.edu.vn/research/pub/{pubId.Value:N}");
        }

        return sb.ToString();
    }

    /// <summary>
    /// Formats citation according to BibTeX:
    /// @article{epu_{key}, title={...}, author={...}, journal={...}, year={...}}
    /// </summary>
    public static string FormatBibTeX(
        Guid pubId,
        string title,
        string venue,
        int year,
        string authorsBrief,
        string? volume = null,
        string? issue = null,
        string? pages = null,
        string? doi = null)
    {
        var key = pubId != Guid.Empty ? $"epu_{pubId.ToString("N")[..8]}" : $"epu_{year}_{Math.Abs(title.GetHashCode()) % 10000}";
        var bibAuthors = FormatAuthorsForBibTeX(authorsBrief);
        var sb = new StringBuilder();

        sb.AppendLine($"@article{{{key},");
        sb.AppendLine($"  title     = {{{EscapeBibTeX(title.Trim())}}},");
        sb.AppendLine($"  author    = {{{EscapeBibTeX(bibAuthors)}}},");
        sb.AppendLine($"  journal   = {{{EscapeBibTeX(venue.Trim())}}},");
        sb.AppendLine($"  year      = {{{year}}},");

        if (!string.IsNullOrWhiteSpace(volume))
            sb.AppendLine($"  volume    = {{{EscapeBibTeX(volume.Trim())}}},");

        if (!string.IsNullOrWhiteSpace(issue))
            sb.AppendLine($"  number    = {{{EscapeBibTeX(issue.Trim())}}},");

        if (!string.IsNullOrWhiteSpace(pages))
        {
            var normPages = pages.Trim().Replace("–", "--").Replace("-", "--");
            normPages = Regex.Replace(normPages, @"--+", "--");
            sb.AppendLine($"  pages     = {{{normPages}}},");
        }

        if (!string.IsNullOrWhiteSpace(doi))
        {
            var cleanDoi = doi.Trim();
            if (cleanDoi.StartsWith("https://doi.org/", StringComparison.OrdinalIgnoreCase))
                cleanDoi = cleanDoi[16..];
            else if (cleanDoi.StartsWith("http://doi.org/", StringComparison.OrdinalIgnoreCase))
                cleanDoi = cleanDoi[15..];
            else if (cleanDoi.StartsWith("doi:", StringComparison.OrdinalIgnoreCase))
                cleanDoi = cleanDoi[4..].Trim();

            sb.AppendLine($"  doi       = {{{cleanDoi}}},");
            sb.AppendLine($"  url       = {{https://doi.org/{cleanDoi}}}");
        }
        else
        {
            // Remove trailing comma from last line
            var str = sb.ToString().TrimEnd();
            if (str.EndsWith(","))
            {
                sb.Clear();
                sb.Append(str[..^1]);
                sb.AppendLine();
            }
        }

        sb.Append('}');
        return sb.ToString();
    }

    public static string FormatAuthorsForApa(string rawAuthors)
    {
        if (string.IsNullOrWhiteSpace(rawAuthors)) return "Tác giả EPU";

        var authors = SplitAuthors(rawAuthors);
        if (authors.Count == 0) return rawAuthors.Trim();

        var cleaned = authors.Select(CleanAuthorName).Where(a => !string.IsNullOrWhiteSpace(a)).ToList();
        if (cleaned.Count == 0) return rawAuthors.Trim();
        if (cleaned.Count == 1) return cleaned[0];
        if (cleaned.Count == 2) return $"{cleaned[0]}, & {cleaned[1]}";

        return string.Join(", ", cleaned.Take(cleaned.Count - 1)) + $", & {cleaned[^1]}";
    }

    public static string FormatAuthorsForBibTeX(string rawAuthors)
    {
        if (string.IsNullOrWhiteSpace(rawAuthors)) return "EPU Author";

        var authors = SplitAuthors(rawAuthors);
        var cleaned = authors.Select(CleanAuthorName).Where(a => !string.IsNullOrWhiteSpace(a)).ToList();
        if (cleaned.Count == 0) return rawAuthors.Trim();

        return string.Join(" and ", cleaned);
    }

    /// <summary>
    /// Formats citation according to IEEE style (screen_04 publication detail — citation ribbon):
    /// 'V. A. Nguyen, V. B. Tran, "Title," Venue, vol. X, no. Y, pp. A–B, Month Year.'
    /// </summary>
    public static string FormatIeee(
        string title,
        string venue,
        int year,
        string authorsBrief,
        string? volume = null,
        string? issue = null,
        string? pages = null,
        string? doi = null)
    {
        var sb = new StringBuilder();

        // 1. Tác giả viết tắt tên đệm: "Nguyen, V. A." → "V. A. Nguyen"
        var authors = SplitAuthors(authorsBrief).Select(CleanAuthorName).Where(a => a.Length > 0).ToList();
        var ieeeAuthors = authors.Select(ToIeeeName).ToList();
        if (ieeeAuthors.Count > 0)
            sb.Append(string.Join(", ", ieeeAuthors)).Append(", ");
        else
            sb.Append("EPU Research Team, ");

        // 2. Tiêu đề trong ngoặc kép
        sb.Append('"').Append(title.Trim().TrimEnd('.')).Append(",' ");

        // 3. Tạp chí viết tắt tối thiểu (giữ nguyên tên nếu không có quy tắc)
        sb.Append(venue.Trim());

        bool hasVol = !string.IsNullOrWhiteSpace(volume);
        bool hasIssue = !string.IsNullOrWhiteSpace(issue);
        bool hasPages = !string.IsNullOrWhiteSpace(pages);

        if (hasVol) sb.Append($", vol. {volume!.Trim()}");
        if (hasIssue) sb.Append($", no. {issue!.Trim()}");
        if (hasPages)
        {
            var norm = pages!.Trim().Replace("--", "–").Replace("-", "–");
            sb.Append($", pp. {norm}");
        }
        sb.Append($", {year}.");

        if (!string.IsNullOrWhiteSpace(doi))
            sb.Append($" doi: {doi.Trim()}.");

        return sb.ToString();
    }

    /// <summary>
    /// Formats citation according to MLA 9th Edition:
    /// 'Nguyen, Van A., et al. "Title." Venue, vol. X, no. Y, Year, pp. A–B.'
    /// </summary>
    public static string FormatMla(
        string title,
        string venue,
        int year,
        string authorsBrief,
        string? volume = null,
        string? issue = null,
        string? pages = null)
    {
        var authors = SplitAuthors(authorsBrief).Select(CleanAuthorName).Where(a => a.Length > 0).ToList();

        var sb = new StringBuilder();
        if (authors.Count > 0)
        {
            sb.Append(ToMlaName(authors[0]));
            if (authors.Count > 1) sb.Append(", et al");
            sb.Append(". ");
        }

        sb.Append('"').Append(title.Trim().TrimEnd('.')).Append(".\" ");
        sb.Append(venue.Trim());

        if (!string.IsNullOrWhiteSpace(volume)) sb.Append($", vol. {volume!.Trim()}");
        if (!string.IsNullOrWhiteSpace(issue)) sb.Append($", no. {issue!.Trim()}");
        sb.Append($", {year}");
        if (!string.IsNullOrWhiteSpace(pages))
        {
            var norm = pages.Trim().Replace("--", "–").Replace("-", "–");
            sb.Append($", pp. {norm}");
        }
        sb.Append('.');
        return sb.ToString();
    }

    /// <summary>
    /// Xuất chuỗi RIS (.ris) dùng cho EndNote/Zotero/Mendeley:
    /// TY  - JOUR / TI / AU / JO / VL / IS / SP-EP / PY / DO / ER.
    /// </summary>
    public static string FormatRis(
        Guid pubId,
        string title,
        string venue,
        int year,
        string authorsBrief,
        string? volume = null,
        string? issue = null,
        string? pages = null,
        string? doi = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("TY  - JOUR");

        foreach (var author in SplitAuthors(authorsBrief).Select(CleanAuthorName).Where(a => a.Length > 0))
            sb.AppendLine($"AU  - {author}");

        sb.AppendLine($"TI  - {title.Trim()}");
        sb.AppendLine($"JO  - {venue.Trim()}");
        sb.AppendLine($"PY  - {year}");
        if (!string.IsNullOrWhiteSpace(volume)) sb.AppendLine($"VL  - {volume!.Trim()}");
        if (!string.IsNullOrWhiteSpace(issue)) sb.AppendLine($"IS  - {issue!.Trim()}");
        if (!string.IsNullOrWhiteSpace(pages))
        {
            var parts = pages.Trim().Replace("--", "–").Replace("-", "–").Split('–');
            sb.AppendLine($"SP  - {parts[0].Trim()}");
            if (parts.Length > 1) sb.AppendLine($"EP  - {parts[1].Trim()}");
        }
        if (!string.IsNullOrWhiteSpace(doi))
        {
            var cleanDoi = doi.Trim();
            if (cleanDoi.StartsWith("https://doi.org/", StringComparison.OrdinalIgnoreCase)) cleanDoi = cleanDoi[16..];
            else if (cleanDoi.StartsWith("http://doi.org/", StringComparison.OrdinalIgnoreCase)) cleanDoi = cleanDoi[15..];
            sb.AppendLine($"DO  - {cleanDoi}");
        }
        sb.AppendLine($"ID  - epu_{pubId.ToString("N")[..Math.Min(8, 32)]}");
        sb.Append("ER  - ");
        return sb.ToString();
    }

    /// <summary>"Nguyen, Van A." → "V. A. Nguyen" (chuẩn IEEE).</summary>
    private static string ToIeeeName(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length <= 1) return fullName;

        var given = parts.Take(parts.Length - 1).Select(p => $"{char.ToUpperInvariant(p[0])}.");
        return string.Join(" ", given) + " " + parts[^1];
    }

    /// <summary>"Van A. Nguyen" → "Nguyen, Van A." (chuẩn MLA 9).</summary>
    private static string ToMlaName(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length <= 1 ? fullName : $"{parts[^1]}, {string.Join(' ', parts.Take(parts.Length - 1))}";
    }

    private static List<string> SplitAuthors(string raw)
    {
        return raw.Split(new[] { ',', ';', '/', '•' }, StringSplitOptions.RemoveEmptyEntries)
                  .Select(a => a.Trim())
                  .Where(a => a.Length > 0)
                  .ToList();
    }

    public static string CleanAuthorName(string name)
    {
        name = TitlePrefixRegex.Replace(name, "").Trim();
        name = RoleSuffixRegex.Replace(name, "").Trim();
        return name;
    }

    private static string EscapeBibTeX(string s)
    {
        return s.Replace("{", "\\{").Replace("}", "\\}");
    }
}
