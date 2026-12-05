using System;
using System.Collections.Generic;

namespace MyCAM.Editor
{
	/// <summary>
	/// What a running action allows the shared path selection to do; applying one never changes the current selection.
	/// </summary>
	internal sealed class SelectionConstraint
	{
		/// <param name="isSelectable">Whether a path may join the selection; null allows every path.</param>
		/// <param name="isSingleSelect">Allow only one selected path.</param>
		/// <param name="unpickableIDList">Paths that cannot be picked on the canvas but keep their selection, e.g.
		/// the path whose points are being edited; null for none.</param>
		public SelectionConstraint( Func<string, bool> isSelectable, bool isSingleSelect,
			IEnumerable<string> unpickableIDList = null )
		{
			m_IsSelectable = isSelectable;
			IsSingleSelect = isSingleSelect;
			UnpickableIDSet = new HashSet<string>( unpickableIDList ?? new string[ 0 ] );
		}

		public bool IsSingleSelect
		{
			get;
		}

		public IReadOnlyCollection<string> UnpickableIDSet
		{
			get;
		}

		public bool IsSelectable( string szPathID )
		{
			return m_IsSelectable == null || m_IsSelectable( szPathID );
		}

		readonly Func<string, bool> m_IsSelectable;
	}
}
