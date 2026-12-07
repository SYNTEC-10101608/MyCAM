using System.Collections.Generic;
using MyCAM.Data;

namespace MyCAM.Editor
{
	/// <summary>
	/// Sews the parts selected when it starts; the parts change only when the user finishes.
	/// </summary>
	internal class SewPartAction : EditActionBase
	{
		public SewPartAction( EditorContext context )
			: base( context )
		{
		}

		public override EditActionType ActionType => EditActionType.SewPart;

		public override void Start()
		{
			base.Start();

			// the entry makes sure parts are selected
			m_PartIDList = m_Context.Selection.GetSelectedIDs();
			m_SewPartDlg = new SewPartDlg( DEFAULT_SEW_TOLERANCE );
			m_SewPartDlg.CompleteRequested += Sew;
			OpenDialog( m_SewPartDlg );
		}

		protected override void OnEnd()
		{
			// the start may fail before the dialog exists
			if( m_SewPartDlg != null ) {
				m_SewPartDlg.CompleteRequested -= Sew;
				m_SewPartDlg = null;
			}
			base.OnEnd();
		}

		void Sew( double dSewTolerance )
		{
			foreach( string szPartID in m_PartIDList ) {

				// sew the part
				if( !DataGettingHelper.GetSewableObject( szPartID, out ISewableObject sewable ) ) {
					continue;
				}
				sewable.SewShape( dSewTolerance );

				// put the sewed shape back
				m_Context.ViewManager.ChangePartShape( szPartID, sewable.Shape );
			}
			m_Context.Viewer.UpdateView();
			End();
		}

		const double DEFAULT_SEW_TOLERANCE = 1e-3;

		List<string> m_PartIDList;
		SewPartDlg m_SewPartDlg;
	}
}
