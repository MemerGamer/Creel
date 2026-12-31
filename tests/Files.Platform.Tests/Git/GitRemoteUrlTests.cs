// Copyright (c) Files Community
// Licensed under the MIT License.

using Files.App.Utils.Git;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Files.Platform.Tests.Git
{
	[TestClass]
	public sealed class GitRemoteUrlTests
	{
		[TestMethod]
		[DataRow("https://github.com/x/y.git")]
		[DataRow("https://GITHUB.COM/x/y.git")]
		[DataRow("https://github.com:443/x/y.git")]
		public void GitHubHttpsUrlsAreAccepted(string url)
			=> Assert.IsTrue(GitRemoteUrl.IsGitHubUrl(url));

		[TestMethod]
		[DataRow("http://github.com/x/y.git")]
		[DataRow("https://github.com:8443/x/y.git")]
		[DataRow("https://github.com.evil.example/x/y.git")]
		[DataRow("https://evilgithub.com/x/y.git")]
		[DataRow("https://github.com@evil.example/")]
		[DataRow("git@github.com:x/y.git")]
		[DataRow("")]
		[DataRow(null)]
		public void NonGitHubAndNonDefaultHttpsUrlsAreRejected(string? url)
			=> Assert.IsFalse(GitRemoteUrl.IsGitHubUrl(url));
	}
}
