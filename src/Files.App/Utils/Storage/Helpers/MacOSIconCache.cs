// Copyright (c) Files Community
// Licensed under the MIT License.

using System;
using System.Collections.Concurrent;

namespace Files.App.Utils.Storage
{
	/// <summary>
	/// Caches macOS icon and thumbnail bytes per path and size, invalidated when the file's modification time changes.
	/// </summary>
	public sealed class MacOSIconCache
	{
		private readonly ConcurrentDictionary<(string Path, uint Size), (long LastWriteTimeTicks, byte[]? Bytes)> _entries = new();

		public int Count => _entries.Count;

		public bool TryGet(string path, uint size, long lastWriteTimeTicks, out byte[]? bytes)
		{
			if (_entries.TryGetValue((path, size), out var entry) && entry.LastWriteTimeTicks == lastWriteTimeTicks)
			{
				bytes = entry.Bytes;
				return true;
			}

			bytes = null;
			return false;
		}

		public void Set(string path, uint size, long lastWriteTimeTicks, byte[]? bytes, bool returnOnlyIfCached)
		{
			if (returnOnlyIfCached)
				return;

			// Replace the entry for (path, size) in place so repeated edits do not grow the cache
			_entries[(path, size)] = (lastWriteTimeTicks, bytes);
		}
	}
}
