using System;
using System.Linq;
using System.Windows.Forms;
using MyCAM.Data;

namespace MyCAM.Editor
{
	internal partial class ExtendedGCodeDlg : ActionDialogBase
	{
		public ExtendedGCodeDlg()
		{
			InitializeComponent();
			ApplyLanguage();

			m_rdoTraverseStart.Tag = ExtendedGCodeType.TraverseHead;
			m_rdoTraverseEnd.Tag = ExtendedGCodeType.TraverseTail;
			m_rdoPathStart.Tag = ExtendedGCodeType.PathHead;
			m_rdoPathEnd.Tag = ExtendedGCodeType.PathTail;
			m_rdoControlPoint.Tag = ExtendedGCodeType.ControlPoint;
		}

		/// <summary>
		/// The user added a G code at the position.
		/// </summary>
		public event Action AddRequested;

		/// <summary>
		/// The user deleted the G code at the position.
		/// </summary>
		public event Action DeleteRequested;

		/// <summary>
		/// The user moved between the start and end point of a closed path.
		/// </summary>
		public event Action ToStartOrEndRequested;

		/// <summary>
		/// The user chose another position.
		/// </summary>
		public event Action<ExtendedGCodeType> PositionChanged;

		/// <summary>
		/// The user finished typing the G code; raised when the text box is left or the position changes.
		/// </summary>
		public event Action<string> ContentChanged;

		/// <summary>
		/// Show the G code at the position without raising events; null when there is nothing to edit.
		/// </summary>
		public void ResetParam( ExtendedGCodeParam param )
		{
			using( BeginFill() ) {
				m_Param = param;
				m_bContentDirty = false;

				// non selected
				if( m_Param == null ) {
					m_pnlRadioButton.Enabled = false;
					foreach( RadioButton rbtn in m_pnlRadioButton.Controls.OfType<RadioButton>() ) {
						rbtn.Checked = false;
					}

					m_lblIsStartOrEnd.Text = string.Empty;
					m_pnlToStartOrEnd.Enabled = false;

					m_lblIsMixData.Text = string.Empty;
					m_txtGCode.Text = string.Empty;
					m_txtGCode.Enabled = false;

					m_btnAdd.Enabled = false;
					m_btnDelete.Enabled = false;
					return;
				}

				SetInputEnabled( m_Param.IsModified );

				m_pnlRadioButton.Enabled = true;
				m_rdoControlPoint.Enabled = m_Param.IsSingleSelectMode;
				foreach( RadioButton rbtn in m_pnlRadioButton.Controls.OfType<RadioButton>() ) {
					rbtn.Checked = rbtn.Tag is ExtendedGCodeType gCodeType && gCodeType == m_Param.GCodeType;
				}

				m_pnlToStartOrEnd.Enabled = true;
				m_btnToStartOrEnd.Enabled = ( m_Param.IsPathStartPoint != null );
				m_lblIsStartOrEnd.Text = GetStartOrEndText();
				m_lblIsMixData.Text = m_Param.IsMixData
					? m_LanguageManager.TryGetString( "IsMixData", IS_MIX_DATA )
					: string.Empty;
				m_txtGCode.Text = m_Param.Content;
			}
		}

		/// <summary>
		/// Show the control points chosen with no point picked yet; only the position can be changed.
		/// </summary>
		public void ShowControlPointWithoutPick()
		{
			using( BeginFill() ) {
				ResetParam( null );
				m_pnlRadioButton.Enabled = true;
				m_rdoControlPoint.Checked = true;
			}
		}

		/// <summary>
		/// Raise the text typed so far; the action calls it before the edited position or paths change.
		/// </summary>
		public void FlushContent()
		{
			if( IsFilling || m_Param == null || !m_bContentDirty ) {
				return;
			}
			m_bContentDirty = false;
			ContentChanged?.Invoke( m_txtGCode.Text );
		}

		string GetStartOrEndText()
		{
			if( m_Param.GCodeType != ExtendedGCodeType.ControlPoint || m_Param.IsPathStartPoint == null ) {
				return string.Empty;
			}
			return m_Param.IsPathStartPoint == true
				? m_LanguageManager.TryGetString( "IsStartPOINT", IS_START_POINT )
				: m_LanguageManager.TryGetString( "IsEndPOINT", IS_END_POINT );
		}

		#region UI events

		void ExtendedGCodeDlg_Deactivate( object sender, EventArgs e )
		{
			FlushContent();
		}

		void RadioButtonCheckedhanged( object sender, EventArgs e )
		{
			if( IsFilling || !( sender is RadioButton rbtn ) || !rbtn.Checked ) {
				return;
			}
			FlushContent();
			PositionChanged?.Invoke( (ExtendedGCodeType)rbtn.Tag );
		}

		void m_btnAdd_Click( object sender, EventArgs e )
		{
			RaiseToAction( () => AddRequested?.Invoke() );
			SetInputEnabled( true );
		}

		// the text is cleared before the delete, so it is not raised as typed text afterwards
		void m_btnDelete_Click( object sender, EventArgs e )
		{
			m_txtGCode.Text = string.Empty;
			m_bContentDirty = false;
			RaiseToAction( () => DeleteRequested?.Invoke() );
			SetInputEnabled( false );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		void m_txtGCode_TextChanged( object sender, EventArgs e )
		{
			if( IsFilling || m_Param == null ) {
				return;
			}
			m_bContentDirty = m_txtGCode.Text != m_Param.Content;
		}

		void m_txtGCode_Leave( object sender, EventArgs e )
		{
			FlushContent();
		}

		void m_btnToStartOrEnd_Click( object sender, EventArgs e )
		{
			FlushContent();
			RaiseToAction( () => ToStartOrEndRequested?.Invoke() );
		}

		#endregion

		void SetInputEnabled( bool enabled )
		{
			m_txtGCode.Enabled = enabled;

			m_btnAdd.Enabled = !enabled;
			m_btnDelete.Enabled = enabled;
		}

		bool m_bContentDirty = false;
		ExtendedGCodeParam m_Param = null;

		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "ExtendedGCodeDlg" );

		const string IS_MIX_DATA = "所選路徑的G碼不一致";
		const string IS_START_POINT = "目前位置：起點";
		const string IS_END_POINT = "目前位置：終點";
	}

	internal class ExtendedGCodeParam
	{
		public bool IsModified { get; set; }

		public ExtendedGCodeType GCodeType { get; set; }

		public string Content { get; set; }

		// true: path start point, false: path end point, null: cannot toggle
		public bool? IsPathStartPoint { get; set; }

		public bool IsSingleSelectMode { get; set; }

		public bool IsMixData { get; set; }

		public ExtendedGCodeParam( bool isModified, ExtendedGCodeType gCodeType, string content, bool? isPathStartPoint, bool isSingleSelectMode, bool isMixData = false )
		{
			IsModified = isModified;
			GCodeType = gCodeType;
			Content = content;
			IsPathStartPoint = isPathStartPoint;
			IsSingleSelectMode = isSingleSelectMode;
			IsMixData = isMixData;
		}
	}
}
