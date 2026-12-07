namespace MyCAM.Editor
{
	/// <summary>
	/// Why an entry did not run.
	/// </summary>
	internal enum EEntryHint
	{
		/// <summary>The entry needs a selection.</summary>
		SelectFirst,

		/// <summary>The entry works on one object and several are selected.</summary>
		SingleOnly,

		/// <summary>A selected object is not supported by the entry.</summary>
		Unsupported,
	}
}
