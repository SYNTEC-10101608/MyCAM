namespace MyCAM.Editor
{
	/// <summary>
	/// How many selected paths a CAM entry works on.
	/// </summary>
	internal enum EPathSelectionMode
	{
		/// <summary>Does not depend on the selected paths.</summary>
		None,

		/// <summary>Exactly one path.</summary>
		Single,

		/// <summary>One or more paths.</summary>
		Multi,
	}
}
