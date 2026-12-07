using System;
using System.Collections.Generic;
using OCC.TopoDS;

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
		/// <param name="isHostShape">Whether a picked shape belongs to the selection the action runs beside the shared
		/// one, e.g. a path point; null for none. While set, a canvas pick hitting no path also keeps the selection,
		/// see <see cref="HasHostShape"/>.</param>
		public SelectionConstraint( Func<string, bool> isSelectable, bool isSingleSelect,
			IEnumerable<string> unpickableIDList = null, Func<TopoDS_Shape, bool> isHostShape = null )
		{
			m_IsHostShape = isHostShape;
			m_IsSelectable = isSelectable;
			IsSingleSelect = isSingleSelect;
			UnpickableIDSet = new HashSet<string>( unpickableIDList ?? new string[ 0 ] );
		}

		/// <summary>
		/// Only one path can be selected on the tree and the canvas; paths already selected stay selected.
		/// </summary>
		public bool IsSingleSelect
		{
			get;
		}

		/// <summary>
		/// Paths deactivated on the canvas; they can still be selected on the tree.
		/// </summary>
		public IReadOnlyCollection<string> UnpickableIDSet
		{
			get;
		}

		/// <summary>
		/// Whether the path may join the selection on the tree and the canvas; a rejected path is deactivated on the
		/// canvas and its selection on the tree is refused.
		/// </summary>
		public bool IsSelectable( string szPathID )
		{
			return m_IsSelectable == null || m_IsSelectable( szPathID );
		}

		/// <summary>
		/// Whether the action offers shapes of its own to pick; a canvas pick hitting no path, a blank spot or a part,
		/// then leaves the selection as it is, since missing such a shape is rarely meant to clear the selection.
		/// </summary>
		public bool HasHostShape => m_IsHostShape != null;

		/// <summary>
		/// Whether a picked shape belongs to the action's own selection rather than to the shared one.
		/// </summary>
		public bool IsHostShape( TopoDS_Shape shape )
		{
			return m_IsHostShape != null && m_IsHostShape( shape );
		}

		readonly Func<string, bool> m_IsSelectable;
		readonly Func<TopoDS_Shape, bool> m_IsHostShape;
	}
}
