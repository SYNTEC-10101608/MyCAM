namespace MyCAM.Editor.Dialog
{
	/// <summary>
	/// How the automatic sort orders all paths.
	/// </summary>
	internal class SortParams
	{
		public SortMethod Method;
		public CylinderAxisType CylinderAxis = CylinderAxisType.Z;
		public bool IsExtrusionDescending;
		public bool IsRotationDescending;

		// group bandwidth settings
		public double ExtrusionBandwidth_mm = DEFAULT_EXTRUSION_BANDWIDTH_MM;
		public double RotationBandwidth_deg = DEFAULT_ROTATION_BANDWIDTH_DEG;

		public const double DEFAULT_EXTRUSION_BANDWIDTH_MM = 5.0;
		public const double DEFAULT_ROTATION_BANDWIDTH_DEG = 3.0;
	}
}
