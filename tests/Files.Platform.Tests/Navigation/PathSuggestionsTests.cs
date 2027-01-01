// Copyright (c) Files Community
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Files.App.Helpers;
using Files.Platform.Abstractions.Enumeration;
using Files.Platform.Posix.Enumeration;
using Files.Platform.Posix.Navigation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Files.Platform.Tests.Navigation
{
	[TestClass]
	public sealed class PathSuggestionsTests
	{
		private string _root = string.Empty;
		private PosixFileSystemEnumerator _enumerator = new();

		private static readonly Comparison<string> NaturalComparison = CreateNaturalComparison();

		private static Comparison<string> CreateNaturalComparison()
		{
			var comparer = NaturalStringComparer.GetForProcessor();
			return (a, b) => comparer.Compare(a, b);
		}

		[TestInitialize]
		public void Setup()
		{
			_root = Directory.CreateTempSubdirectory("files-pathsug-").FullName;
			_enumerator = new PosixFileSystemEnumerator();
		}

		[TestCleanup]
		public void Cleanup()
		{
			if (Directory.Exists(_root))
				Directory.Delete(_root, recursive: true);
		}

		[TestMethod]
		[DataRow("/", "/", "")]
		[DataRow("///", "/", "")]
		[DataRow("/tmp", "/", "tmp")]
		[DataRow("/tmp/", "/tmp", "")]
		[DataRow("/a/b/c", "/a/b", "c")]
		[DataRow("/a/b/c/", "/a/b/c", "")]
		[DataRow("/a/b//c", "/a/b", "c")]
		[DataRow("/a/b/.", "/a/b", ".")]
		[DataRow("/a/b/.con", "/a/b", ".con")]
		[DataRow("~", "/home/me", "")]
		[DataRow("~/", "/home/me", "")]
		[DataRow("~/Do", "/home/me", "Do")]
		[DataRow("\"~/My Folder/sub\"", "/home/me/My Folder", "sub")]
		[DataRow("\"/a/My Folder/sub\"", "/a/My Folder", "sub")]
		[DataRow("\"/a/My Folder/\"", "/a/My Folder", "")]
		[DataRow("Al", "/work/dir", "Al")]
		[DataRow("Al/", "/work/dir/Al", "")]
		[DataRow("Al/Un", "/work/dir/Al", "Un")]
		[DataRow("/a/🚀", "/a", "🚀")]
		public void Split_ResolvesParentAndFilter(string input, string expectedParent, string expectedFilter)
		{
			var ok = PathSuggestions.Split(input, "/home/me", "/work/dir", out var parent, out var filter);

			Assert.IsTrue(ok);
			Assert.AreEqual(expectedParent, parent);
			Assert.AreEqual(expectedFilter, filter);
		}

		[TestMethod]
		public void Split_RejectsInvalidOrMissingBase()
		{
			Assert.IsFalse(PathSuggestions.Split(string.Empty, "/home/me", "/work", out _, out _));
			Assert.IsFalse(PathSuggestions.Split("/a\0b", "/home/me", "/work", out _, out _));
			Assert.IsFalse(PathSuggestions.Split("~/foo", null, "/work", out _, out _));
			Assert.IsFalse(PathSuggestions.Split("~", "", "/work", out _, out _));
			Assert.IsFalse(PathSuggestions.Split("rel", "/home/me", null, out _, out _));
			Assert.IsFalse(PathSuggestions.Split("rel", "/home/me", "Home", out _, out _));
		}

		[TestMethod]
		public async Task GetSuggestions_MatchesPrefixExcludesFilesAndOrdersNaturally()
		{
			Directory.CreateDirectory(Path.Combine(_root, "Folder10"));
			Directory.CreateDirectory(Path.Combine(_root, "Folder2"));
			Directory.CreateDirectory(Path.Combine(_root, "Folder1"));
			Directory.CreateDirectory(Path.Combine(_root, "Other"));
			File.WriteAllText(Path.Combine(_root, "Folder0.txt"), string.Empty);

			var results = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, "Folder", 10, showHidden: false, showDot: false, NaturalComparison);

			CollectionAssert.AreEqual(
				new[] { "Folder1", "Folder2", "Folder10" },
				results.Select(r => r.DisplayName).ToArray());
			CollectionAssert.AreEqual(
				new[] { Path.Combine(_root, "Folder1"), Path.Combine(_root, "Folder2"), Path.Combine(_root, "Folder10") },
				results.Select(r => r.FullPath).ToArray());
		}

		[TestMethod]
		public async Task GetSuggestions_ExactCaseMatchesComeFirst()
		{
			Directory.CreateDirectory(Path.Combine(_root, "alpha"));
			Directory.CreateDirectory(Path.Combine(_root, "Alpha"));
			Directory.CreateDirectory(Path.Combine(_root, "ALPHA2"));
			Directory.CreateDirectory(Path.Combine(_root, "alBeta"));

			var lower = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, "al", 10, showHidden: false, showDot: false, NaturalComparison);

			CollectionAssert.AreEqual(
				new[] { "alBeta", "alpha", "Alpha", "ALPHA2" },
				lower.Select(r => r.DisplayName).ToArray());

			var upper = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, "Al", 10, showHidden: false, showDot: false, NaturalComparison);

			CollectionAssert.AreEqual(
				new[] { "Alpha", "alBeta", "alpha", "ALPHA2" },
				upper.Select(r => r.DisplayName).ToArray());
		}

		[TestMethod]
		public async Task GetSuggestions_RespectsLimitAndFillsWithFirstMatchSubfolders()
		{
			var first = Path.Combine(_root, "MatchA");
			Directory.CreateDirectory(first);
			Directory.CreateDirectory(Path.Combine(_root, "MatchB"));
			for (var i = 1; i <= 12; i++)
				Directory.CreateDirectory(Path.Combine(first, $"Sub{i}"));

			var results = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, "Match", 5, showHidden: false, showDot: false, NaturalComparison);

			CollectionAssert.AreEqual(
				new[] { "MatchA", "MatchB", "MatchA/Sub1", "MatchA/Sub2", "MatchA/Sub3" },
				results.Select(r => r.DisplayName).ToArray());

			for (var i = 3; i <= 12; i++)
				Directory.CreateDirectory(Path.Combine(_root, $"Match{i}"));

			var capped = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, "Match", 10, showHidden: false, showDot: false, NaturalComparison);

			Assert.AreEqual(10, capped.Count);
			Assert.IsTrue(capped.All(r => !r.DisplayName.Contains('/')));
		}

		[TestMethod]
		public async Task GetSuggestions_DotFoldersFollowSettingsUnlessDotIsTyped()
		{
			var dotFolder = Path.Combine(_root, ".config");
			Directory.CreateDirectory(dotFolder);
			Directory.CreateDirectory(Path.Combine(dotFolder, "visible"));
			Directory.CreateDirectory(Path.Combine(dotFolder, ".secret"));
			Directory.CreateDirectory(Path.Combine(_root, "plain"));

			var hidden = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, string.Empty, 10, showHidden: false, showDot: false, NaturalComparison);
			CollectionAssert.AreEqual(new[] { "plain" }, hidden.Select(r => r.DisplayName).ToArray());

			var shownBySetting = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, string.Empty, 10, showHidden: false, showDot: true, NaturalComparison);
			CollectionAssert.AreEqual(new[] { ".config", "plain", ".config/.secret", ".config/visible" }, shownBySetting.Select(r => r.DisplayName).ToArray());

			var shownByDotPrefix = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, ".", 10, showHidden: false, showDot: false, NaturalComparison);
			CollectionAssert.AreEqual(new[] { ".config", ".config/visible" }, shownByDotPrefix.Select(r => r.DisplayName).ToArray());
		}

		[TestMethod]
		public async Task GetSuggestions_HandlesSymlinksSpacesEmojiAndMissingFolder()
		{
			var targetDir = Path.Combine(_root, "My Target 📁");
			var targetFile = Path.Combine(_root, "file.txt");
			Directory.CreateDirectory(targetDir);
			File.WriteAllText(targetFile, "x");
			File.CreateSymbolicLink(Path.Combine(_root, "Link Dir"), targetDir);
			File.CreateSymbolicLink(Path.Combine(_root, "Link File"), targetFile);
			File.CreateSymbolicLink(Path.Combine(_root, "Link Broken"), "does-not-exist");

			var results = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, string.Empty, 10, showHidden: false, showDot: false, NaturalComparison);
			CollectionAssert.AreEqual(new[] { "Link Dir", "My Target 📁" }, results.Select(r => r.DisplayName).ToArray());

			var emoji = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, _root, "My Target ", 10, showHidden: false, showDot: false, NaturalComparison);
			CollectionAssert.AreEqual(new[] { "My Target 📁" }, emoji.Select(r => r.DisplayName).ToArray());

			var missing = await PathSuggestions.GetSuggestionsAsync(
				_enumerator, Path.Combine(_root, "nope"), "a", 10, showHidden: false, showDot: false, NaturalComparison);
			Assert.AreEqual(0, missing.Count);
		}

		[TestMethod]
		public async Task GetSuggestions_UnreadableFolderReturnsEmpty()
		{
			if (Environment.UserName == "root")
				Assert.Inconclusive("root ignores permissions");

			var locked = Path.Combine(_root, "locked");
			Directory.CreateDirectory(locked);
			Directory.CreateDirectory(Path.Combine(locked, "inner"));
			File.SetUnixFileMode(locked, UnixFileMode.None);
			try
			{
				var results = await PathSuggestions.GetSuggestionsAsync(
					_enumerator, locked, string.Empty, 10, showHidden: false, showDot: false, NaturalComparison);
				Assert.AreEqual(0, results.Count);
			}
			finally
			{
				File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
			}
		}

		[TestMethod]
		public async Task GetSuggestions_MatchesDecomposedAndComposedAccents()
		{
			var decomposed = "cafe\u0301";
			var composed = "caf\u00e9";
			var enumerator = new NamedEnumerator([decomposed]);

			var exact = await PathSuggestions.GetSuggestionsAsync(
				enumerator, "/accents", composed, 10, showHidden: false, showDot: false, NaturalComparison);
			CollectionAssert.AreEqual(new[] { decomposed }, exact.Select(r => r.DisplayName).ToArray());

			var fold = await PathSuggestions.GetSuggestionsAsync(
				enumerator, "/accents", "CAF\u00c9", 10, showHidden: false, showDot: false, NaturalComparison);
			CollectionAssert.AreEqual(new[] { decomposed }, fold.Select(r => r.DisplayName).ToArray());
		}

		[TestMethod]
		public async Task GetSuggestions_FindsMatchPast4096AndStopsEarlyOnCancellation()
		{
			var huge = new CountingEnumerator(5_000, matchNameAt: 4_900, matchName: "late-target");
			var results = await PathSuggestions.GetSuggestionsAsync(
				huge, "/huge", "late-", 10, showHidden: false, showDot: false, NaturalComparison);

			CollectionAssert.AreEqual(new[] { "late-target" }, results.Select(r => r.DisplayName).ToArray());

			using var cts = new CancellationTokenSource();
			var cancelling = new CountingEnumerator(100_000, cancelAfter: 25, cts: cts);
			await Assert.ThrowsExactlyAsync<OperationCanceledException>(() =>
				PathSuggestions.GetSuggestionsAsync(
					cancelling, "/huge", "dir", 10, showHidden: false, showDot: false, NaturalComparison, cts.Token));
			Assert.IsLessThanOrEqualTo(26, cancelling.Yielded);
		}

		private sealed class NamedEnumerator(IReadOnlyList<string> names) : IFileSystemEnumerator
		{
			public async IAsyncEnumerable<FileSystemEntryInfo> EnumerateAsync(
				string folderPath,
				FileSystemEnumerationOptions? options = null,
				[EnumeratorCancellation] CancellationToken cancellationToken = default)
			{
				await Task.Yield();
				if (folderPath != "/accents")
					yield break;

				foreach (var name in names)
				{
					cancellationToken.ThrowIfCancellationRequested();
					yield return new FileSystemEntryInfo(
						name,
						$"{folderPath}/{name}",
						IsDirectory: true,
						IsSymlink: false,
						IsBrokenSymlink: false,
						LinkTarget: null,
						IsHidden: false,
						IsReadOnly: false,
						Length: 0,
						DateTime.UnixEpoch,
						DateTime.UnixEpoch,
						DateTime.UnixEpoch,
						FileAttributes.Directory,
						UnixMode: null);
				}
			}

			public IAsyncEnumerable<IReadOnlyList<FileSystemEntryInfo>> EnumerateBatchesAsync(
				string folderPath,
				FileSystemEnumerationOptions? options = null,
				CancellationToken cancellationToken = default)
				=> throw new NotSupportedException();
		}

		private sealed class CountingEnumerator(
			int totalEntries,
			int cancelAfter = int.MaxValue,
			CancellationTokenSource? cts = null,
			int matchNameAt = -1,
			string? matchName = null) : IFileSystemEnumerator
		{
			public int Yielded { get; private set; }

			public async IAsyncEnumerable<FileSystemEntryInfo> EnumerateAsync(
				string folderPath,
				FileSystemEnumerationOptions? options = null,
				[EnumeratorCancellation] CancellationToken cancellationToken = default)
			{
				await Task.Yield();
				if (folderPath != "/huge")
					yield break;

				for (var i = 0; i < totalEntries; i++)
				{
					cancellationToken.ThrowIfCancellationRequested();
					Yielded++;
					if (Yielded == cancelAfter)
						cts?.Cancel();

					var name = i == matchNameAt && matchName is not null ? matchName : $"dir{i:D6}";
					yield return new FileSystemEntryInfo(
						name,
						$"{folderPath}/{name}",
						IsDirectory: true,
						IsSymlink: false,
						IsBrokenSymlink: false,
						LinkTarget: null,
						IsHidden: false,
						IsReadOnly: false,
						Length: 0,
						DateTime.UnixEpoch,
						DateTime.UnixEpoch,
						DateTime.UnixEpoch,
						FileAttributes.Directory,
						UnixMode: null);
				}
			}

			public IAsyncEnumerable<IReadOnlyList<FileSystemEntryInfo>> EnumerateBatchesAsync(
				string folderPath,
				FileSystemEnumerationOptions? options = null,
				CancellationToken cancellationToken = default)
				=> throw new NotSupportedException();
		}
	}
}
