using System.Collections.Generic;

namespace MyCAM.Data
{
	/// <summary>
	/// The net change of the path list made by one operation; it only reports what happened to the list.
	/// </summary>
	internal class PathListChange
	{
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
		/// Whether any path was added, removed or replaced.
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
