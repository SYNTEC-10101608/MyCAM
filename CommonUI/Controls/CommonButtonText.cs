namespace CommonUI.Controls
{
	/// <summary>
	/// Button texts shared by all dialogs, taken from the common language file.
	/// </summary>
	public enum CommonButtonText
	{
		/// <summary>Not a shared text: the button uses its own language ID.</summary>
		None,

		/// <summary>OK.</summary>
		Confirm,

		/// <summary>Cancel.</summary>
		Cancel,

		/// <summary>Reset.</summary>
		Reset,

		/// <summary>Preview.</summary>
		Preview,

		/// <summary>Close.</summary>
		Close,

		/// <summary>
		/// Done. Only the shared text: what the button does is up to its dialog, e.g. end an edit that keeps every
		/// change as it is made, or commit a flow and end it.
		/// </summary>
		Complete
	}
}
