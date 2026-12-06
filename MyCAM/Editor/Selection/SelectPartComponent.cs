using System.Windows.Forms;
using MyCAM.Data;
using OCCViewer;

namespace MyCAM.Editor
{
	/// <summary>
	/// The shared part selection of the CAD editor, started and stopped only by the editor.
	/// </summary>
	internal class SelectPartComponent : SelectObjectComponent
	{
		public SelectPartComponent( DataManager dataManager, Viewer viewer, TreeView treeView, ViewManager viewManager )
			: base( dataManager, viewer, treeView, viewManager )
		{
		}

		protected override void ActivateObject()
		{
			m_ViewManager.ActiveParts( m_DataManager.PartIDList );
		}

		protected override void DeactivateObject()
		{
			m_ViewManager.DeactiveParts( m_DataManager.PartIDList );
		}
	}
}
