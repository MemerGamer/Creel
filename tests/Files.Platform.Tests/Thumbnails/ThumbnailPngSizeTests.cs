// Copyright (c) Files Community
// Licensed under the MIT License.

using Files.App.Utils.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Buffers.Binary;

namespace Files.Platform.Tests.Thumbnails
{
	[TestClass]
	public sealed class ThumbnailPngSizeTests
	{
		private static byte[] MakePngHeader(uint width, uint height)
		{
			var bytes = new byte[24];
			byte[] sig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
			sig.CopyTo(bytes, 0);
			BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(16, 4), width);
			BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20, 4), height);
			return bytes;
		}

		[TestMethod]
		public void ShouldFetchNonCachedThumbnail_SkipsSecondFetchForFullSizeCachedImages()
		{
			// 5 cached landscape/portrait images at 1x and 2x DPI: 1 cache lookup each, 0 follow-up fetches
			(uint W, uint H, uint Req, float Dpi)[] cases =
			[
				(128, 72, 96, 1f),
				(72, 128, 96, 1f),
				(96, 96, 96, 1f),
				(256, 144, 96, 2f),
				(1024, 512, 600, 2f),
			];

			int followUpFetches = 0;
			foreach (var c in cases)
			{
				var cached = MakePngHeader(c.W, c.H);
				Assert.IsTrue(ThumbnailPngSize.IsFullSize(cached, c.Req, c.Dpi));
				if (ThumbnailPngSize.ShouldFetchNonCachedThumbnail(cached, isImageFile: true, c.Req, c.Dpi))
					followUpFetches++;
			}

			Assert.AreEqual(0, followUpFetches);
		}

		[TestMethod]
		public void ShouldFetchNonCachedThumbnail_FetchesWhenUndersizedNonImageNullOrInvalid()
		{
			Assert.IsTrue(ThumbnailPngSize.ShouldFetchNonCachedThumbnail(null, isImageFile: true, 96, 1f));
			Assert.IsTrue(ThumbnailPngSize.ShouldFetchNonCachedThumbnail(MakePngHeader(256, 256), isImageFile: false, 96, 1f));
			Assert.IsTrue(ThumbnailPngSize.ShouldFetchNonCachedThumbnail(MakePngHeader(95, 64), isImageFile: true, 96, 1f));
			Assert.IsTrue(ThumbnailPngSize.ShouldFetchNonCachedThumbnail(MakePngHeader(128, 96), isImageFile: true, 96, 2f));
			Assert.IsTrue(ThumbnailPngSize.ShouldFetchNonCachedThumbnail(new byte[10], isImageFile: true, 96, 1f));
			Assert.IsTrue(ThumbnailPngSize.ShouldFetchNonCachedThumbnail(new byte[24], isImageFile: true, 96, 1f));
		}

		[TestMethod]
		public void GetTargetSize_ClampsAndHandlesInvalidDpi()
		{
			Assert.AreEqual(1u, ThumbnailPngSize.GetTargetSize(0, 1f));
			Assert.AreEqual(1u, ThumbnailPngSize.GetTargetSize(96, 0f));
			Assert.AreEqual(1u, ThumbnailPngSize.GetTargetSize(96, float.NaN));
			Assert.AreEqual(144u, ThumbnailPngSize.GetTargetSize(96, 1.5f));
			Assert.AreEqual(1024u, ThumbnailPngSize.GetTargetSize(600, 2f));
		}
	}
}
