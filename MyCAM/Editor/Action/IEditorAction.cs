using System;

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
		ContourEdit,
		MicroJoint,
		ExtendedGCode,
		RCorner,
		SplitPath,
		PathOrder,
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
}
