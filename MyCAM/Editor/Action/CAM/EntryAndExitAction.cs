using System;
using MyCAM.Data;

namespace MyCAM.Editor
{
	/// <summary>
	/// Edits the entry and exit distances of the whole program; each change is written at once.
	/// </summary>
	internal class EntryAndExitAction : EditActionBase
	{
		public EntryAndExitAction( EditorContext context )
			: base( context )
		{
		}

		/// <summary>
		/// The entry and exit data was written; the editor redraws the paths.
		/// </summary>
		public event Action DataChanged;

		public override EditActionType ActionType => EditActionType.SetEntryAndExitParam;

		public override void Start()
		{
			base.Start();
			m_EntryAndExitDlg = new EntryAndExitDlg( m_DataManager.EntryAndExitData.Clone() );
			m_EntryAndExitDlg.ParamChanged += SetEntryAndExitParam;
			OpenDialog( m_EntryAndExitDlg );
		}

		protected override void OnEnd()
		{
			// the start may fail before the dialog exists
			if( m_EntryAndExitDlg != null ) {
				m_EntryAndExitDlg.ParamChanged -= SetEntryAndExitParam;
				m_EntryAndExitDlg = null;
			}
			base.OnEnd();
		}

		void SetEntryAndExitParam( EntryAndExitData data )
		{
			m_DataManager.EntryAndExitData = data;
			DataChanged?.Invoke();
		}

		EntryAndExitDlg m_EntryAndExitDlg;
	}
}
