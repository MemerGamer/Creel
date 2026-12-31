// Copyright (c) Files Community
// Licensed under the MIT License.

using System;
using System.IO;
using System.Linq;
using Files.Platform.Posix.Watching;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Files.Platform.Tests.Watching
{
	[TestClass]
	public sealed class FolderListingDiffTests
	{
		private string _tempDir = null!;

		[TestInitialize]
		public void Setup()
		{
			_tempDir = Path.Combine(Path.GetTempPath(), "creel-diff-test-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(_tempDir);
		}

		[TestCleanup]
		public void Cleanup()
		{
			try
			{
				if (Directory.Exists(_tempDir))
					Directory.Delete(_tempDir, recursive: true);
			}
			catch
			{
			}
		}

		[TestMethod]
		public void DeletedFolderReturnsAllDirectListedItemsForRemoval()
		{
			var folder = Path.Combine(_tempDir, "gone");
			var fileA = Path.Combine(folder, "a.txt");
			var fileB = Path.Combine(folder, "b.txt");
			var outside = Path.Combine(_tempDir, "other.txt");

			var changed = FolderListingDiff.GetChangedPaths(folder, [fileA, fileB, outside], _ => true);

			CollectionAssert.AreEquivalent(new[] { fileA, fileB }, changed.ToArray());
		}

		[TestMethod]
		public void ExistingFolderReportsAddedAndRemovedItems()
		{
			var kept = Path.Combine(_tempDir, "kept.txt");
			var added = Path.Combine(_tempDir, "added.txt");
			var removed = Path.Combine(_tempDir, "removed.txt");
			File.WriteAllText(kept, "k");
			File.WriteAllText(added, "a");

			var changed = FolderListingDiff.GetChangedPaths(_tempDir, [kept, removed], _ => true);

			CollectionAssert.AreEquivalent(new[] { added, removed }, changed.ToArray());
		}
	}
}
