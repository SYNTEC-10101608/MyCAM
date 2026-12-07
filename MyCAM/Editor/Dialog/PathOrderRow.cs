namespace MyCAM.Editor.Dialog
{
	/// <summary>
	/// What the path order list shows of one path; the rows are in the path order.
	/// </summary>
	internal class PathOrderRow
	{
		/// <summary>
		/// Create the row of a path.
		/// </summary>
		/// <param name="nTechLayer">Tech layer of the path.</param>
		/// <param name="isProcess">Whether the path is machined.</param>
		public PathOrderRow( int nTechLayer, bool isProcess )
		{
			TechLayer = nTechLayer;
			IsProcess = isProcess;
		}

		/// <summary>
		/// Tech layer of the path.
		/// </summary>
		public int TechLayer
		{
			get;
		}

		/// <summary>
		/// Whether the path is machined.
		/// </summary>
		public bool IsProcess
		{
			get;
		}
	}
}
