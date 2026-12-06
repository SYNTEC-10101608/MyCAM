using System;
using MyCAM.App;

namespace MyCAM.Editor.Dialog
{
	internal partial class OverCutDlg : ActionDialogBase
	{
		public OverCutDlg()
		{
			InitializeComponent();
			ApplyLanguage();
		}

		/// <summary>
		/// The user changed the over cut length.
		/// </summary>
		public event Action<double> ParamChanged;

		/// <summary>
		/// Show the over cut length of the targets without raising <see cref="ParamChanged"/>.
		/// </summary>
		public void SetParam( double dOverCutLength )
		{
			using( BeginFill() ) {
				m_numOverCutLength.SilentSetValue = (decimal)dOverCutLength;
			}
		}

		/// <summary>
		/// The action refused the length for the geometry; show why and go back to the accepted length.
		/// </summary>
		public void RejectParam( double dAcceptedLength )
		{
			MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "Error_ExceedGeometry",
				ERROR_EXCEED_GEOMETRY ), MyApp.NoticeType.Warning );
			SetParam( dAcceptedLength );
		}

		void m_numOverCutLength_DebouncedValueChanged( object sender, EventArgs e )
		{
			RaiseToAction( () =>
			{
				if( IsValidParam() ) {
					ParamChanged?.Invoke( (double)m_numOverCutLength.Value );
				}
			} );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		bool IsValidParam()
		{
			double dOverCutLength = (double)m_numOverCutLength.Value;
			if( dOverCutLength < 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "Error_NegativeLength", ERROR_NEGATIVE_LENGTH ), MyApp.NoticeType.Warning );
				return false;
			}
			return true;
		}

		const string ERROR_NEGATIVE_LENGTH = "長度需要大於0";
		const string ERROR_EXCEED_GEOMETRY = "過切長度超出幾何限制";
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "OverCutDlg" );
	}
}
