namespace EditorActionCheck
{
	// State the UI cases share: the main window and the test data the first case creates.
	internal sealed class TestSession
	{
		public TestSession( MainWindowDriver driver )
		{
			Driver = driver;
		}

		public MainWindowDriver Driver
		{
			get;
		}

		public TestPathFactory.TestPathSet PathSet
		{
			get;
			set;
		}

		/// <summary>
		/// Fail the running case when the test data could not be created.
		/// </summary>
		public TestPathFactory.TestPathSet RequirePathSet()
		{
			CaseList.Check( PathSet != null, "the test data was not created" );
			return PathSet;
		}
	}
}
