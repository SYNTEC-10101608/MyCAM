using System;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;
using MyCAM.App;
using MyCAM.Data;
using MyCAM.FileManager;

namespace MyCAM.Editor
{
	internal class SaveProjectFileAction : EditActionBase
	{
		public event Action ActionCompleted;

		public bool IsSaveSuccess
		{
			get; private set;
		}

		public string SavedFileName
		{
			get; private set;
		}

		public SaveProjectFileAction( EditorContext context )
			: base( context )
		{
			IsSaveSuccess = false;
			SavedFileName = string.Empty;
		}

		public override EditActionType ActionType
		{
			get
			{
				return EditActionType.SaveProjectFile;
			}
		}

		public override void Start()
		{
			base.Start();
			if( m_DataManager.PartIDList.Count == 0 ) {
				MyApp.Logger.ShowOnLogPanel( m_LanguageManager.TryGetString( "NoWorkpieceToExport", NO_WORKPIECE_TO_EXPORT ), MyApp.NoticeType.Warning );
				End();
				return;
			}
			string projectFilePath = GetProjectFileInfo();
			if( projectFilePath != null ) {
				if( string.IsNullOrEmpty( projectFilePath ) ) {
					return;
				}

				// avoid writing error
				try {
					// turn data manager to dto
					DataManagerDTO dataManagerDTO = new DataManagerDTO( m_DataManager );

					// serialize to XML
					XmlSerializer serializer = new XmlSerializer( typeof( DataManagerDTO ) );

					// to remove unnecessary comments in XML (xmlns:xsd and xmlns:xsi)
					XmlSerializerNamespaces serializerNameSpace = new XmlSerializerNamespaces();
					serializerNameSpace.Add( "", "" );
					using( FileStream fileStream = new FileStream( projectFilePath, FileMode.Create ) ) {
						serializer.Serialize( fileStream, dataManagerDTO, serializerNameSpace );
					}

					// set save success and file name
					IsSaveSuccess = true;
					SavedFileName = Path.GetFileName( projectFilePath );
				}
				catch( Exception ex ) {
					MyApp.Logger.ShowOnLogPanel( string.Format( m_LanguageManager.TryGetString( "SaveFileError", SAVE_FILE_ERROR ), ex.Message ), MyApp.NoticeType.Error );
					IsSaveSuccess = false;
					SavedFileName = string.Empty;
				}
			}
			End();
		}

		protected override void OnEnd()
		{
			ActionCompleted?.Invoke();
			base.OnEnd();
		}

		string GetProjectFileInfo()
		{
			using( SaveFileDialog fileDialog = new SaveFileDialog() ) {
				fileDialog.Filter = "SFA Files (*.sfa)|*.sfa";
				fileDialog.FileName = "";
				fileDialog.Title = "儲存專案";
				fileDialog.OverwritePrompt = true;
				fileDialog.AddExtension = true;
				if( fileDialog.ShowDialog( m_Context.DialogOwner ) == DialogResult.OK ) {
					return fileDialog.FileName;
				}

				// cancle 
				else {
					return string.Empty;
				}
			}
		}

		const string NO_WORKPIECE_TO_EXPORT = "尚無工件能夠匯出專案檔";
		const string SAVE_FILE_ERROR = "儲存檔案時發生錯誤：\n{0}";
		readonly LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "SaveProjectFileAction" );
	}
}
