// Copyright (c) Files Community
// Licensed under the MIT License.

using Files.App.Utils.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Files.Platform.Tests.Thumbnails
{
	[TestClass]
	public sealed class MacOSIconCacheTests
	{
		[TestMethod]
		public void ReturnOnlyIfCachedMiss_IsNotStored()
		{
			var cache = new MacOSIconCache();
			byte[] thumbnail = [1, 2, 3];

			Assert.IsFalse(cache.TryGet("/tmp/a.png", 96, iconOnly: false, 100, out _));
			cache.Set("/tmp/a.png", 96, iconOnly: false, 100, null, returnOnlyIfCached: true);
			Assert.AreEqual(0, cache.Count);

			Assert.IsFalse(cache.TryGet("/tmp/a.png", 96, iconOnly: false, 100, out _));
			cache.Set("/tmp/a.png", 96, iconOnly: false, 100, thumbnail, returnOnlyIfCached: false);

			Assert.IsTrue(cache.TryGet("/tmp/a.png", 96, iconOnly: false, 100, out var cached));
			CollectionAssert.AreEqual(thumbnail, cached);
		}

		[TestMethod]
		public void LoadThumbnailSequence_IconOnlyDoesNotShadowThumbnail()
		{
			// Matches ShellViewModel.LoadThumbnailAsync:
			// (a) ReturnThumbnailOnly | ReturnOnlyIfCached
			// (b) ReturnIconOnly
			// (c) ReturnThumbnailOnly
			var cache = new MacOSIconCache();
			byte[] icon = [10, 11];
			byte[] thumbnail = [20, 21, 22];

			// (a) cached thumbnail lookup misses and is not stored
			Assert.IsFalse(cache.TryGet("/tmp/clip.mp4", 96, iconOnly: false, 100, out _));
			cache.Set("/tmp/clip.mp4", 96, iconOnly: false, 100, null, returnOnlyIfCached: true);
			Assert.AreEqual(0, cache.Count);

			// (b) icon-only lookup stores the plain icon in its own slot
			Assert.IsFalse(cache.TryGet("/tmp/clip.mp4", 96, iconOnly: true, 100, out _));
			cache.Set("/tmp/clip.mp4", 96, iconOnly: true, 100, icon, returnOnlyIfCached: false);

			// (c) thumbnail lookup must still miss so the thumbnail is generated
			Assert.IsFalse(cache.TryGet("/tmp/clip.mp4", 96, iconOnly: false, 100, out _));
			cache.Set("/tmp/clip.mp4", 96, iconOnly: false, 100, thumbnail, returnOnlyIfCached: false);

			Assert.AreEqual(2, cache.Count);
			Assert.IsTrue(cache.TryGet("/tmp/clip.mp4", 96, iconOnly: true, 100, out var cachedIcon));
			Assert.IsTrue(cache.TryGet("/tmp/clip.mp4", 96, iconOnly: false, 100, out var cachedThumbnail));
			CollectionAssert.AreEqual(icon, cachedIcon);
			CollectionAssert.AreEqual(thumbnail, cachedThumbnail);
		}

		[TestMethod]
		public void ModifiedTimeChange_InvalidatesAndReplacesInPlace()
		{
			var cache = new MacOSIconCache();
			byte[] oldBytes = [1, 2, 3];
			byte[] newBytes = [4, 5, 6];

			cache.Set("/tmp/photo.jpg", 128, iconOnly: false, 100, oldBytes, returnOnlyIfCached: false);
			Assert.AreEqual(1, cache.Count);

			Assert.IsFalse(cache.TryGet("/tmp/photo.jpg", 128, iconOnly: false, 200, out var stale));
			Assert.IsNull(stale);

			cache.Set("/tmp/photo.jpg", 128, iconOnly: false, 200, newBytes, returnOnlyIfCached: false);
			Assert.AreEqual(1, cache.Count);

			Assert.IsTrue(cache.TryGet("/tmp/photo.jpg", 128, iconOnly: false, 200, out var updated));
			CollectionAssert.AreEqual(newBytes, updated);
		}

		[TestMethod]
		public void NonCachedNull_IsCachedUntilModifiedTimeChanges()
		{
			var cache = new MacOSIconCache();

			cache.Set("/tmp/broken.png", 96, iconOnly: false, 100, null, returnOnlyIfCached: false);
			Assert.IsTrue(cache.TryGet("/tmp/broken.png", 96, iconOnly: false, 100, out var cached));
			Assert.IsNull(cached);

			Assert.IsFalse(cache.TryGet("/tmp/broken.png", 96, iconOnly: false, 101, out _));
		}

		[TestMethod]
		public void DifferentSizes_AreCachedIndependently()
		{
			var cache = new MacOSIconCache();
			byte[] small = [1];
			byte[] large = [2, 2];

			cache.Set("/tmp/a.png", 48, iconOnly: false, 100, small, returnOnlyIfCached: false);
			cache.Set("/tmp/a.png", 128, iconOnly: false, 100, large, returnOnlyIfCached: false);

			Assert.AreEqual(2, cache.Count);
			Assert.IsTrue(cache.TryGet("/tmp/a.png", 48, iconOnly: false, 100, out var cachedSmall));
			Assert.IsTrue(cache.TryGet("/tmp/a.png", 128, iconOnly: false, 100, out var cachedLarge));
			CollectionAssert.AreEqual(small, cachedSmall);
			CollectionAssert.AreEqual(large, cachedLarge);
		}
	}
}
