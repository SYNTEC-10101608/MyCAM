using System;
using System.Collections.Generic;
using System.Windows.Forms;
using MyCAM.Data;
using OCCViewer;

namespace MyCAM.Editor
{
	internal enum EActionStatus
	{
		Start,
		End,
	}

	internal enum EditActionType
	{
		// CAD
		AddPoint_CircArcCenter,
		AddPoint_EdgeMidPoint,
		AddPoint_TwoVertexMidPoint,
		AddLine,
		ThreePtTransform,
		ManualTransform,
		AxisTransform,
		SewPart,
		Measure,
		WireDiscreteVertex,
		DesignSupportBracket,

		// CAM
		SelectFace,
		SelectPath,
		StartPoint,
		ToolVec,
		SetLead,
		OverCut,
		SetTraverse,
		FlyCut,
		SetEntryAndExitParam,
		SetPattern,
		PathEdit,
		PathCompensation,
		CalibrationREF,
		ContourEdit,
		MicroJoint,
		ExtendedGCode,
		RCorner,
		SplitPath,
		ManualOrder,
		AutoSortPath,
		SpecialToolVecEdit,
		AddPath,
		ThreePointCalibration,

		// one shot entries: they edit at once and start no action, but have entry conditions
		AddPoint_BoundingBoxCenter,
		RemovePath,
		PathReverse,
		ToolVecReverse,
		ProcessPath,
		TechLayer,
		OptimizeIK,
		ConvertNC,

		// File
		ImportProjectFile,
		SaveProjectFile,
		ImportDxfGlass,
		PlaceRingShape,
		LockAB,
	}

	internal interface IEditorAction
	{
		EditActionType ActionType
		{
			get;
		}

		/// <summary>
		/// Whether the shared path selection keeps running while the action runs; when false the editor stops it
		/// and disables the tree.
		/// </summary>
		bool UsesPathSelection
		{
			get;
		}

		void Start();

		void End();

		/// <summary>
		/// The entry of the running action was pressed again.
		/// </summary>
		void Activate();

		Action<IEditorAction> EndAction
		{
			get; set;
		}

		Action<IEditorAction> StartAction
		{
			get; set;
		}
	}

	internal abstract class KeyMouseActionBase : EditActionBase
	{
		protected KeyMouseActionBase( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager )
			: base( dataManager )
		{
			if( viewer == null || treeView == null || viewManager == null ) {
				throw new ArgumentNullException( "KeyMouseActionBase constructing argument null" );
			}
			m_Viewer = viewer;
			m_TreeView = treeView;
			m_ViewManager = viewManager;
		}

		public override abstract EditActionType ActionType
		{
			get;
		}

		public override void Start()
		{
			base.Start();

			// Register events
			m_Viewer.MouseDown += ViewerMouseDown;
			m_Viewer.MouseMove += ViewerMouseMove;
			m_Viewer.MouseUp += ViewerMouseUp;
			m_Viewer.MouseClick += ViewerMouseClick;
			m_Viewer.MouseDoubleClick += ViewerMouseDoubleClick;
			m_Viewer.KeyDown += ViewerKeyDown;
			m_TreeView.AfterSelect += TreeViewAfterSelect;
			m_TreeView.KeyDown += TreeViewKeyDown;
		}

		public override void End()
		{
			// Unregister events
			m_Viewer.MouseDown -= ViewerMouseDown;
			m_Viewer.MouseMove -= ViewerMouseMove;
			m_Viewer.MouseUp -= ViewerMouseUp;
			m_Viewer.MouseClick -= ViewerMouseClick;
			m_Viewer.MouseDoubleClick -= ViewerMouseDoubleClick;
			m_Viewer.KeyDown -= ViewerKeyDown;
			m_TreeView.AfterSelect -= TreeViewAfterSelect;
			m_TreeView.KeyDown -= TreeViewKeyDown;
			base.End();
		}

		protected virtual void ViewerMouseDown( MouseEventArgs e )
		{
			// do nothing and wait for hook
		}

		protected virtual void ViewerMouseMove( MouseEventArgs e )
		{
			// do nothing and wait for hook
		}

		protected virtual void ViewerMouseUp( MouseEventArgs e )
		{
			// do nothing and wait for hook
		}

		protected virtual void ViewerMouseClick( MouseEventArgs e )
		{
			// do nothing and wait for hook
		}

		protected virtual void ViewerMouseDoubleClick( MouseEventArgs e )
		{
			// do nothing and wait for hook
		}

		protected virtual void ViewerKeyDown( KeyEventArgs e )
		{
			// do nothing and wait for hook
		}

		protected virtual void TreeViewAfterSelect( object sender, TreeViewEventArgs e )
		{
			// do nothing and wait for hook
		}

		protected virtual void TreeViewKeyDown( object sender, KeyEventArgs e )
		{
			// do nothing and wait for hook
		}

		protected Viewer m_Viewer;
		protected TreeView m_TreeView;
		protected ViewManager m_ViewManager;
	}
}
