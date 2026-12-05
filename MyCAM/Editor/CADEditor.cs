using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.Helper.FileIO;
using MyCAM.LoadingManager;
using OCC.BRepBuilderAPI;
using OCC.gp;
using OCC.TopoDS;
using OCCTool;
using OCCViewer;

namespace MyCAM.Editor
{
	internal class CADEditor : EditorBase
	{
		public Action<bool, string> RaiseFileImported;

		bool m_IsImporting = false;
		LoadingBarManager m_PartLoading;

		public CADEditor( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager,
			IWin32Window dialogOwner )
			: base( dataManager, viewer, treeView, viewManager, dialogOwner )
		{
			m_DataManager.PartChanged += OnPartChanged;
			m_DataManager.FeatureAdded += OnFeatureAdded;
			m_DataManager.PartRemoved += OnPartRemoved;

			// the shared selection runs while the editor is idle
			SelectPartComponent selectPartComponent =
				new SelectPartComponent( m_DataManager, m_Viewer, m_TreeView, m_ViewManager );
			selectPartComponent.SelectionChange += RaiseEntryEnableChanged;
			SetSelectionComponent( selectPartComponent );
		}

		// editor
		public override EEditorType Type
		{
			get
			{
				return EEditorType.CAD;
			}
		}

		public override void EditStart()
		{
			base.EditStart();

			// init tree
			m_TreeView.Nodes.Add( m_ViewManager.PartNode );
			m_ViewManager.PartNode.ExpandAll();
		}

		public override void EditEnd()
		{
			// clear tree
			m_TreeView.Nodes.Clear();
			base.EditEnd();
		}

		// APIs
		public void Import3DFile()
		{
			if( m_IsImporting ) {
				return;
			}

			// stop current action
			EndCurrentAction();
			OpenFileDialog openDialog = new OpenFileDialog();

			string filter = "STEP Files (*.stp;*.step)|*.stp;*.step|" +
										"IGES Files (*.igs;*.iges)|*.igs;*.iges|" +
										"DXF Files (*.dxf)|*.dxf|" +
										"All files (*.*)|*.*";
			openDialog.Filter = filter;

			// show file dialog
			if( openDialog.ShowDialog( MyApp.MainForm ) != DialogResult.OK ) {
				return;
			}

			string szFileName = openDialog.FileName;
			if( string.IsNullOrEmpty( szFileName ) ) {
				return;
			}

			// get this file format
			FileFormat format = CadFileReader.GetFormat( szFileName, allowDxf: true );

			if( format == FileFormat.DXF ) {
				GlassDXFImportAction action = new GlassDXFImportAction( m_DataManager, m_Viewer, m_ViewManager, szFileName );
				action.ActionCompleted += () =>
				{
					m_SelectionComponent.ClearSelection();
					RaiseFileImported?.Invoke( action.IsImportSuccess, action.ImportedFileName );
				};
				StartImportAction( action );
			}
			else {
				ImportFile( format, szFileName );
			}
		}

		public void ImportProjectFile()
		{
			if( m_IsImporting ) {
				return;
			}

			// stop current action
			EndCurrentAction();
			ReadProjectFileAction action = new ReadProjectFileAction( m_DataManager, m_Viewer, m_ViewManager );
			action.ActionCompleted += () =>
			{
				m_SelectionComponent.ClearSelection();
				RaiseFileImported?.Invoke( action.IsImportSuccess, action.ImportedFileName );
			};
			StartImportAction( action );
		}

		public void ImportRingPart()
		{
			if( m_IsImporting ) {
				return;
			}

			// stop current action
			EndCurrentAction();
			PlaceRingShapeAction action = new PlaceRingShapeAction( m_DataManager, m_Viewer, m_ViewManager );
			action.ActionCompleted += () =>
			{
				m_SelectionComponent.ClearSelection();
				RaiseFileImported?.Invoke( action.IsImportSuccess, action.ImportedFileName );
			};
			StartImportAction( action );
		}

		public void SaveProjectFile()
		{
			if( m_IsImporting ) {
				return;
			}

			// stop current action
			EndCurrentAction();
			SaveProjectFileAction action = new SaveProjectFileAction( m_DataManager );
			action.ActionCompleted += () =>
			{
				RaiseFileImported?.Invoke( action.IsSaveSuccess, action.SavedFileName );
			};
			StartEditAction( action );
		}

		public void SewPart()
		{
			if( TryActivate( EditActionType.SewPart ) ) {
				return;
			}
			if( !ValidateEntry( EditActionType.SewPart, false, out List<string> szIDList ) ) {
				return;
			}
			StartEditAction( EditActionType.SewPart, () =>
			{
				SewPartAction action = new SewPartAction( m_DataManager, m_Viewer, m_ViewManager, szIDList );
				return action;
			} );
		}

		public void StartDesignSupportBracket()
		{
			if( TryActivate( EditActionType.DesignSupportBracket ) ) {
				return;
			}

			if( m_DataManager.PartIDList.Count == 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "NoPartData", NO_PART_DATA ), MyApp.NoticeType.Warning );
				return;
			}

			StartEditAction( EditActionType.DesignSupportBracket, () =>
			{
				DesignSupportBracketAction action = new DesignSupportBracketAction( m_DataManager, m_Viewer, m_TreeView,
					m_ViewManager );
				return action;
			} );
		}

		public void AddPoint( AddPointType type )
		{
			if( type == AddPointType.BoundingBoxCenter ) {
				RunOneShot( EditActionType.AddPoint_BoundingBoxCenter, selectedIDList => AddBoundingBoxCenterPoint() );
				return;
			}
			EditActionType actionType = GetAddPointActionType( type );
			if( TryActivate( actionType ) ) {
				return;
			}
			StartEditAction( actionType,
				() => new AddPointAction( m_DataManager, m_Viewer, m_TreeView, m_ViewManager, type ) );
		}

		public void AddLine( AddLineType type )
		{
			if( TryActivate( EditActionType.AddLine ) ) {
				return;
			}
			StartEditAction( EditActionType.AddLine, () =>
			{
				AddLineAction action = new AddLineAction( m_DataManager, m_Viewer, m_TreeView, m_ViewManager, type );
				return action;
			} );
		}

		public void ThreePointTransform()
		{
			if( TryActivate( EditActionType.ThreePtTransform ) ) {
				return;
			}
			StartEditAction( EditActionType.ThreePtTransform, () =>
			{
				ThreePtTransformAction action = new ThreePtTransformAction( m_DataManager, m_Viewer, m_TreeView,
					m_ViewManager );
				return action;
			} );
		}

		public void StartManualTransform()
		{
			if( TryActivate( EditActionType.ManualTransform ) ) {
				return;
			}

			StartEditAction( EditActionType.ManualTransform, () =>
			{
				ManualTransformAction action = new ManualTransformAction( m_DataManager, m_Viewer, m_TreeView,
					m_ViewManager );
				return action;
			} );
		}

		public void StartAxisTransform()
		{
			if( TryActivate( EditActionType.AxisTransform ) ) {
				return;
			}

			// need to use shape data to decide the cneter in the begin, so have to add this preotection
			if( m_DataManager.PartIDList.Count == 0 ) {
				return;
			}
			StartEditAction( EditActionType.AxisTransform, () =>
			{
				AxisTransformAction action = new AxisTransformAction( m_DataManager, m_Viewer, m_TreeView,
					m_ViewManager );
				return action;
			} );
		}

		public void StartMeasure()
		{
			if( TryActivate( EditActionType.Measure ) ) {
				return;
			}

			StartEditAction( EditActionType.Measure, () =>
			{
				MeasureAction action = new MeasureAction( m_DataManager, m_Viewer, m_TreeView, m_ViewManager );
				return action;
			} );
		}

		public void StartWireDiscreteVertex()
		{
			if( TryActivate( EditActionType.WireDiscreteVertex ) ) {
				return;
			}

			StartEditAction( EditActionType.WireDiscreteVertex, () =>
			{
				WireDiscreteVertexAction action = new WireDiscreteVertexAction( m_DataManager, m_Viewer, m_TreeView,
					m_ViewManager );
				return action;
			} );
		}

		public void ImportTube( TopoDS_Shape tubeShape )
		{
			if( m_IsImporting ) {
				return;
			}
			m_IsImporting = true;
			LoadingBarManager loadingBarManager = new LoadingBarManager( Form.ActiveForm ?? MyApp.MainForm );
			try {
				// stop current action
				EndCurrentAction();
				loadingBarManager.ShowTubeImport();
				tubeShape = ShapeTool.SewShape( new List<TopoDS_Shape>() { tubeShape } );
				loadingBarManager.Report( LoadingStep.AddPart );
				m_DataManager.AddPart( tubeShape );

				// Reuse placement and path building without submitting the part twice.
				PlaceRingShapeAction action = new PlaceRingShapeAction( m_DataManager, m_Viewer, m_ViewManager, tubeShape, loadingBarManager );
				action.ActionCompleted += () =>
				{
					loadingBarManager.Dispose();
					m_SelectionComponent.ClearSelection();
					RaiseFileImported?.Invoke( action.IsImportSuccess, action.ImportedFileName );
				};
				StartEditAction( action );
			}
			finally {
				loadingBarManager.Dispose();
				m_IsImporting = false;
			}
		}

		// manager events
		void OnPartChanged()
		{
			m_PartLoading?.Report( LoadingStep.ClearDisplay );
			m_ViewManager.ClearAll();

			int completed = 0;
			m_PartLoading?.Report( new LoadingBarInfo( LoadingStep.DisplayParts, 0, m_DataManager.PartIDList.Count ) );
			foreach( var szNewDataID in m_DataManager.PartIDList ) {
				if( !DataGettingHelper.GetShapeObject( szNewDataID, out IShapeObject shapeObject ) ) {
					m_PartLoading?.Report( new LoadingBarInfo( LoadingStep.DisplayParts, ++completed, m_DataManager.PartIDList.Count ) );
					continue;
				}
				m_ViewManager.AddPart( szNewDataID, shapeObject.Shape );
				m_PartLoading?.Report( new LoadingBarInfo( LoadingStep.DisplayParts, ++completed, m_DataManager.PartIDList.Count ) );
			}

			// update tree view and viewer
			m_PartLoading?.Report( LoadingStep.UpdateDisplayTree );
			m_ViewManager.PartNode.ExpandAll();
			m_Viewer.UpdateView();
			m_SelectionComponent.ClearSelection();
		}

		void OnFeatureAdded( List<string> newFeatureIDs, bool bIsShownAsFeature )
		{
			foreach( string szID in newFeatureIDs ) {
				if( string.IsNullOrEmpty( szID ) ) {
					return;
				}

				if( !DataGettingHelper.GetShapeObject( szID, out IShapeObject shapeObj ) ) {
					continue;
				}
				m_ViewManager.AddPart( szID, shapeObj.Shape, bIsShownAsFeature );
			}

			// update tree view and viewer
			m_ViewManager.PartNode.ExpandAll();
			m_Viewer.UpdateView();

			// a feature is a part, the entries that need a part may become available
			RaiseEntryEnableChanged();
		}

		void OnPartRemoved( List<string> removedPartIDs )
		{
			foreach( string szID in removedPartIDs ) {
				if( string.IsNullOrEmpty( szID ) ) {
					continue;
				}
				m_ViewManager.RemovePart( szID );
			}

			// removed part may be under selection
			m_SelectionComponent.ClearSelection();
			m_Viewer.UpdateView();
		}

		// private methods
		void StartImportAction( IEditorAction action )
		{
			if( m_IsImporting ) {
				return;
			}
			m_IsImporting = true;
			try {
				StartEditAction( action );
			}
			finally {
				m_IsImporting = false;
			}
		}

		void ImportFile( FileFormat format, string szFileName )
		{
			if( m_IsImporting ) {
				return;
			}
			m_IsImporting = true;
			string szJustFileName = Path.GetFileName( szFileName );
			LoadingBarManager loadingBarManager = new LoadingBarManager( MyApp.MainForm );
			bool bIsAdded = false;
			try {
				loadingBarManager.ShowImport( szJustFileName, LoadingWorkflow.ModelImport );
				TopoDS_Shape oneShape = CadFileReader.Read( format, szFileName, loadingBarManager.Report );
				if( oneShape == null ) {
					MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "ImportFailed", IMPORT_FAILED ), MyApp.NoticeType.Error );
					return;
				}

				loadingBarManager.Report( LoadingStep.AddPart );
				m_PartLoading = loadingBarManager;
				m_DataManager.AddPart( oneShape );
				bIsAdded = true;
				loadingBarManager.Report( LoadingStep.ImportComplete );
			}
			catch( Exception ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "ImportFailed", IMPORT_FAILED ), MyApp.NoticeType.Error );
			}
			finally {
				m_PartLoading = null;
				loadingBarManager.Dispose();
				m_IsImporting = false;
			}

			if( bIsAdded ) {
				RaiseFileImported?.Invoke( true, szJustFileName );
			}
		}

		List<string> GetSelectedIDList()
		{
			return m_SelectionComponent.GetSelectedIDs();
		}

		protected override bool TryGetEntryRule( EditActionType actionType, out EPathSelectionMode selectionMode,
			out Func<string, bool> isSupported )
		{
			// sewing works on the selected parts, the other CAD entries only need a part to exist
			if( actionType == EditActionType.SewPart ) {
				selectionMode = EPathSelectionMode.Multi;
				isSupported = szID => true;
				return true;
			}
			selectionMode = EPathSelectionMode.None;
			isSupported = null;
			return false;
		}

		protected override void ShowEntryHint( EEntryHint hint )
		{
			// sewing is the only CAD entry that checks the selection, and it takes any number of parts
			if( hint == EEntryHint.SelectFirst ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "PleaseSelectPart", PLEASE_SELECT_PART ), MyApp.NoticeType.Hint );
			}
		}

		protected override Dictionary<EditActionType, bool> ComputeEntryEnables()
		{
			bool hasPart = m_DataManager.PartIDList.Count > 0;
			Dictionary<EditActionType, bool> enableMap = new Dictionary<EditActionType, bool>();
			foreach( EditActionType actionType in PART_ENTRY_TYPE_ARRAY ) {
				enableMap[ actionType ] = hasPart;
			}
			enableMap[ EditActionType.SewPart ] = hasPart && GetSelectedIDList().Count > 0;
			return enableMap;
		}

		// the action type each kind of feature point action reports
		static EditActionType GetAddPointActionType( AddPointType type )
		{
			switch( type ) {
				case AddPointType.CircArcCenter:
					return EditActionType.AddPoint_CircArcCenter;
				case AddPointType.EdgeMidPoint:
					return EditActionType.AddPoint_EdgeMidPoint;
				case AddPointType.TwoVertexMidPoint:
					return EditActionType.AddPoint_TwoVertexMidPoint;
				default:
					throw new ArgumentOutOfRangeException( nameof( type ) );
			}
		}

		void AddBoundingBoxCenterPoint()
		{
			// Need at least one part
			if( m_DataManager.PartIDList.Count == 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "NoPartData", NO_PART_DATA ), MyApp.NoticeType.Warning );
				return;
			}

			// Collect raw part shapes
			List<TopoDS_Shape> shapeList = new List<TopoDS_Shape>();
			foreach( var partID in m_DataManager.PartIDList ) {
				// Exclude part been produced by user
				if( partID.StartsWith( "Ref_" ) ) {
					continue;
				}
				if( DataGettingHelper.GetShapeObject( partID, out IShapeObject shapeObject ) == false ) {
					continue;
				}
				shapeList.Add( shapeObject.Shape );
			}
			if( shapeList.Count == 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "NoPartData", NO_PART_DATA ), MyApp.NoticeType.Warning );
				return;
			}

			// Make compound and get bounding box center
			TopoDS_Shape compound = ShapeTool.MakeCompound( shapeList );
			BoundingBox bbox = new BoundingBox( compound );
			gp_Pnt center = new gp_Pnt( bbox.XCenter, bbox.YCenter, bbox.ZCenter );

			// Create vertex and add to manager
			BRepBuilderAPI_MakeVertex makeVertex = new BRepBuilderAPI_MakeVertex( center );
			if( !makeVertex.IsDone() ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "CreatePointFailed", CREATE_POINT_FAILED ), MyApp.NoticeType.Warning );
				return;
			}
			m_DataManager.AddReferenceFeature( makeVertex.Vertex() );

			// Align bounding box center to G54 origin (0,0,0)
			gp_Trsf trsf = new gp_Trsf();
			trsf.SetTranslation( center, new gp_Pnt( 0, 0, 0 ) );
			TransformHelper transformHelper = new TransformHelper( m_Viewer, m_DataManager, m_ViewManager, trsf );
			transformHelper.TransformData();
		}

		// the entries that need a part to exist
		static readonly EditActionType[] PART_ENTRY_TYPE_ARRAY = {
			EditActionType.AddPoint_CircArcCenter, EditActionType.AddPoint_EdgeMidPoint,
			EditActionType.AddPoint_TwoVertexMidPoint, EditActionType.AddPoint_BoundingBoxCenter,
				EditActionType.AddLine,
			EditActionType.ThreePtTransform, EditActionType.ManualTransform, EditActionType.AxisTransform,
			EditActionType.Measure, EditActionType.WireDiscreteVertex, EditActionType.DesignSupportBracket
		};

		const string CREATE_POINT_FAILED = "建立點位失敗";
		const string IMPORT_FAILED = "匯入失敗";
		const string PLEASE_SELECT_PART = "[操作提醒]請先選擇零件";
		const string NO_PART_DATA = "無零件資料";
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "CADEditor" );
	}
}
