// Copyright (c) Files Community
// Licensed under the MIT License.

using System;

namespace Files.App.Utils.Git
{
	internal static class GitRemoteUrl
	{
		// Only GitHub remotes use the saved GitHub sign-in
		internal static bool IsGitHubUrl(string? url)
			=> Uri.TryCreate(url, UriKind.Absolute, out var uri)
				&& uri.Scheme == Uri.UriSchemeHttps
				&& uri.IsDefaultPort
				&& uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase);
	}
}
