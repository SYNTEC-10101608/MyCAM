using System;

namespace MyCAM.Editor.Dialog
{
	internal partial class FlyCutDlg : ActionDialogBase
	{
		public FlyCutDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			m_numGroupWidth.Minimum = 0;
		}

		/// <summary>
		/// The user asked to build a fly cut group of the targets.
		/// </summary>
		public event Action AddFlyCut;

		/// <summary>
		/// The user asked to release the fly cut groups among the targets.
		/// </summary>
		public event Action RemoveFlyCut;

		public event Action<bool, bool> PositionChanged;

		public event Action<bool> DirectionChanged;

		public event Action<double> GroupWidthChanged;

		/// <summary>
		/// Show the parameters without raising the change events.
		/// </summary>
		public void ResetParam( FlyCutParam param )
		{
			if( param == null ) {
				return;
			}
			using( BeginFill() ) {
				m_Param = param;

				m_rdoLeftTop.Checked = m_Param.IsLeftOrRight && m_Param.IsTopOrBottom;
				m_rdoLeftBottom.Checked = m_Param.IsLeftOrRight && !m_Param.IsTopOrBottom;
				m_rdoRightTop.Checked = !m_Param.IsLeftOrRight && m_Param.IsTopOrBottom;
				m_rdoRightBottom.Checked = !m_Param.IsLeftOrRight && !m_Param.IsTopOrBottom;

				m_rdoVertical.Checked = m_Param.IsVerticalOrHorizontal;
				m_rdoHorizontal.Checked = !m_Param.IsVerticalOrHorizontal;

				m_numGroupWidth.SilentSetValue = (decimal)m_Param.GroupWidth;
				m_lblGroupWidth.Text = m_Param.IsGroupWidthAngle
					? m_LanguageManager.TryGetString( "GroupAngle", GROUP_ANGLE )
					: m_LanguageManager.TryGetString( "GroupWidth", GROUP_WIDTH );
			}
		}

		void m_btnAdd_Click( object sender, EventArgs e )
		{
			if( m_Param == null ) {
				return;
			}
			RaiseToAction( () => AddFlyCut?.Invoke() );
		}

		void m_btnRemove_Click( object sender, EventArgs e )
		{
			if( m_Param == null ) {
				return;
			}
			RaiseToAction( () => RemoveFlyCut?.Invoke() );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		void StartPosition_CheckChanged( object sender, EventArgs e )
		{
			if( m_Param == null ) {
				return;
			}
			bool isLeftOrRight = m_rdoLeftTop.Checked || m_rdoLeftBottom.Checked;
			bool isTopOrBottom = m_rdoLeftTop.Checked || m_rdoRightTop.Checked;
			RaiseToAction( () => PositionChanged?.Invoke( isLeftOrRight, isTopOrBottom ) );
		}

		void Direction_CheckChanged( object sender, EventArgs e )
		{
			if( m_Param == null ) {
				return;
			}
			bool isVerticalOrHorizontal = m_rdoVertical.Checked;
			RaiseToAction( () => DirectionChanged?.Invoke( isVerticalOrHorizontal ) );
		}

		void m_numGroupWidth_ValueChanged( object sender, EventArgs e )
		{
			if( m_Param == null ) {
				return;
			}
			RaiseToAction( () => GroupWidthChanged?.Invoke( (double)m_numGroupWidth.Value ) );
		}

		FlyCutParam m_Param = null;

		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "FlyCutDlg" );

		const string GROUP_ANGLE = "分組角度";
		const string GROUP_WIDTH = "分組間距";
	}

	internal class FlyCutParam
	{
		public bool IsLeftOrRight
		{
			get;
			set;
		}

		public bool IsTopOrBottom
		{
			get;
			set;
		}

		public bool IsVerticalOrHorizontal
		{
			get;
			set;
		}

		public double GroupWidth
		{
			get;
			set;
		}

		public bool IsGroupWidthAngle
		{
			get;
			set;
		}

		public FlyCutParam( bool isLeftOrRight, bool isTopOrBottom, bool isVerticalOrHorizontal, double groupWidth, bool isGroupWidthAngle )
		{
			IsLeftOrRight = isLeftOrRight;
			IsTopOrBottom = isTopOrBottom;
			IsVerticalOrHorizontal = isVerticalOrHorizontal;
			GroupWidth = groupWidth;
			IsGroupWidthAngle = isGroupWidthAngle;
		}
	}
}
