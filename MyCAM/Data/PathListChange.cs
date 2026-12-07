using System.Collections.Generic;

namespace MyCAM.Data
{
	/// <summary>
	/// The net change of the path list made by one operation; it only reports what happened to the list.
	/// </summary>
	internal class PathListChange
	{
		/// <summary>
		/// Built by the data manager from the net change of one operation; a path appears in at most one of the
		/// collections, and both ends of a replacement appear only in the replacement map.
		/// </summary>
		/// <param name="addedIDList">Paths added that replace no path, in list order.</param>
		/// <param name="removedIDList">Paths removed that no path replaces.</param>
		/// <param name="replacementMap">Removed path to the paths replacing it, the one to follow first coming first.
		/// </param>
		/// <param name="isReordered">The kept paths changed their order.</param>
		/// <param name="isReset">The whole list was replaced; the other arguments are then empty.</param>
		public PathListChange( IReadOnlyList<string> addedIDList, IReadOnlyList<string> removedIDList,
			IReadOnlyDictionary<string, IReadOnlyList<string>> replacementMap, bool isReordered, bool isReset )
		{
			Added = addedIDList;
			Removed = removedIDList;
			Replacement = replacementMap;
			IsReordered = isReordered;
			IsReset = isReset;
		}

		/// <summary>
		/// Paths new to the list that take over no removed path, in list order.
		/// </summary>
		public IReadOnlyList<string> Added
		{
			get;
		}

		/// <summary>
		/// Paths gone from the list that no other path takes over.
		/// </summary>
		public IReadOnlyList<string> Removed
		{
			get;
		}

		/// <summary>
		/// Removed path to the paths that take over its machining, in take-over order; the first one comes first.
		/// </summary>
		public IReadOnlyDictionary<string, IReadOnlyList<string>> Replacement
		{
			get;
		}

		/// <summary>
		/// The paths kept in the list are in another order.
		/// </summary>
		public bool IsReordered
		{
			get;
		}

		/// <summary>
		/// The whole list was replaced (project read, new part); the other members are empty.
		/// </summary>
		public bool IsReset
		{
			get;
		}

		/// <summary>
		/// Whether any path was added, removed or replaced; false for a pure reorder and for a reset.
		/// </summary>
		public bool HasMembershipChange
		{
			get
			{
				return Added.Count > 0 || Removed.Count > 0 || Replacement.Count > 0;
			}
		}
	}
}
