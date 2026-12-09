using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CommonUI.Theme;

namespace CommonUI.Controls
{
	/// <summary>
	/// Tree view with multi selection by <see cref="SelectionRule"/> (click and arrow keys with Ctrl / Shift, Ctrl+A,
	/// Ctrl+R) and selection highlight in the theme color.
	/// </summary>
	public class MultiSelectTreeView : TreeView
	{
		/// <summary>
		/// Selected nodes in the order they were selected.
		/// </summary>
		[Browsable( false )]
		public IReadOnlyList<TreeNode> SelectedNodes => m_SelectedNodes.AsReadOnly();

		/// <summary>
		/// Occurs when the selected nodes change.
		/// </summary>
		public event EventHandler SelectionChanged;

		/// <summary>
		/// Occurs when a node is double clicked.
		/// </summary>
		public event TreeNodeMouseClickEventHandler NodeDoubleClicked;

		/// <summary>
		/// True to allow selecting more than one node; false makes every click a single selection.
		/// </summary>
		public bool isAllowMultiSelect
		{
			get; set;
		} = true;

		/// <summary>
		/// Create the tree view; nodes never collapse.
		/// </summary>
		public MultiSelectTreeView()
		{
			// appearance of the theme
			BorderStyle = BorderStyle.FixedSingle;
			ForeColor = ThemeColors.TEXT;

			// enable keyboard support
			this.HideSelection = false;

			// ensure no built-in selected node (we manage highlighting ourselves)
			base.SelectedNode = null;

			// subscribe to key down
			this.KeyDown += MultiSelectTreeView_KeyDown;

			// avoid collapse
			this.BeforeCollapse += MultiSelectTreeView_BeforeCollapse;

			// subscribe to double click
			this.NodeMouseDoubleClick += MultiSelectTreeView_NodeMouseDoubleClick;
		}

		/// <summary>
		/// Select the unselected nodes and unselect the selected ones (multi selection only).
		/// </summary>
		public void ReverseSelection()
		{
			// single selection changes nothing and raises no event
			if( isAllowMultiSelect == false ) {
				return;
			}
			List<TreeNode> itemList = GetItemList();
			SelectionRule.State newState =
				SelectionRule.Reverse( itemList.Count, GetState( itemList ), isAllowMultiSelect );
			ApplyState( itemList, newState );
		}

		/// <summary>
		/// Add the node to the selection; it becomes the anchor of Shift selection unless Shift is pressed, and the
		/// node the arrow keys move from.
		/// </summary>
		/// <param name="node">Node to select; null is ignored.</param>
		public void SelectNode( TreeNode node )
		{
			if( node == null ) {
				return;
			}
			if( m_SelectedNodes.Contains( node ) ) {
				return;
			}
			m_SelectedNodes.Add( node );
			HighlightNode( node, true );
			m_CurrentNode = node;

			// only set anchor when shift is not pressed
			if( ( ModifierKeys & Keys.Shift ) != Keys.Shift ) {
				m_AnchorNode = node;
			}
			OnSelectionChanged();
		}

		/// <summary>
		/// Remove the node from the selection.
		/// </summary>
		/// <param name="node">Node to unselect; null is ignored.</param>
		public void UnselectNode( TreeNode node )
		{
			if( node == null ) {
				return;
			}
			if( m_SelectedNodes.Remove( node ) ) {
				HighlightNode( node, false );

				// the arrow keys move from the last selected node, as after any selection set by code
				if( node == m_CurrentNode ) {
					m_CurrentNode = m_SelectedNodes.LastOrDefault();
				}
				OnSelectionChanged();
			}
		}

		/// <summary>
		/// Unselect all nodes.
		/// </summary>
		public void ClearSelection()
		{
			if( m_SelectedNodes.Count == 0 ) {
				return;
			}
			foreach( TreeNode node in m_SelectedNodes ) {
				HighlightNode( node, false );
			}
			m_SelectedNodes.Clear();

			// without a selection the arrow keys start from the first visible node
			m_CurrentNode = null;
			OnSelectionChanged();
		}

		/// <summary>
		/// Select all nodes (multi selection only).
		/// </summary>
		public void SelectAll()
		{
			// single selection changes nothing and raises no event
			if( isAllowMultiSelect == false ) {
				return;
			}
			List<TreeNode> itemList = GetItemList();
			SelectionRule.State newState =
				SelectionRule.SelectAll( itemList.Count, GetState( itemList ), isAllowMultiSelect );
			ApplyState( itemList, newState );
		}

		protected override void OnBeforeSelect( TreeViewCancelEventArgs e )
		{
			// cancel built-in selection – we manage selection manually
			e.Cancel = true;
			base.OnBeforeSelect( e );
		}

		protected override void OnAfterSelect( TreeViewEventArgs e )
		{
			// prevent built-in selection highlight
			base.OnAfterSelect( e );
		}

		protected override void OnMouseDown( MouseEventArgs e )
		{
			TreeNode node = this.GetNodeAt( e.Location );
			if( node == null ) {
				base.OnMouseDown( e );
				return;
			}

			bool isCtrl = ( ModifierKeys & Keys.Control ) == Keys.Control;
			bool isShift = ( ModifierKeys & Keys.Shift ) == Keys.Shift;
			ClickNode( node, isCtrl, isShift );
			base.OnMouseDown( e );
		}

		/// <summary>
		/// Raise <see cref="SelectionChanged"/>.
		/// </summary>
		protected virtual void OnSelectionChanged()
		{
			SelectionChanged?.Invoke( this, EventArgs.Empty );
		}

		void MultiSelectTreeView_KeyDown( object sender, KeyEventArgs e )
		{
			SelectionRule.KeyCommand command = SelectionRule.GetKeyCommand( e.KeyData );
			switch( command ) {
				case SelectionRule.KeyCommand.MoveUp:
					e.Handled = true;
					MoveCurrentNode( SelectionRule.MoveDirection.Up, e.Control, e.Shift );
					break;
				case SelectionRule.KeyCommand.MoveDown:
					e.Handled = true;
					MoveCurrentNode( SelectionRule.MoveDirection.Down, e.Control, e.Shift );
					break;
				case SelectionRule.KeyCommand.SelectAll:
					e.Handled = true;
					SelectAll();
					break;
				case SelectionRule.KeyCommand.Reverse:
					e.Handled = true;
					ReverseSelection();
					break;
				case SelectionRule.KeyCommand.None:

					// other keys keep the default handling of the tree
					break;
				default:

					// an unknown command keeps the default handling of the tree
					break;
			}
		}

		private void ClickNode( TreeNode node, bool isCtrl, bool isShift )
		{
			List<TreeNode> itemList = GetItemList();
			int nClickedIndex = itemList.IndexOf( node );
			SelectionRule.State newState = SelectionRule.Click( itemList.Count, GetState( itemList ), nClickedIndex,
				isCtrl, isShift, isAllowMultiSelect );
			ApplyState( itemList, newState );
		}

		private void MoveCurrentNode( SelectionRule.MoveDirection direction, bool isCtrl, bool isShift )
		{
			List<TreeNode> itemList = GetItemList();
			SelectionRule.State state = GetState( itemList );
			SelectionRule.State newState;

			// without a current node the arrow keys start from the first visible node, as a click on it; a tree
			// without a window has no visible node and starts from the first one
			int nTopIndex = TopNode == null ? SelectionRule.NO_INDEX : itemList.IndexOf( TopNode );
			bool isFromTop = state.CurrentIndex == SelectionRule.NO_INDEX && nTopIndex != SelectionRule.NO_INDEX;
			if( isFromTop ) {
				newState = SelectionRule.Click( itemList.Count, state, nTopIndex,
					isCtrl, isShift, isAllowMultiSelect );
			}
			else {
				newState = SelectionRule.Move( itemList.Count, state, direction,
					isCtrl, isShift, isAllowMultiSelect );
			}

			// before the first or after the last node nothing moves and no event is raised
			bool isMoved = newState.CurrentIndex != state.CurrentIndex;
			if( isMoved == false ) {
				return;
			}
			ApplyState( itemList, newState );

			// scrolls the node moved to into view; a tree without a window shows nothing to scroll
			if( m_CurrentNode != null && IsHandleCreated ) {
				m_CurrentNode.EnsureVisible();
			}
		}

		// the rule takes the nodes in traversal order, which is the display order since nodes never collapse
		private List<TreeNode> GetItemList()
		{
			return GetAllNodes( Nodes ).ToList();
		}

		// nodes no longer in the tree, e.g. after it is rebuilt, are left out
		private SelectionRule.State GetState( List<TreeNode> itemList )
		{
			Dictionary<TreeNode, int> indexMap = new Dictionary<TreeNode, int>();
			for( int i = 0; i < itemList.Count; i++ ) {
				indexMap[ itemList[ i ] ] = i;
			}
			IEnumerable<int> selectedIndexes = m_SelectedNodes
				.Where( node => indexMap.ContainsKey( node ) )
				.Select( node => indexMap[ node ] );
			return new SelectionRule.State( selectedIndexes,
				GetIndex( indexMap, m_AnchorNode ), GetIndex( indexMap, m_CurrentNode ) );
		}

		// keeps the selected nodes in the order they were selected: the nodes still selected stay in order and the
		// newly selected ones follow in display order; raises one event
		private void ApplyState( List<TreeNode> itemList, SelectionRule.State newState )
		{
			HashSet<TreeNode> newSelectedSet = new HashSet<TreeNode>(
				newState.SelectedIndexList.Select( nIndex => itemList[ nIndex ] ) );
			foreach( TreeNode node in m_SelectedNodes ) {
				if( newSelectedSet.Contains( node ) == false ) {
					HighlightNode( node, false );
				}
			}
			m_SelectedNodes.RemoveAll( node => newSelectedSet.Contains( node ) == false );
			HashSet<TreeNode> keptSet = new HashSet<TreeNode>( m_SelectedNodes );
			foreach( int nIndex in newState.SelectedIndexList ) {
				TreeNode node = itemList[ nIndex ];
				if( keptSet.Contains( node ) == false ) {
					m_SelectedNodes.Add( node );
					HighlightNode( node, true );
				}
			}
			OnSelectionChanged();

			// a handler may mirror the selection back through SelectNode, which moves the anchor and the current
			// node, so the ones of the rule are set after it
			m_AnchorNode = GetNode( itemList, newState.AnchorIndex );
			m_CurrentNode = GetNode( itemList, newState.CurrentIndex );
		}

		private static int GetIndex( Dictionary<TreeNode, int> indexMap, TreeNode node )
		{
			if( node == null || indexMap.ContainsKey( node ) == false ) {
				return SelectionRule.NO_INDEX;
			}
			return indexMap[ node ];
		}

		private static TreeNode GetNode( List<TreeNode> itemList, int nIndex )
		{
			// no anchor or current node
			if( nIndex < 0 || nIndex >= itemList.Count ) {
				return null;
			}
			return itemList[ nIndex ];
		}

		void HighlightNode( TreeNode node, bool highlight )
		{
			if( highlight ) {
				node.BackColor = ThemeColors.ACCENT_TINT_STRONG;
			}
			else {
				node.BackColor = this.BackColor;
			}
		}

		/// <summary>
		/// Mark or unmark a node with a flag: emphasized error-colored text with a flag sign.
		/// </summary>
		/// <param name="node">Node to mark; null is ignored.</param>
		/// <param name="setFlag">True to add the flag, false to remove it.</param>
		public void SetFlagNode( TreeNode node, bool setFlag )
		{
			if( node == null ) {
				return;
			}

			// original text without flag
			string originalText = node.Text;
			if( originalText.EndsWith( " 🚩" ) ) {
				originalText = originalText.Substring( 0, originalText.Length - 3 );
			}

			if( setFlag ) {

				// change font style
				node.NodeFont = ThemeFonts.Emphasis;
				node.Text = originalText + " 🚩";
				node.ForeColor = ThemeColors.ERROR;

			}
			else {
				// reset font style
				node.NodeFont = this.Font;
				node.Text = originalText;
				node.ForeColor = this.ForeColor;
			}
		}

		IEnumerable<TreeNode> GetAllNodes( TreeNodeCollection nodes )
		{
			foreach( TreeNode n in nodes ) {
				yield return n;
				foreach( var child in GetAllNodes( n.Nodes ) ) {
					yield return child;
				}
			}
		}

		void MultiSelectTreeView_BeforeCollapse( object sender, TreeViewCancelEventArgs e )
		{
			e.Cancel = true;
		}

		void MultiSelectTreeView_NodeMouseDoubleClick( object sender, TreeNodeMouseClickEventArgs e )
		{
			NodeDoubleClicked?.Invoke( this, e );
		}

		// maintains the selected nodes
		readonly List<TreeNode> m_SelectedNodes = new List<TreeNode>();

		// anchor node for shift selection
		TreeNode m_AnchorNode = null;

		// node the arrow keys move from
		private TreeNode m_CurrentNode = null;
	}
}
