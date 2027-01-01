// Copyright (c) Files Community
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Files.Platform.Abstractions.Enumeration;

namespace Files.Platform.Posix.Navigation
{
	/// <summary>
	/// A single folder suggestion returned for a typed address bar path.
	/// </summary>
	/// <param name="FullPath">The absolute path of the suggested folder.</param>
	/// <param name="DisplayName">The name shown in the suggestions list.</param>
	public sealed record PathSuggestion(string FullPath, string DisplayName);

	/// <summary>
	/// Splits typed POSIX paths and lists matching subfolder suggestions through <see cref="IFileSystemEnumerator"/>.
	/// </summary>
	public static class PathSuggestions
	{
		private const int EnumerationBatchSize = 64;

		/// <summary>
		/// Splits typed input into the parent directory to list and the name prefix to match.
		/// Returns <see langword="false"/> when the input cannot be resolved to a local directory.
		/// </summary>
		public static bool Split(string input, string? homePath, string? workingDirectory, out string parentPath, out string nameFilter)
		{
			parentPath = string.Empty;
			nameFilter = string.Empty;

			var text = TypedPath.Unquote(input);
			if (text.Length == 0 || text.Contains('\0'))
				return false;

			if (text == "~")
			{
				if (string.IsNullOrEmpty(homePath) || !Path.IsPathRooted(homePath))
					return false;

				var trimmedHome = homePath.TrimEnd('/');
				parentPath = trimmedHome.Length == 0 ? "/" : trimmedHome;
				return true;
			}

			if (text.StartsWith("~/", StringComparison.Ordinal))
			{
				if (string.IsNullOrEmpty(homePath) || !Path.IsPathRooted(homePath))
					return false;

				text = homePath.TrimEnd('/') + text[1..];
			}
			else if (!text.StartsWith('/'))
			{
				if (string.IsNullOrEmpty(workingDirectory) || !Path.IsPathRooted(workingDirectory))
					return false;

				text = workingDirectory.TrimEnd('/') + "/" + text;
			}

			var lastSlash = text.LastIndexOf('/');
			var rawParent = lastSlash == 0 ? "/" : text[..lastSlash].TrimEnd('/');
			parentPath = rawParent.Length == 0 ? "/" : rawParent;
			nameFilter = text[(lastSlash + 1)..];
			return true;
		}

		/// <summary>
		/// Lists matching subfolders of <paramref name="parentPath"/>, exact-case matches first and then case-insensitive matches,
		/// ordered by <paramref name="nameComparison"/>. When fewer than <paramref name="maxCount"/> match, fills the remaining slots
		/// with subfolders of the first match.
		/// </summary>
		public static async Task<IReadOnlyList<PathSuggestion>> GetSuggestionsAsync(
			IFileSystemEnumerator enumerator,
			string parentPath,
			string nameFilter,
			int maxCount,
			bool showHidden,
			bool showDot,
			Comparison<string> nameComparison,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(enumerator);
			ArgumentNullException.ThrowIfNull(nameComparison);

			if (maxCount <= 0 || string.IsNullOrEmpty(parentPath))
				return [];

			var matches = await ListMatchingFoldersAsync(
				enumerator,
				parentPath,
				nameFilter,
				maxCount,
				showHidden,
				showDot,
				nameComparison,
				cancellationToken).ConfigureAwait(false);

			if (matches.Count == 0)
				return [];

			var results = new List<PathSuggestion>(matches.Count);
			foreach (var (name, fullPath) in matches)
				results.Add(new PathSuggestion(fullPath, name));

			if (results.Count < maxCount)
			{
				var first = matches[0];
				var subMatches = await ListMatchingFoldersAsync(
					enumerator,
					first.FullPath,
					string.Empty,
					maxCount - results.Count,
					showHidden,
					showDot,
					nameComparison,
					cancellationToken).ConfigureAwait(false);

				foreach (var (name, fullPath) in subMatches)
					results.Add(new PathSuggestion(fullPath, Path.Combine(first.Name, name)));
			}

			return results;
		}

		private static async Task<List<(string Name, string FullPath)>> ListMatchingFoldersAsync(
			IFileSystemEnumerator enumerator,
			string parentPath,
			string nameFilter,
			int maxCount,
			bool showHidden,
			bool showDot,
			Comparison<string> nameComparison,
			CancellationToken cancellationToken)
		{
			var effectiveShowDot = showDot || nameFilter.StartsWith('.');
			var includeHidden = showHidden || effectiveShowDot;
			var options = new FileSystemEnumerationOptions { IncludeHidden = includeHidden, BatchSize = EnumerationBatchSize };
			var normalizedFilter = NormalizeFormC(nameFilter);
			var exact = new List<(string Name, string FullPath)>(Math.Min(maxCount, 16));
			var other = new List<(string Name, string FullPath)>(Math.Min(maxCount, 16));

			try
			{
				await foreach (var entry in enumerator.EnumerateAsync(parentPath, options, cancellationToken).ConfigureAwait(false))
				{
					cancellationToken.ThrowIfCancellationRequested();

					if (!entry.IsDirectory)
						continue;

					var isDot = entry.Name.StartsWith('.');
					if (isDot ? !effectiveShowDot : entry.IsHidden && !showHidden)
						continue;

					if (normalizedFilter.Length == 0 || StartsWithNormalized(entry.Name, normalizedFilter, StringComparison.Ordinal))
					{
						InsertBounded(exact, (entry.Name, entry.FullPath), maxCount, nameComparison);
						if (exact.Count == maxCount && other.Count > 0)
							other.Clear();
					}
					else if (exact.Count < maxCount && StartsWithNormalized(entry.Name, normalizedFilter, StringComparison.OrdinalIgnoreCase))
					{
						InsertBounded(other, (entry.Name, entry.FullPath), maxCount - exact.Count, nameComparison);
					}
				}
			}
			catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
			{
				return [];
			}

			if (exact.Count < maxCount && other.Count > 0)
			{
				var remaining = maxCount - exact.Count;
				for (var i = 0; i < other.Count && i < remaining; i++)
					exact.Add(other[i]);
			}

			return exact;
		}

		private static string NormalizeFormC(string value)
		{
			if (value.Length == 0)
				return value;

			try
			{
				return value.IsNormalized(NormalizationForm.FormC) ? value : value.Normalize(NormalizationForm.FormC);
			}
			catch (ArgumentException)
			{
				return value;
			}
		}

		private static bool StartsWithNormalized(string name, string normalizedFilter, StringComparison comparison)
		{
			if (name.StartsWith(normalizedFilter, comparison))
				return true;

			try
			{
				return !name.IsNormalized(NormalizationForm.FormC)
					&& name.Normalize(NormalizationForm.FormC).StartsWith(normalizedFilter, comparison);
			}
			catch (ArgumentException)
			{
				return false;
			}
		}

		private static void InsertBounded(
			List<(string Name, string FullPath)> list,
			(string Name, string FullPath) item,
			int limit,
			Comparison<string> nameComparison)
		{
			if (limit <= 0)
				return;

			if (list.Count >= limit && CompareEntry(item, list[^1], nameComparison) >= 0)
				return;

			var index = 0;
			while (index < list.Count && CompareEntry(list[index], item, nameComparison) <= 0)
				index++;

			list.Insert(index, item);
			if (list.Count > limit)
				list.RemoveAt(list.Count - 1);
		}

		private static int CompareEntry((string Name, string FullPath) a, (string Name, string FullPath) b, Comparison<string> nameComparison)
		{
			var result = nameComparison(a.Name, b.Name);
			return result != 0 ? result : string.CompareOrdinal(a.Name, b.Name);
		}
	}
}
