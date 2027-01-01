// Copyright (c) Files Community
// Licensed under the MIT License.

using System;
using System.Buffers.Binary;

namespace Files.App.Utils.Storage
{
	/// <summary>
	/// Inspects cached PNG thumbnails to avoid redundant regeneration requests.
	/// </summary>
	public static class ThumbnailPngSize
	{
		private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

		/// <summary>
		/// Computes the pixel target size requested from the desktop thumbnailer for the given DPI scale.
		/// </summary>
		public static uint GetTargetSize(uint requestedSize, float dpi)
		{
			var scaledSize = requestedSize * dpi;
			if (float.IsNaN(scaledSize) || scaledSize <= 1f)
				return 1u;
			if (scaledSize >= 1024f)
				return 1024u;

			return (uint)Math.Ceiling(scaledSize);
		}

		/// <summary>
		/// Gets whether a cached PNG thumbnail already meets or exceeds the target pixel size.
		/// </summary>
		public static bool IsFullSize(ReadOnlySpan<byte> thumbnail, uint requestedSize, float dpi)
		{
			// PNG stores big-endian width and height in the IHDR chunk at offsets 16 and 20.
			if (thumbnail.Length < 24 || !thumbnail[..8].SequenceEqual(PngSignature))
				return false;

			var width = BinaryPrimitives.ReadUInt32BigEndian(thumbnail.Slice(16, 4));
			var height = BinaryPrimitives.ReadUInt32BigEndian(thumbnail.Slice(20, 4));
			return Math.Max(width, height) >= GetTargetSize(requestedSize, dpi);
		}

		/// <summary>
		/// Gets whether a follow-up non-cached thumbnail request is needed after a cache lookup.
		/// </summary>
		public static bool ShouldFetchNonCachedThumbnail(byte[]? cachedThumbnail, bool isImageFile, uint requestedSize, float dpi)
			=> cachedThumbnail is null || !isImageFile || !IsFullSize(cachedThumbnail, requestedSize, dpi);
	}
}
