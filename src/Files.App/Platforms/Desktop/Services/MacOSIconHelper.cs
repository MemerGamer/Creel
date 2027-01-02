// Copyright (c) Files Community
// Licensed under the MIT License.

#if DESKTOP_MACOS
using Files.Platform.Abstractions.Thumbnails;
using Microsoft.Extensions.Logging;

namespace Files.App.Utils.Storage
{
	/// <summary>
	/// Resolves icon / thumbnail bytes on macOS: content thumbnails (images, PDFs, documents) first,
	/// otherwise the OS icon from <c>NSWorkspace iconForFile:</c>. Replaces <see cref="LinuxIconHelper"/>.
	/// </summary>
	internal static class MacOSIconHelper
	{
		private static readonly MacOSIconCache _cache = new();

		private static IThumbnailService Thumbnails => Ioc.Default.GetRequiredService<IThumbnailService>();

		public static async Task<byte[]?> GetIconAsync(string? path, uint size, bool isFolder, IconOptions options, CancellationToken cancellationToken = default)
		{
			try
			{
				if (string.IsNullOrEmpty(path))
					return null;

				var returnOnlyIfCached = options.HasFlag(IconOptions.ReturnOnlyIfCached);
				var iconOnly = isFolder || options.HasFlag(IconOptions.ReturnIconOnly);
				var lastWriteTimeTicks = await Task.Run(() => GetLastWriteTimeTicks(path), cancellationToken);
				if (_cache.TryGet(path, size, iconOnly, lastWriteTimeTicks, out var cached))
					return cached;

				if (returnOnlyIfCached)
					return null;

				byte[]? bytes = null;

				if (!iconOnly)
					bytes = await Task.Run(() => Thumbnails.GetThumbnailAsync(path, size, ThumbnailOptions.None, cancellationToken), cancellationToken);

				if (bytes is null)
					bytes = await Task.Run(() => Files.Platform.MacOS.MacOSFileIcon.Extract(path, (int)size), cancellationToken);

				_cache.Set(path, size, iconOnly, lastWriteTimeTicks, bytes, returnOnlyIfCached);
				return bytes;
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				App.Logger?.LogDebug(ex, "Icon lookup failed");
				return null;
			}
		}

		private static long GetLastWriteTimeTicks(string path)
		{
			try
			{
				return System.IO.File.GetLastWriteTimeUtc(path).Ticks;
			}
			catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
			{
				return 0;
			}
		}

		/// <summary>
		/// macOS icons already reflect a symbolic link's status, so there is no separate emblem.
		/// </summary>
		public static Task<byte[]?> GetOverlayAsync(string? path, uint size)
			=> Task.FromResult<byte[]?>(null);
	}
}
#endif
