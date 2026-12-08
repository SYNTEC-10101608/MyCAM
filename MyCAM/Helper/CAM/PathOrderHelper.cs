using System.Collections.Generic;
using System.Linq;
using MyCAM.Data;
using MyCAM.Editor.Dialog;

namespace MyCAM.Helper
{
	/// <summary>
	/// Pure order calculations of the path ordering. Every reorder gathers the selected paths into one block in their
	/// current order and keeps the relative order of the other paths; the result is a new order list, and an order
	/// that cannot be moved comes back as an equal copy of the current order, so the caller writes only a changed one.
	/// </summary>
	internal static class PathOrderHelper
	{
		/// <summary>
		/// Move the selected paths to an insert position, as a drop of the dragged rows does.
		/// </summary>
		/// <param name="pathIDList">The current order.</param>
		/// <param name="selectedIDs">The paths to move.</param>
		/// <param name="nInsertIndex">0-based index in the current order of the path the block goes before; the path
		/// count for after the last path. It may be the index of a selected path: the block then goes before the first
		/// other path from that index on, or after the last path when there is none.</param>
		/// <returns>The new order; the current order when the selection is invalid or the index is out of
		/// range.</returns>
		public static List<string> MoveBlock( IReadOnlyList<string> pathIDList, IEnumerable<string> selectedIDs,
			int nInsertIndex )
		{
			if( !TryGetSelectedSet( pathIDList, selectedIDs, out HashSet<string> selectedSet ) ) {
				return new List<string>( pathIDList );
			}

			// index out of range
			if( nInsertIndex < 0 || nInsertIndex > pathIDList.Count ) {
				return new List<string>( pathIDList );
			}

			// the selected paths leave their places, so an index on one of them means the next other path
			return PlaceBlock( pathIDList, selectedSet, nInsertIndex );
		}

		/// <summary>
		/// Put the sorted paths back as one block at the position of the first of them in the current order. Only the
		/// paths in the sorted list form the block, so the caller writes the result only when the sorted list holds
		/// every path it sorted.
		/// </summary>
		/// <param name="pathIDList">The current order.</param>
		/// <param name="sortedIDList">The sorted paths, in their new order.</param>
		/// <returns>The new order; the current order when the sorted list is empty, repeats a path or has a path that
		/// is not in the current order.</returns>
		public static List<string> MergeSorted( IReadOnlyList<string> pathIDList, IReadOnlyList<string> sortedIDList )
		{
			if( sortedIDList == null
				|| !TryGetSelectedSet( pathIDList, sortedIDList, out HashSet<string> sortedSet ) ) {
				return new List<string>( pathIDList );
			}

			// a repeated path would be written twice
			if( sortedSet.Count != sortedIDList.Count ) {
				return new List<string>( pathIDList );
			}

			// the block replaces the first sorted path, the other sorted paths leave their places
			List<string> resultIDList = new List<string>();
			bool isBlockPlaced = false;
			foreach( string szPathID in pathIDList ) {
				if( sortedSet.Contains( szPathID ) == false ) {
					resultIDList.Add( szPathID );
				}
				else if( isBlockPlaced == false ) {
					resultIDList.AddRange( sortedIDList );
					isBlockPlaced = true;
				}
			}
			return resultIDList;
		}

		/// <summary>
		/// Move the selected paths before the other path right before the first of them.
		/// </summary>
		/// <param name="pathIDList">The current order.</param>
		/// <param name="selectedIDs">The paths to move.</param>
		/// <returns>The new order; the current order when the selection is invalid or no other path is before
		/// it.</returns>
		public static List<string> MoveUp( IReadOnlyList<string> pathIDList, IEnumerable<string> selectedIDs )
		{
			if( !TryGetSelectedSet( pathIDList, selectedIDs, out HashSet<string> selectedSet ) ) {
				return new List<string>( pathIDList );
			}
			int nFirstIndex = FindIndex( pathIDList, selectedSet, 0, 1, true );
			int nPreviousIndex = FindIndex( pathIDList, selectedSet, nFirstIndex, -1, false );

			// already the first one
			if( nPreviousIndex < 0 ) {
				return new List<string>( pathIDList );
			}
			return PlaceBlock( pathIDList, selectedSet, nPreviousIndex );
		}

		/// <summary>
		/// Move the selected paths after the other path right after the last of them.
		/// </summary>
		/// <param name="pathIDList">The current order.</param>
		/// <param name="selectedIDs">The paths to move.</param>
		/// <returns>The new order; the current order when the selection is invalid or no other path is after
		/// it.</returns>
		public static List<string> MoveDown( IReadOnlyList<string> pathIDList, IEnumerable<string> selectedIDs )
		{
			if( !TryGetSelectedSet( pathIDList, selectedIDs, out HashSet<string> selectedSet ) ) {
				return new List<string>( pathIDList );
			}
			int nLastIndex = FindIndex( pathIDList, selectedSet, pathIDList.Count - 1, -1, true );
			int nNextIndex = FindIndex( pathIDList, selectedSet, nLastIndex, 1, false );

			// already the last one
			if( nNextIndex < 0 ) {
				return new List<string>( pathIDList );
			}
			return PlaceBlock( pathIDList, selectedSet, nNextIndex + 1 );
		}

		/// <summary>
		/// Move the selected paths to the top.
		/// </summary>
		/// <param name="pathIDList">The current order.</param>
		/// <param name="selectedIDs">The paths to move.</param>
		/// <returns>The new order; the current order when the selection is invalid.</returns>
		public static List<string> MoveToTop( IReadOnlyList<string> pathIDList, IEnumerable<string> selectedIDs )
		{
			if( !TryGetSelectedSet( pathIDList, selectedIDs, out HashSet<string> selectedSet ) ) {
				return new List<string>( pathIDList );
			}
			return PlaceBlock( pathIDList, selectedSet, 0 );
		}

		/// <summary>
		/// Move the selected paths right after the flag path.
		/// </summary>
		/// <param name="pathIDList">The current order.</param>
		/// <param name="selectedIDs">The paths to move.</param>
		/// <param name="szFlagPathID">The flag path.</param>
		/// <returns>The new order; the current order when the selection is invalid, the flag path is not in the order
		/// or it is selected.</returns>
		public static List<string> MoveAfterFlag( IReadOnlyList<string> pathIDList, IEnumerable<string> selectedIDs,
			string szFlagPathID )
		{
			if( !TryGetSelectedSet( pathIDList, selectedIDs, out HashSet<string> selectedSet ) ) {
				return new List<string>( pathIDList );
			}
			int nFlagIndex = szFlagPathID == null ? -1 : IndexOf( pathIDList, szFlagPathID );

			// the flag path is gone or moves with the block
			if( nFlagIndex < 0 || selectedSet.Contains( szFlagPathID ) ) {
				return new List<string>( pathIDList );
			}
			return PlaceBlock( pathIDList, selectedSet, nFlagIndex + 1 );
		}

		/// <summary>
		/// The cylinder axis the sort preselects: the tube direction of the five-axis machine, Z when there is no
		/// machine data or no tube direction.
		/// </summary>
		/// <param name="machineData">The machine data, null when there is none.</param>
		/// <returns>The cylinder axis.</returns>
		public static CylinderAxisType GetCylinderAxis( IMachineDataBase machineData )
		{
			FiveAxisMachineData fiveAxisMachineData = machineData as FiveAxisMachineData;
			if( fiveAxisMachineData == null ) {
				return CylinderAxisType.Z;
			}
			switch( fiveAxisMachineData.TubeDir ) {
				case RotaryAxis.X:
					return CylinderAxisType.X;
				case RotaryAxis.Y:
					return CylinderAxisType.Y;
				case RotaryAxis.Z:
					return CylinderAxisType.Z;

				// no tube direction
				case RotaryAxis.None:
					return CylinderAxisType.Z;
				default:
					return CylinderAxisType.Z;
			}
		}

		// a valid selection has at least one path, all of them in the order
		private static bool TryGetSelectedSet( IReadOnlyList<string> pathIDList, IEnumerable<string> selectedIDs,
			out HashSet<string> selectedSet )
		{
			selectedSet = selectedIDs == null ? new HashSet<string>() : new HashSet<string>( selectedIDs );
			if( selectedSet.Count == 0 ) {
				return false;
			}
			HashSet<string> pathIDSet = new HashSet<string>( pathIDList );
			return selectedSet.IsSubsetOf( pathIDSet );
		}

		// the other paths before the insert index, the block in the current order, then the rest
		private static List<string> PlaceBlock( IReadOnlyList<string> pathIDList, HashSet<string> selectedSet,
			int nInsertIndex )
		{
			List<string> resultIDList = new List<string>();
			for( int i = 0; i < nInsertIndex; i++ ) {
				if( selectedSet.Contains( pathIDList[ i ] ) == false ) {
					resultIDList.Add( pathIDList[ i ] );
				}
			}
			resultIDList.AddRange( pathIDList.Where( szPathID => selectedSet.Contains( szPathID ) ) );
			for( int i = nInsertIndex; i < pathIDList.Count; i++ ) {
				if( selectedSet.Contains( pathIDList[ i ] ) == false ) {
					resultIDList.Add( pathIDList[ i ] );
				}
			}
			return resultIDList;
		}

		// the first index from the start index in the step direction whose path is (or is not) selected, -1 for none
		private static int FindIndex( IReadOnlyList<string> pathIDList, HashSet<string> selectedSet, int nStartIndex,
			int nStep, bool isSelected )
		{
			for( int i = nStartIndex; i >= 0 && i < pathIDList.Count; i += nStep ) {
				if( selectedSet.Contains( pathIDList[ i ] ) == isSelected ) {
					return i;
				}
			}
			return -1;
		}

		private static int IndexOf( IReadOnlyList<string> pathIDList, string szPathID )
		{
			for( int i = 0; i < pathIDList.Count; i++ ) {
				if( pathIDList[ i ] == szPathID ) {
					return i;
				}
			}
			return -1;
		}
	}
}
