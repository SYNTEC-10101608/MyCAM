using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MyCAM.Editor
{
	public class MultiSelectTreeView : TreeView
	{
		// public read-only access to selected nodes
		[Browsable( false )]
		public IReadOnlyList<TreeNode> SelectedNodes => m_SelectedNodes.AsReadOnly();

		// event for selection changes
		public event EventHandler SelectionChanged;

		// event for node double click
		public event TreeNodeMouseClickEventHandler NodeDoubleClicked;

		public bool isAllowMultiSelect
		{
			get; set;
		} = true;

		public MultiSelectTreeView()
		{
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

		public void ReverseSelection()
		{
			// is not allow at single select mode
			if( isAllowMultiSelect == false ) {
				return;
			}
			foreach( TreeNode node in GetAllNodes( this.Nodes ) ) {
				bool isSelected = SelectionController.Toggle( m_SelectedNodes, node );
				HighlightNode( node, isSelected );
			}
			RaiseSelectionChanged();
		}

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

			// Existing callers may rebuild the selection while processing the change event.
			if( m_nNotificationDepth == 0 ) {
				// only set anchor when shift is not pressed
				if( ( ModifierKeys & Keys.Shift ) != Keys.Shift ) {
					m_AnchorNode = node;
				}
				m_CurrentNode = node;
			}
			RaiseSelectionChanged();
		}

		public void UnselectNode( TreeNode node )
		{
			if( node == null ) {
				return;
			}
			if( m_SelectedNodes.Remove( node ) ) {
				HighlightNode( node, false );
				RaiseSelectionChanged();
			}
		}

		public void ClearSelection()
		{
			if( m_SelectedNodes.Count == 0 ) {
				return;
			}
			ClearSelectionSilent();
			RaiseSelectionChanged();
		}

		void ClearSelectionSilent()
		{
			foreach( var n in m_SelectedNodes.ToList() ) {
				HighlightNode( n, false );
			}
			m_SelectedNodes.Clear();
		}

		public void SelectAll()
		{
			if( isAllowMultiSelect == false ) {
				return;
			}
			ClearSelection();
			foreach( TreeNode n in GetAllNodes( this.Nodes ) ) {
				m_SelectedNodes.Add( n );
				HighlightNode( n, true );
			}
			RaiseSelectionChanged();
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
			if( node != null ) {
				SelectNodeFromInput( node, ModifierKeys, false );
			}
			base.OnMouseDown( e );
		}

		protected virtual void OnSelectionChanged()
		{
			SelectionChanged?.Invoke( this, EventArgs.Empty );
		}

		void MultiSelectTreeView_KeyDown( object sender, KeyEventArgs e )
		{
			SelectionController.KeyboardAction action = SelectionController.GetKeyboardAction( e.KeyData );
			if( action == SelectionController.KeyboardAction.Previous
				|| action == SelectionController.KeyboardAction.Next ) {
				e.Handled = true;
				TreeNode next = null;
				TreeNode current = m_CurrentNode;
				if( m_SelectedNodes.Count > 0 && current != null && GetVisibleNodes().Contains( current ) ) {
					next = action == SelectionController.KeyboardAction.Previous ? GetPreviousVisibleNode( current )
						: GetNextVisibleNode( current );
				}
				else {
					next = this.TopNode;
				}
				if( next != null ) {
					SelectNodeFromInput( next, e.Modifiers, true );
					if( next.TreeView == this ) {
						next.EnsureVisible();
					}
				}
			}
			else if( action == SelectionController.KeyboardAction.SelectAll ) {
				e.Handled = true;
				SelectAll();
			}
			else if( action == SelectionController.KeyboardAction.ReverseSelection ) {
				e.Handled = true;
				ReverseSelection();
			}
		}

		private void RaiseSelectionChanged()
		{
			m_nNotificationDepth++;
			try {
				OnSelectionChanged();
			}
			finally {
				m_nNotificationDepth--;
			}
		}

		private void SetSelectionPosition( TreeNode anchor, TreeNode current )
		{
			if( m_nNotificationDepth > 0 || ( m_AnchorNode == anchor && m_CurrentNode == current ) ) {
				return;
			}
			m_AnchorNode = anchor;
			m_CurrentNode = current;
		}

		private void SelectNodeFromInput( TreeNode node, Keys modifiers, bool isKeyboard )
		{
			SelectionController.SelectionMode mode = SelectionController.GetMode( modifiers, isAllowMultiSelect );
			bool isRange = mode == SelectionController.SelectionMode.Range
				|| mode == SelectionController.SelectionMode.AddRange;
			List<TreeNode> nodeList = isRange ? GetAllNodes( this.Nodes ).ToList() : new List<TreeNode> { node };
			TreeNode anchor = m_AnchorNode;
			bool isInitialRange = isRange && ( anchor == null || !nodeList.Contains( anchor ) );
			List<TreeNode> selectionList = SelectionController.GetSelection( nodeList, m_SelectedNodes, ref anchor,
				node, mode );
			if( mode == SelectionController.SelectionMode.Replace ) {
				if( isKeyboard ) {
					ClearSelection();
				}
				else {
					ClearSelectionSilent();
				}
				SelectNode( node );
			}
			else if( mode == SelectionController.SelectionMode.Toggle ) {
				if( selectionList.Contains( node ) ) {
					SelectNode( node );
				}
				else {
					UnselectNode( node );
				}
			}
			else if( isRange ) {
				if( mode == SelectionController.SelectionMode.Range && ( isKeyboard || !isInitialRange ) ) {
					ClearSelection();
				}
				else if( mode == SelectionController.SelectionMode.Range ) {
					ClearSelectionSilent();
				}
				foreach( TreeNode selectedNode in selectionList ) {
					if( isInitialRange ) {
						SelectNodeWithoutAnchor( selectedNode );
					}
					else if( !m_SelectedNodes.Contains( selectedNode ) ) {
						m_SelectedNodes.Add( selectedNode );
						HighlightNode( selectedNode, true );
					}
				}
				if( !isInitialRange ) {
					RaiseSelectionChanged();
				}
			}
			SetSelectionPosition( anchor, node );
		}

		void HighlightNode( TreeNode node, bool highlight )
		{
			if( highlight ) {
				node.BackColor = SystemColors.Highlight;
			}
			else {
				node.BackColor = this.BackColor;
			}
		}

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
				node.NodeFont = new Font( this.Font, FontStyle.Bold );
				node.Text = originalText + " 🚩";
				node.ForeColor = Color.Red;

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

		TreeNode GetNextVisibleNode( TreeNode node )
		{
			if( node == null ) {
				return null;
			}
			if( node.IsExpanded && node.Nodes.Count > 0 ) {
				return node.Nodes[ 0 ];
			}
			if( node.NextNode != null ) {
				return node.NextNode;
			}
			TreeNode p = node.Parent;
			while( p != null ) {
				if( p.NextNode != null ) {
					return p.NextNode;
				}

				p = p.Parent;
			}
			return null;
		}

		TreeNode GetPreviousVisibleNode( TreeNode node )
		{
			if( node == null ) {
				return null;
			}
			if( node.PrevNode != null ) {

				// move to last visible child of previous sibling
				TreeNode n = node.PrevNode;
				while( n.IsExpanded && n.Nodes.Count > 0 ) {
					n = n.Nodes[ n.Nodes.Count - 1 ];
				}
				return n;
			}
			return node.Parent;
		}

		private List<TreeNode> GetVisibleNodes()
		{
			List<TreeNode> nodeList = new List<TreeNode>();
			TreeNode node = Nodes.Count > 0 ? Nodes[ 0 ] : null;
			while( node != null ) {
				nodeList.Add( node );
				node = GetNextVisibleNode( node );
			}
			return nodeList;
		}

		void MultiSelectTreeView_BeforeCollapse( object sender, TreeViewCancelEventArgs e )
		{
			e.Cancel = true;
		}

		void MultiSelectTreeView_NodeMouseDoubleClick( object sender, TreeNodeMouseClickEventArgs e )
		{
			NodeDoubleClicked?.Invoke( this, e );
		}

		void SelectNodeWithoutAnchor( TreeNode node )
		{
			if( node == null ) {
				return;
			}
			if( m_SelectedNodes.Contains( node ) ) {
				return;
			}
			m_SelectedNodes.Add( node );
			HighlightNode( node, true );
			RaiseSelectionChanged();
		}

		// maintains the selected nodes
		readonly List<TreeNode> m_SelectedNodes = new List<TreeNode>();

		// anchor node for shift selection
		TreeNode m_AnchorNode = null;

		private TreeNode m_CurrentNode;
		private int m_nNotificationDepth;
	}
}
