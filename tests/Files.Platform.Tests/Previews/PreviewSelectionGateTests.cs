// Copyright (c) Files Community
// Licensed under the MIT License.

using Files.App.ViewModels.Previews;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Files.Platform.Tests.Previews
{
	[TestClass]
	public sealed class PreviewSelectionGateTests
	{
		[TestMethod]
		public void FirstSelectionAtBootTickZero_ShowsImmediately()
		{
			var gate = new PreviewSelectionGate();
			var item = new object();

			Assert.AreEqual(PreviewSelectionDecision.ShowImmediately, gate.Evaluate(0, item, isSelectedItemChange: true));
		}

		[TestMethod]
		public void RapidSelectionChanges_DebounceAfterFirstAndSuppressImmediateFolderFollowUp()
		{
			var gate = new PreviewSelectionGate();
			var a = new object();
			var b = new object();
			var c = new object();

			int delayed = 0;
			int suppressed = 0;
			int immediate = 0;

			void Record(PreviewSelectionDecision d)
			{
				if (d == PreviewSelectionDecision.Delay) delayed++;
				else if (d == PreviewSelectionDecision.SuppressDuplicate) suppressed++;
				else immediate++;
			}

			// First selection after a pause shows immediately; Folder fired right after for the same item is suppressed.
			Record(gate.Evaluate(1000, a, isSelectedItemChange: true));
			Record(gate.Evaluate(1020, a, isSelectedItemChange: false));

			// Rapid arrow-key movement (< 100ms apart) waits to settle.
			Record(gate.Evaluate(1050, b, isSelectedItemChange: true));
			Record(gate.Evaluate(1090, c, isSelectedItemChange: true));

			// After a pause >= 100ms, the next selection shows immediately again.
			Record(gate.Evaluate(1200, a, isSelectedItemChange: true));

			Assert.AreEqual(2, immediate);
			Assert.AreEqual(1, suppressed);
			Assert.AreEqual(2, delayed);
		}

		[TestMethod]
		public void NullSelectionAndSettledFolderChange_AlwaysDelay()
		{
			var gate = new PreviewSelectionGate();
			var item = new object();

			Assert.AreEqual(PreviewSelectionDecision.Delay, gate.Evaluate(500, null, isSelectedItemChange: true));
			Assert.AreEqual(PreviewSelectionDecision.Delay, gate.Evaluate(1000, item, isSelectedItemChange: false));
		}

		[TestMethod]
		public void ExactDelayBoundary_DelaysAt99MsAndShowsImmediatelyAt100Ms()
		{
			var gate = new PreviewSelectionGate();
			var a = new object();
			var b = new object();

			Assert.AreEqual(PreviewSelectionDecision.ShowImmediately, gate.Evaluate(1000, a, isSelectedItemChange: true));
			Assert.AreEqual(PreviewSelectionDecision.Delay, gate.Evaluate(1099, b, isSelectedItemChange: true));
			Assert.AreEqual(PreviewSelectionDecision.ShowImmediately, gate.Evaluate(1199, a, isSelectedItemChange: true));
		}
	}
}
