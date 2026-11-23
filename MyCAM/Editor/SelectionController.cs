using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MyCAM.Editor
{
	internal static class SelectionController
	{
		internal enum SelectionMode
		{
			Replace,
			Toggle,
			Range,
			AddRange
		}

		internal enum KeyboardAction
		{
			None,
			Previous,
			Next,
			SelectAll,
			ReverseSelection
		}

		internal static SelectionMode GetMode( Keys modifiers, bool isMultiSelect )
		{
			bool isCtrl = ( modifiers & Keys.Control ) != 0;
			bool isShift = ( modifiers & Keys.Shift ) != 0;
			if( !isMultiSelect ) {
				return SelectionMode.Replace;
			}
			if( isShift ) {
				return isCtrl ? SelectionMode.AddRange : SelectionMode.Range;
			}
			return isCtrl ? SelectionMode.Toggle : SelectionMode.Replace;
		}

		internal static KeyboardAction GetKeyboardAction( Keys keyData )
		{
			if( ( keyData & Keys.Alt ) != 0 ) {
				return KeyboardAction.None;
			}
			Keys key = keyData & Keys.KeyCode;
			if( key == Keys.Up ) {
				return KeyboardAction.Previous;
			}
			if( key == Keys.Down ) {
				return KeyboardAction.Next;
			}
			if( ( keyData & Keys.Control ) != 0 ) {
				if( key == Keys.A ) {
					return KeyboardAction.SelectAll;
				}
				if( key == Keys.R ) {
					return KeyboardAction.ReverseSelection;
				}
			}
			return KeyboardAction.None;
		}

		internal static List<T> GetSelection<T>( IReadOnlyList<T> items, IReadOnlyList<T> selected, ref T anchor,
			T item, SelectionMode mode )
		{
			int nIndex = IndexOf( items, item );
			List<T> result = new List<T>( selected );
			switch( mode ) {
				case SelectionMode.Replace:
					anchor = item;
					result.Clear();
					result.Add( item );
					break;
				case SelectionMode.Toggle:
					anchor = item;
					Toggle( result, item );
					break;
				case SelectionMode.Range:
				case SelectionMode.AddRange:
					int nAnchorIndex = IndexOf( items, anchor );
					if( nAnchorIndex < 0 ) {
						nAnchorIndex = nIndex;
						anchor = item;
					}
					if( mode == SelectionMode.Range ) {
						result.Clear();
					}
					for( int i = Math.Min( nAnchorIndex, nIndex ); i <= Math.Max( nAnchorIndex, nIndex ); i++ ) {
						if( !result.Contains( items[ i ] ) ) {
							result.Add( items[ i ] );
						}
					}
					break;
				default:
					throw new ArgumentOutOfRangeException( nameof( mode ) );
			}
			return result;
		}

		internal static bool Toggle<T>( ICollection<T> selected, T item )
		{
			if( selected.Remove( item ) ) {
				return false;
			}
			selected.Add( item );
			return true;
		}

		internal static bool IsDragThresholdExceeded( Point start, Point point, Size dragSize )
		{
			Rectangle bounds = new Rectangle( start.X - dragSize.Width / 2, start.Y - dragSize.Height / 2,
				dragSize.Width, dragSize.Height );
			return !bounds.Contains( point );
		}

		internal static bool IsDropAfter( Rectangle bounds, Point point )
		{
			return point.Y >= bounds.Top + bounds.Height / 2;
		}

		internal static int GetWheelSteps( ref int nWheelDelta, int nDelta, int nLines, int nPageSize )
		{
			nWheelDelta += nDelta;
			int nNotches = nWheelDelta / WHEEL_DELTA;
			nWheelDelta %= WHEEL_DELTA;
			int nCount = nLines < 0 ? Math.Max( 1, nPageSize ) : nLines;
			return nNotches * nCount;
		}

		private static int IndexOf<T>( IReadOnlyList<T> items, T item )
		{
			for( int i = 0; i < items.Count; i++ ) {
				if( EqualityComparer<T>.Default.Equals( items[ i ], item ) ) {
					return i;
				}
			}
			return -1;
		}

		private const int WHEEL_DELTA = 120;
	}
}
