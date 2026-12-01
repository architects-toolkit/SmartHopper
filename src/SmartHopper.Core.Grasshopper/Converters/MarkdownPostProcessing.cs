/*
 * SmartHopper - AI-powered Grasshopper Plugin
 * Copyright (C) 2024-2026 Marc Roca Musach
 *
 * This library is free software; you can redistribute it and/or
 * modify it under the terms of the GNU Lesser General Public
 * License as published by the Free Software Foundation; either
 * version 3 of the License, or (at your option) any later version.
 *
 * This library is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU
 * Lesser General Public License for more details.
 *
 * You should have received a copy of the GNU Lesser General Public License
 * along with this library; if not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.
 */

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using SmartHopper.Core.Types;
using SmartHopper.ProviderSdk.AICall.Core.Interactions;

namespace SmartHopper.Core.Grasshopper.Converters
{
    /// <summary>
    /// Post-processing pass applied to Markdown produced by any <see cref="IFileConverter"/>.
    /// Converters (e.g. <see cref="Formats.PdfConverter"/>) normalize non-CommonMark ordered-list
    /// markers (letters, Roman numerals) to a plain "1." marker per item, since CommonMark has no
    /// native support for lettered/Roman ordered lists. Left as-is, this produces a visually
    /// incorrect list where every item reads "1.". This renumberer walks the final Markdown and
    /// rewrites only ordered-list runs that are not already a clean sequence, preserving the
    /// declared start number — a list that legitimately begins at 2 or 3 keeps it, and a single
    /// item is never touched.
    /// </summary>
    public static class MarkdownListRenumberer
    {
        /// <summary>Matches an ordered-list item line: leading indentation, digits, '.', then a space.</summary>
        private static readonly Regex OrderedItemPattern = new Regex(@"^(?<indent>[ \t]*)(?<num>\d+)\.(?<sep>\s+)", RegexOptions.Compiled);

        /// <summary>
        /// Renumbers ordered-list runs in the given Markdown, but only when a run has more than
        /// one item and its numbers are not already consecutive. Rewritten runs keep their first
        /// item's declared number and increment by one per item, so a list starting at 2 or 3
        /// keeps its start and a single item is never renumbered. Runs are tracked per
        /// indentation level; a run ends when a non-blank line without a list item is
        /// encountered, or when a shallower-indented list item appears (which also ends any
        /// deeper nested runs).
        /// </summary>
        /// <param name="markdown">The Markdown content to normalize.</param>
        /// <returns>Markdown with non-sequential ordered-list runs renumbered.</returns>
        public static string Renumber(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
            {
                return markdown;
            }

            var lines = markdown.Replace("\r\n", "\n").Split('\n');

            foreach (var run in CollectRuns(lines))
            {
                if (run.Count <= 1)
                {
                    continue;
                }

                var firstMatch = OrderedItemPattern.Match(lines[run[0]]);
                int start = int.Parse(firstMatch.Groups["num"].Value, CultureInfo.InvariantCulture);

                var sequential = true;
                for (int k = 0; k < run.Count; k++)
                {
                    var match = OrderedItemPattern.Match(lines[run[k]]);
                    if (int.Parse(match.Groups["num"].Value, CultureInfo.InvariantCulture) != start + k)
                    {
                        sequential = false;
                        break;
                    }
                }

                if (sequential)
                {
                    continue;
                }

                for (int k = 0; k < run.Count; k++)
                {
                    var line = lines[run[k]];
                    var match = OrderedItemPattern.Match(line);
                    lines[run[k]] = match.Groups["indent"].Value
                        + (start + k).ToString(CultureInfo.InvariantCulture)
                        + "."
                        + match.Groups["sep"].Value
                        + line.Substring(match.Length);
                }
            }

            return string.Join("\n", lines);
        }

        /// <summary>
        /// Groups ordered-list item lines into runs. A run is a sequence of items at the same
        /// indentation level; blank lines do not break a run, any other content ends all runs,
        /// and a shallower-indented item ends any deeper nested runs. Returns the line indexes
        /// of each run's items.
        /// </summary>
        private static List<List<int>> CollectRuns(string[] lines)
        {
            var runs = new List<List<int>>();
            var openRuns = new Dictionary<int, List<int>>();

            for (int i = 0; i < lines.Length; i++)
            {
                var match = OrderedItemPattern.Match(lines[i]);
                if (match.Success)
                {
                    int indentLength = match.Groups["indent"].Length;
                    ClearDeeperIndents(openRuns, indentLength);

                    if (!openRuns.TryGetValue(indentLength, out var run))
                    {
                        run = new List<int>();
                        runs.Add(run);
                        openRuns[indentLength] = run;
                    }

                    run.Add(i);
                }
                else if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    openRuns.Clear();
                }
            }

            return runs;
        }

        /// <summary>Removes runs for indentation levels deeper than <paramref name="indentLength"/>.</summary>
        private static void ClearDeeperIndents(Dictionary<int, List<int>> openRuns, int indentLength)
        {
            var deeperKeys = openRuns.Keys.Where(k => k > indentLength).ToList();
            foreach (var key in deeperKeys)
            {
                openRuns.Remove(key);
            }
        }
    }

    /// <summary>
    /// Final Markdown-hygiene pass applied to the output of any <see cref="IFileConverter"/>.
    /// Individual converters focus on faithfully extracting content; this class normalizes the
    /// resulting Markdown so it renders consistently and reads cleanly as raw text (e.g. when fed
    /// directly to an LLM without rendering).
    /// </summary>
    public static class MarkdownStyleCleanup
    {
        /// <summary>Matches a run of 3 or more consecutive newlines (2+ blank lines).</summary>
        private static readonly Regex ExcessBlankLinesPattern = new Regex(@"\n{3,}", RegexOptions.Compiled);

        /// <summary>Matches trailing whitespace at the end of a line.</summary>
        private static readonly Regex TrailingWhitespacePattern = new Regex(@"[ \t]+$", RegexOptions.Compiled | RegexOptions.Multiline);

        /// <summary>Matches an ATX heading line ("#" through "######").</summary>
        private static readonly Regex AtxHeadingPattern = new Regex(@"^(#{1,6})[ \t]+\S", RegexOptions.Compiled);

        /// <summary>Matches a Markdown list item (ordered or unordered) and captures leading indentation.</summary>
        private static readonly Regex ListItemPattern = new Regex(@"^(?<indent>[ \t]*)(?:(?<num>\d+)\.|(?<bullet>[-*+]))(?<sep>\s+)", RegexOptions.Compiled);

        /// <summary>Matches a Markdown ordered-list item that starts with "1." and captures leading indentation.</summary>
        private static readonly Regex OrderedStartPattern = new Regex(@"^(?<indent>[ \t]*)1\.(?<sep>\s+)", RegexOptions.Compiled);

        /// <summary>
        /// Applies Markdown hygiene fixes: normalizes line endings, trims trailing whitespace
        /// (which would otherwise be interpreted as a CommonMark hard line break), ensures a blank
        /// line surrounds every ATX heading, collapses runs of 2+ blank lines into a single blank
        /// line, removes blank lines that separate a parent list item from a nested ordered list
        /// starting with "1.", and trims leading/trailing blank lines from the document.
        /// </summary>
        /// <param name="markdown">The Markdown content to normalize.</param>
        /// <returns>Cleaned-up Markdown.</returns>
        public static string Cleanup(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
            {
                return markdown;
            }

            string normalized = markdown.Replace("\r\n", "\n").Replace("\r", "\n");
            normalized = TrailingWhitespacePattern.Replace(normalized, string.Empty);
            normalized = EnsureHeadingSpacing(normalized);
            normalized = RemoveBlankLinesBeforeNestedOrderedLists(normalized);
            normalized = ExcessBlankLinesPattern.Replace(normalized, "\n\n");

            return normalized.Trim('\n');
        }

        /// <summary>
        /// Inserts a blank line before and after every ATX heading line that doesn't already have
        /// one, so headings are recognized even by strict CommonMark parsers.
        /// </summary>
        private static string EnsureHeadingSpacing(string markdown)
        {
            var lines = markdown.Split('\n');
            var output = new List<string>(lines.Length + 8);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                bool isHeading = AtxHeadingPattern.IsMatch(line);

                if (isHeading && output.Count > 0 && !string.IsNullOrWhiteSpace(output[output.Count - 1]))
                {
                    output.Add(string.Empty);
                }

                output.Add(line);

                bool hasNextLine = i < lines.Length - 1;
                bool nextIsBlank = hasNextLine && string.IsNullOrWhiteSpace(lines[i + 1]);

                if (isHeading && hasNextLine && !nextIsBlank)
                {
                    output.Add(string.Empty);
                }
            }

            return string.Join("\n", output);
        }

        /// <summary>
        /// Removes blank lines between a parent list item and a nested ordered sublist that starts
        /// with "1.", so converters that emit a blank line before every nested list don't produce
        /// the visually broken spacing shown in the issue screenshot.
        /// </summary>
        private static string RemoveBlankLinesBeforeNestedOrderedLists(string markdown)
        {
            var lines = markdown.Split('\n');
            var output = new List<string>(lines.Length);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line))
                {
                    int prevIndex = FindPreviousNonBlankLine(lines, i);
                    int nextIndex = FindNextNonBlankLine(lines, i);

                    if (prevIndex >= 0 && nextIndex >= 0)
                    {
                        var prevMatch = ListItemPattern.Match(lines[prevIndex]);
                        var nextMatch = OrderedStartPattern.Match(lines[nextIndex]);

                        if (prevMatch.Success && nextMatch.Success)
                        {
                            int prevIndent = prevMatch.Groups["indent"].Length;
                            int nextIndent = nextMatch.Groups["indent"].Length;

                            if (nextIndent > prevIndent)
                            {
                                // Skip the blank line between a parent list item and the start of
                                // its nested ordered list.
                                continue;
                            }
                        }
                    }
                }

                output.Add(line);
            }

            return string.Join("\n", output);
        }

        private static int FindPreviousNonBlankLine(string[] lines, int startIndex)
        {
            for (int i = startIndex - 1; i >= 0; i--)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        private static int FindNextNonBlankLine(string[] lines, int startIndex)
        {
            for (int i = startIndex + 1; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    return i;
                }
            }

            return -1;
        }
    }

    /// <summary>
    /// Guarantee applied to Markdown produced by any <see cref="IFileConverter"/> that
    /// extracted images: every embedded image asset must be marked by a
    /// <c>[Image N]</c> placeholder, where N is the asset's 1-based position among the
    /// file's embedded images (the same order as the result's Images list, excluding
    /// rendered pages and region crops, which never get a placeholder). Converters
    /// emit these markers where the image occurs; a marker missing for any embedded
    /// asset (e.g. a converter without inline image positions) is appended at the end.
    /// </summary>
    public static class MarkdownImagePlaceholders
    {
        /// <summary>
        /// Appends a <c>[Image N]</c> placeholder for every embedded image in
        /// <paramref name="images"/> that has no marker in <paramref name="markdown"/>.
        /// </summary>
        /// <param name="markdown">The Markdown content to normalize.</param>
        /// <param name="images">The conversion result's extracted images.</param>
        /// <returns>Markdown in which every embedded image has a placeholder.</returns>
        public static string EnsurePlaceholders(string markdown, IReadOnlyList<VersatileImage> images)
        {
            if (images == null)
            {
                return markdown;
            }

            var embeddedCount = images.Count(image =>
                image?.SourceReference?.Kind != SourceContentKind.Page
                && image?.SourceReference?.Kind != SourceContentKind.Crop);
            if (embeddedCount == 0)
            {
                return markdown;
            }

            var sb = new StringBuilder(markdown ?? string.Empty);
            var appended = false;
            for (var i = 0; i < embeddedCount; i++)
            {
                var marker = $"[Image {i + 1}]";
                if (markdown == null || !markdown.Contains(marker))
                {
                    while (sb.Length > 0 && sb[sb.Length - 1] == '\n')
                    {
                        sb.Length--;
                    }

                    if (sb.Length > 0)
                    {
                        sb.Append("\n\n");
                    }

                    sb.Append(marker);
                    appended = true;
                }
            }

            return appended ? sb.ToString() : markdown;
        }
    }
}
