// Copyright (c) Files Community
// Licensed under the MIT License.

namespace Files.App.ViewModels.Previews
{
	public enum PreviewSelectionDecision
	{
		Delay,
		ShowImmediately,
		SuppressDuplicate,
	}

	/// <summary>
	/// Distinguishes a settled selection (shown immediately) from rapid changes (debounced)
	/// and suppresses duplicate Folder notifications fired immediately after SelectedItem.
	/// </summary>
	public sealed class PreviewSelectionGate
	{
		public const int DelayMs = 100;

		private long lastChangeTime;
		private object? lastImmediateItem;
		private bool hasPreviousChange;

		public PreviewSelectionDecision Evaluate(long nowMs, object? selectedItem, bool isSelectedItemChange)
		{
			var isSelectionSettled = !hasPreviousChange || nowMs - lastChangeTime >= DelayMs;
			var isImmediate = isSelectionSettled && selectedItem is not null && isSelectedItemChange;
			var followsImmediateUpdate = !isImmediate && !isSelectionSettled && selectedItem is not null && ReferenceEquals(selectedItem, lastImmediateItem);

			hasPreviousChange = true;
			lastChangeTime = nowMs;
			lastImmediateItem = isImmediate ? selectedItem : null;

			if (followsImmediateUpdate)
				return PreviewSelectionDecision.SuppressDuplicate;

			return isImmediate ? PreviewSelectionDecision.ShowImmediately : PreviewSelectionDecision.Delay;
		}
	}
}
