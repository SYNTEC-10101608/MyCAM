namespace MyCAM.Editor
{
	partial class PathOrderDlg
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose( bool disposing )
		{
			if( disposing && ( components != null ) ) {
				components.Dispose();
			}
			base.Dispose( disposing );
		}

		#region Windows Form Designer generated code

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
			this.m_dgvPaths = new MyCAM.Editor.DraggableGridView();
			this.m_colNewOrder = new System.Windows.Forms.DataGridViewTextBoxColumn();
			this.m_colTechLayer = new System.Windows.Forms.DataGridViewTextBoxColumn();
			this.m_colProcessPath = new System.Windows.Forms.DataGridViewTextBoxColumn();
			this.m_gbxSortingMethod = new System.Windows.Forms.GroupBox();
			this.m_rbtnCylinderSort = new System.Windows.Forms.RadioButton();
			this.m_rbtnShorterstDistance = new System.Windows.Forms.RadioButton();
			this.m_rbtnManual = new System.Windows.Forms.RadioButton();
			this.m_btnMoveToTop = new System.Windows.Forms.Button();
			this.m_btnMoveUp = new System.Windows.Forms.Button();
			this.m_btnMoveDown = new System.Windows.Forms.Button();
			this.m_btnSort = new System.Windows.Forms.Button();
			this.m_btnSetFlag = new System.Windows.Forms.Button();
			this.m_btnMoveAfterFlag = new System.Windows.Forms.Button();
			this.m_pnlCylinderSort = new System.Windows.Forms.Panel();
			this.m_picCylinderPreview = new System.Windows.Forms.PictureBox();
			this.m_pnlSortingOrder = new System.Windows.Forms.Panel();
			this.m_pnlOrder = new System.Windows.Forms.Label();
			this.m_rbtnDownOrUnderClockWise = new System.Windows.Forms.RadioButton();
			this.m_rbtnUpORClockWise = new System.Windows.Forms.RadioButton();
			this.m_pnlTubeDirection = new System.Windows.Forms.Panel();
			this.m_rbtnZCoord = new System.Windows.Forms.RadioButton();
			this.m_lblTubeDirection = new System.Windows.Forms.Label();
			this.m_rbtnYCoord = new System.Windows.Forms.RadioButton();
			this.m_rbtnXCoord = new System.Windows.Forms.RadioButton();
			this.m_pnlSortingDirection = new System.Windows.Forms.Panel();
			this.m_lblDirection = new System.Windows.Forms.Label();
			this.m_rbtnHorizontal = new System.Windows.Forms.RadioButton();
			this.m_rbtnVertical = new System.Windows.Forms.RadioButton();
			this.m_lblBandWidth = new System.Windows.Forms.Label();
			this.m_tbxBandWidth = new MyCAM.Editor.DebouncedNumericUpDown();
			this.m_pnlManual = new System.Windows.Forms.Panel();
			this.m_lblFlagPath = new System.Windows.Forms.Label();
			this.m_tsLayer = new System.Windows.Forms.ToolStrip();
			this.m_tsbLayer1 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayer2 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayer3 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayer4 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayer5 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayer6 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayer7 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayer8 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayer9 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayer10 = new System.Windows.Forms.ToolStripButton();
			this.m_tsbLayerNone = new System.Windows.Forms.ToolStripButton();
			this.m_tsbNeedProcess = new System.Windows.Forms.ToolStripButton();
			((System.ComponentModel.ISupportInitialize)(this.m_dgvPaths)).BeginInit();
			this.m_gbxSortingMethod.SuspendLayout();
			this.m_pnlCylinderSort.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_picCylinderPreview)).BeginInit();
			this.m_pnlSortingOrder.SuspendLayout();
			this.m_pnlTubeDirection.SuspendLayout();
			this.m_pnlSortingDirection.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_tbxBandWidth)).BeginInit();
			this.m_pnlManual.SuspendLayout();
			this.m_tsLayer.SuspendLayout();
			this.SuspendLayout();
			// 
			// m_dgvPaths
			// 
			this.m_dgvPaths.AllowDrop = true;
			this.m_dgvPaths.AllowUserToAddRows = false;
			this.m_dgvPaths.AllowUserToDeleteRows = false;
			this.m_dgvPaths.AllowUserToResizeColumns = false;
			this.m_dgvPaths.AllowUserToResizeRows = false;
			this.m_dgvPaths.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
			this.m_dgvPaths.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.m_colNewOrder,
            this.m_colTechLayer,
            this.m_colProcessPath});
			this.m_dgvPaths.Location = new System.Drawing.Point(12, 12);
			this.m_dgvPaths.Name = "m_dgvPaths";
			this.m_dgvPaths.ReadOnly = true;
			this.m_dgvPaths.RowHeadersVisible = false;
			this.m_dgvPaths.RowHeadersWidth = 51;
			this.m_dgvPaths.RowTemplate.Height = 27;
			this.m_dgvPaths.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
			this.m_dgvPaths.Size = new System.Drawing.Size(308, 360);
			this.m_dgvPaths.TabIndex = 0;
			// 
			// m_colNewOrder
			// 
			this.m_colNewOrder.HeaderText = "順序";
			this.m_colNewOrder.MinimumWidth = 6;
			this.m_colNewOrder.Name = "m_colNewOrder";
			this.m_colNewOrder.ReadOnly = true;
			this.m_colNewOrder.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
			this.m_colNewOrder.Width = 50;
			// 
			// m_colTechLayer
			// 
			this.m_colTechLayer.HeaderText = "圖層";
			this.m_colTechLayer.MinimumWidth = 6;
			this.m_colTechLayer.Name = "m_colTechLayer";
			this.m_colTechLayer.ReadOnly = true;
			this.m_colTechLayer.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
			this.m_colTechLayer.Width = 80;
			// 
			// m_colProcessPath
			// 
			dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleCenter;
			dataGridViewCellStyle1.Font = new System.Drawing.Font("新細明體", 13F, System.Drawing.FontStyle.Bold);
			this.m_colProcessPath.DefaultCellStyle = dataGridViewCellStyle1;
			this.m_colProcessPath.HeaderText = "加工";
			this.m_colProcessPath.MinimumWidth = 6;
			this.m_colProcessPath.Name = "m_colProcessPath";
			this.m_colProcessPath.ReadOnly = true;
			this.m_colProcessPath.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
			this.m_colProcessPath.Width = 80;
			// 
			// m_gbxSortingMethod
			// 
			this.m_gbxSortingMethod.Controls.Add(this.m_rbtnCylinderSort);
			this.m_gbxSortingMethod.Controls.Add(this.m_rbtnShorterstDistance);
			this.m_gbxSortingMethod.Controls.Add(this.m_rbtnManual);
			this.m_gbxSortingMethod.Location = new System.Drawing.Point(329, 12);
			this.m_gbxSortingMethod.Name = "m_gbxSortingMethod";
			this.m_gbxSortingMethod.Size = new System.Drawing.Size(328, 52);
			this.m_gbxSortingMethod.TabIndex = 2;
			this.m_gbxSortingMethod.TabStop = false;
			this.m_gbxSortingMethod.Text = "排序方法";
			// 
			// m_rbtnCylinderSort
			// 
			this.m_rbtnCylinderSort.AutoSize = true;
			this.m_rbtnCylinderSort.Location = new System.Drawing.Point(227, 24);
			this.m_rbtnCylinderSort.Name = "m_rbtnCylinderSort";
			this.m_rbtnCylinderSort.Size = new System.Drawing.Size(88, 19);
			this.m_rbtnCylinderSort.TabIndex = 2;
			this.m_rbtnCylinderSort.TabStop = true;
			this.m_rbtnCylinderSort.Text = "圓管排序";
			this.m_rbtnCylinderSort.UseVisualStyleBackColor = true;
			this.m_rbtnCylinderSort.CheckedChanged += new System.EventHandler(this.m_rbtnCylinderSort_CheckedChanged);
			// 
			// m_rbtnShorterstDistance
			// 
			this.m_rbtnShorterstDistance.AutoSize = true;
			this.m_rbtnShorterstDistance.Location = new System.Drawing.Point(133, 24);
			this.m_rbtnShorterstDistance.Name = "m_rbtnShorterstDistance";
			this.m_rbtnShorterstDistance.Size = new System.Drawing.Size(88, 19);
			this.m_rbtnShorterstDistance.TabIndex = 1;
			this.m_rbtnShorterstDistance.TabStop = true;
			this.m_rbtnShorterstDistance.Text = "最短距離";
			this.m_rbtnShorterstDistance.UseVisualStyleBackColor = true;
			this.m_rbtnShorterstDistance.CheckedChanged += new System.EventHandler(this.m_rbtnShorterstDistance_CheckedChanged);
			// 
			// m_rbtnManual
			// 
			this.m_rbtnManual.AutoSize = true;
			this.m_rbtnManual.Location = new System.Drawing.Point(6, 24);
			this.m_rbtnManual.Name = "m_rbtnManual";
			this.m_rbtnManual.Size = new System.Drawing.Size(118, 19);
			this.m_rbtnManual.TabIndex = 0;
			this.m_rbtnManual.TabStop = true;
			this.m_rbtnManual.Text = "手動指定順序";
			this.m_rbtnManual.UseVisualStyleBackColor = true;
			this.m_rbtnManual.CheckedChanged += new System.EventHandler(this.m_rbtnManual_CheckedChanged);
			// 
			// m_btnMoveToTop
			// 
			this.m_btnMoveToTop.Location = new System.Drawing.Point(12, 378);
			this.m_btnMoveToTop.Name = "m_btnMoveToTop";
			this.m_btnMoveToTop.Size = new System.Drawing.Size(141, 48);
			this.m_btnMoveToTop.TabIndex = 3;
			this.m_btnMoveToTop.Text = "移至頂端";
			this.m_btnMoveToTop.UseVisualStyleBackColor = true;
			this.m_btnMoveToTop.Click += new System.EventHandler(this.m_btnMoveToTop_Click);
			// 
			// m_btnMoveUp
			// 
			this.m_btnMoveUp.Location = new System.Drawing.Point(161, 378);
			this.m_btnMoveUp.Name = "m_btnMoveUp";
			this.m_btnMoveUp.Size = new System.Drawing.Size(75, 48);
			this.m_btnMoveUp.TabIndex = 4;
			this.m_btnMoveUp.Text = "上移";
			this.m_btnMoveUp.UseVisualStyleBackColor = true;
			this.m_btnMoveUp.Click += new System.EventHandler(this.m_btnMoveUp_Click);
			// 
			// m_btnMoveDown
			// 
			this.m_btnMoveDown.Location = new System.Drawing.Point(242, 378);
			this.m_btnMoveDown.Name = "m_btnMoveDown";
			this.m_btnMoveDown.Size = new System.Drawing.Size(75, 48);
			this.m_btnMoveDown.TabIndex = 5;
			this.m_btnMoveDown.Text = "下移";
			this.m_btnMoveDown.UseVisualStyleBackColor = true;
			this.m_btnMoveDown.Click += new System.EventHandler(this.m_btnMoveDown_Click);
			// 
			// m_btnSort
			// 
			this.m_btnSort.Location = new System.Drawing.Point(582, 224);
			this.m_btnSort.Name = "m_btnSort";
			this.m_btnSort.Size = new System.Drawing.Size(75, 48);
			this.m_btnSort.TabIndex = 7;
			this.m_btnSort.Text = "排序";
			this.m_btnSort.UseVisualStyleBackColor = true;
			this.m_btnSort.Click += new System.EventHandler(this.m_btnSort_Click);
			// 
			// m_btnSetFlag
			// 
			this.m_btnSetFlag.ImageAlign = System.Drawing.ContentAlignment.MiddleRight;
			this.m_btnSetFlag.Location = new System.Drawing.Point(21, 43);
			this.m_btnSetFlag.Name = "m_btnSetFlag";
			this.m_btnSetFlag.Size = new System.Drawing.Size(241, 48);
			this.m_btnSetFlag.TabIndex = 8;
			this.m_btnSetFlag.Text = "設為旗標";
			this.m_btnSetFlag.UseVisualStyleBackColor = true;
			this.m_btnSetFlag.Click += new System.EventHandler(this.m_btnSetFlag_Click);
			// 
			// m_btnMoveAfterFlag
			// 
			this.m_btnMoveAfterFlag.ImageAlign = System.Drawing.ContentAlignment.MiddleRight;
			this.m_btnMoveAfterFlag.Location = new System.Drawing.Point(21, 102);
			this.m_btnMoveAfterFlag.Name = "m_btnMoveAfterFlag";
			this.m_btnMoveAfterFlag.Size = new System.Drawing.Size(241, 48);
			this.m_btnMoveAfterFlag.TabIndex = 9;
			this.m_btnMoveAfterFlag.Text = "排到旗標後";
			this.m_btnMoveAfterFlag.UseVisualStyleBackColor = true;
			this.m_btnMoveAfterFlag.Click += new System.EventHandler(this.m_btnMoveAfterFlag_Click);
			// 
			// m_pnlCylinderSort
			// 
			this.m_pnlCylinderSort.Controls.Add(this.m_picCylinderPreview);
			this.m_pnlCylinderSort.Controls.Add(this.m_pnlSortingOrder);
			this.m_pnlCylinderSort.Controls.Add(this.m_pnlTubeDirection);
			this.m_pnlCylinderSort.Controls.Add(this.m_pnlSortingDirection);
			this.m_pnlCylinderSort.Controls.Add(this.m_lblBandWidth);
			this.m_pnlCylinderSort.Controls.Add(this.m_tbxBandWidth);
			this.m_pnlCylinderSort.Location = new System.Drawing.Point(329, 68);
			this.m_pnlCylinderSort.Name = "m_pnlCylinderSort";
			this.m_pnlCylinderSort.Size = new System.Drawing.Size(328, 355);
			this.m_pnlCylinderSort.TabIndex = 10;
			// 
			// m_picCylinderPreview
			// 
			this.m_picCylinderPreview.Location = new System.Drawing.Point(11, 174);
			this.m_picCylinderPreview.Name = "m_picCylinderPreview";
			this.m_picCylinderPreview.Size = new System.Drawing.Size(172, 167);
			this.m_picCylinderPreview.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
			this.m_picCylinderPreview.TabIndex = 14;
			this.m_picCylinderPreview.TabStop = false;
			// 
			// m_pnlSortingOrder
			// 
			this.m_pnlSortingOrder.Controls.Add(this.m_pnlOrder);
			this.m_pnlSortingOrder.Controls.Add(this.m_rbtnDownOrUnderClockWise);
			this.m_pnlSortingOrder.Controls.Add(this.m_rbtnUpORClockWise);
			this.m_pnlSortingOrder.Location = new System.Drawing.Point(3, 83);
			this.m_pnlSortingOrder.Name = "m_pnlSortingOrder";
			this.m_pnlSortingOrder.Size = new System.Drawing.Size(288, 34);
			this.m_pnlSortingOrder.TabIndex = 13;
			// 
			// m_pnlOrder
			// 
			this.m_pnlOrder.AutoSize = true;
			this.m_pnlOrder.Location = new System.Drawing.Point(5, 9);
			this.m_pnlOrder.Name = "m_pnlOrder";
			this.m_pnlOrder.Size = new System.Drawing.Size(67, 15);
			this.m_pnlOrder.TabIndex = 3;
			this.m_pnlOrder.Text = "軸向順序";
			// 
			// m_rbtnDownOrUnderClockWise
			// 
			this.m_rbtnDownOrUnderClockWise.AutoSize = true;
			this.m_rbtnDownOrUnderClockWise.Location = new System.Drawing.Point(172, 7);
			this.m_rbtnDownOrUnderClockWise.Name = "m_rbtnDownOrUnderClockWise";
			this.m_rbtnDownOrUnderClockWise.Size = new System.Drawing.Size(88, 19);
			this.m_rbtnDownOrUnderClockWise.TabIndex = 1;
			this.m_rbtnDownOrUnderClockWise.TabStop = true;
			this.m_rbtnDownOrUnderClockWise.Text = "從下往上";
			this.m_rbtnDownOrUnderClockWise.UseVisualStyleBackColor = true;
			// 
			// m_rbtnUpORClockWise
			// 
			this.m_rbtnUpORClockWise.AutoSize = true;
			this.m_rbtnUpORClockWise.Location = new System.Drawing.Point(78, 7);
			this.m_rbtnUpORClockWise.Name = "m_rbtnUpORClockWise";
			this.m_rbtnUpORClockWise.Size = new System.Drawing.Size(88, 19);
			this.m_rbtnUpORClockWise.TabIndex = 0;
			this.m_rbtnUpORClockWise.TabStop = true;
			this.m_rbtnUpORClockWise.Text = "從上往下";
			this.m_rbtnUpORClockWise.UseVisualStyleBackColor = true;
			this.m_rbtnUpORClockWise.CheckedChanged += new System.EventHandler(this.m_rbtnUpORClockWise_CheckedChanged);
			// 
			// m_pnlTubeDirection
			// 
			this.m_pnlTubeDirection.Controls.Add(this.m_rbtnZCoord);
			this.m_pnlTubeDirection.Controls.Add(this.m_lblTubeDirection);
			this.m_pnlTubeDirection.Controls.Add(this.m_rbtnYCoord);
			this.m_pnlTubeDirection.Controls.Add(this.m_rbtnXCoord);
			this.m_pnlTubeDirection.Location = new System.Drawing.Point(3, 43);
			this.m_pnlTubeDirection.Name = "m_pnlTubeDirection";
			this.m_pnlTubeDirection.Size = new System.Drawing.Size(288, 34);
			this.m_pnlTubeDirection.TabIndex = 13;
			// 
			// m_rbtnZCoord
			// 
			this.m_rbtnZCoord.AutoSize = true;
			this.m_rbtnZCoord.Location = new System.Drawing.Point(196, 7);
			this.m_rbtnZCoord.Name = "m_rbtnZCoord";
			this.m_rbtnZCoord.Size = new System.Drawing.Size(52, 19);
			this.m_rbtnZCoord.TabIndex = 4;
			this.m_rbtnZCoord.TabStop = true;
			this.m_rbtnZCoord.Text = "Z軸";
			this.m_rbtnZCoord.UseVisualStyleBackColor = true;
			// 
			// m_lblTubeDirection
			// 
			this.m_lblTubeDirection.AutoSize = true;
			this.m_lblTubeDirection.Location = new System.Drawing.Point(5, 9);
			this.m_lblTubeDirection.Name = "m_lblTubeDirection";
			this.m_lblTubeDirection.Size = new System.Drawing.Size(67, 15);
			this.m_lblTubeDirection.TabIndex = 3;
			this.m_lblTubeDirection.Text = "圓管軸向";
			// 
			// m_rbtnYCoord
			// 
			this.m_rbtnYCoord.AutoSize = true;
			this.m_rbtnYCoord.Location = new System.Drawing.Point(137, 7);
			this.m_rbtnYCoord.Name = "m_rbtnYCoord";
			this.m_rbtnYCoord.Size = new System.Drawing.Size(53, 19);
			this.m_rbtnYCoord.TabIndex = 1;
			this.m_rbtnYCoord.TabStop = true;
			this.m_rbtnYCoord.Text = "Y軸";
			this.m_rbtnYCoord.UseVisualStyleBackColor = true;
			// 
			// m_rbtnXCoord
			// 
			this.m_rbtnXCoord.AutoSize = true;
			this.m_rbtnXCoord.Location = new System.Drawing.Point(78, 7);
			this.m_rbtnXCoord.Name = "m_rbtnXCoord";
			this.m_rbtnXCoord.Size = new System.Drawing.Size(53, 19);
			this.m_rbtnXCoord.TabIndex = 0;
			this.m_rbtnXCoord.TabStop = true;
			this.m_rbtnXCoord.Text = "X軸";
			this.m_rbtnXCoord.UseVisualStyleBackColor = true;
			// 
			// m_pnlSortingDirection
			// 
			this.m_pnlSortingDirection.Controls.Add(this.m_lblDirection);
			this.m_pnlSortingDirection.Controls.Add(this.m_rbtnHorizontal);
			this.m_pnlSortingDirection.Controls.Add(this.m_rbtnVertical);
			this.m_pnlSortingDirection.Location = new System.Drawing.Point(3, 3);
			this.m_pnlSortingDirection.Name = "m_pnlSortingDirection";
			this.m_pnlSortingDirection.Size = new System.Drawing.Size(288, 34);
			this.m_pnlSortingDirection.TabIndex = 12;
			// 
			// m_lblDirection
			// 
			this.m_lblDirection.AutoSize = true;
			this.m_lblDirection.Location = new System.Drawing.Point(5, 9);
			this.m_lblDirection.Name = "m_lblDirection";
			this.m_lblDirection.Size = new System.Drawing.Size(67, 15);
			this.m_lblDirection.TabIndex = 3;
			this.m_lblDirection.Text = "排序方向";
			// 
			// m_rbtnHorizontal
			// 
			this.m_rbtnHorizontal.AutoSize = true;
			this.m_rbtnHorizontal.Location = new System.Drawing.Point(142, 9);
			this.m_rbtnHorizontal.Name = "m_rbtnHorizontal";
			this.m_rbtnHorizontal.Size = new System.Drawing.Size(58, 19);
			this.m_rbtnHorizontal.TabIndex = 1;
			this.m_rbtnHorizontal.TabStop = true;
			this.m_rbtnHorizontal.Text = "水平";
			this.m_rbtnHorizontal.UseVisualStyleBackColor = true;
			this.m_rbtnHorizontal.CheckedChanged += new System.EventHandler(this.m_rbtnHorizontal_CheckedChanged);
			// 
			// m_rbtnVertical
			// 
			this.m_rbtnVertical.AutoSize = true;
			this.m_rbtnVertical.Location = new System.Drawing.Point(78, 9);
			this.m_rbtnVertical.Name = "m_rbtnVertical";
			this.m_rbtnVertical.Size = new System.Drawing.Size(58, 19);
			this.m_rbtnVertical.TabIndex = 0;
			this.m_rbtnVertical.TabStop = true;
			this.m_rbtnVertical.Text = "垂直";
			this.m_rbtnVertical.UseVisualStyleBackColor = true;
			this.m_rbtnVertical.CheckedChanged += new System.EventHandler(this.m_rbtnVertical_CheckedChanged);
			// 
			// m_lblBandWidth
			// 
			this.m_lblBandWidth.AutoSize = true;
			this.m_lblBandWidth.Location = new System.Drawing.Point(8, 135);
			this.m_lblBandWidth.Name = "m_lblBandWidth";
			this.m_lblBandWidth.Size = new System.Drawing.Size(67, 15);
			this.m_lblBandWidth.TabIndex = 4;
			this.m_lblBandWidth.Text = "分組間距";
			// 
			// m_tbxBandWidth
			// 
			this.m_tbxBandWidth.DecimalPlaces = 3;
			this.m_tbxBandWidth.Location = new System.Drawing.Point(81, 132);
			this.m_tbxBandWidth.Maximum = new decimal(new int[] {
            99999,
            0,
            0,
            0});
			this.m_tbxBandWidth.Minimum = new decimal(new int[] {
            99999,
            0,
            0,
            -2147483648});
			this.m_tbxBandWidth.Name = "m_tbxBandWidth";
			this.m_tbxBandWidth.RestrictInvalidCharacters = false;
			this.m_tbxBandWidth.Size = new System.Drawing.Size(145, 25);
			this.m_tbxBandWidth.TabIndex = 2;
			// 
			// m_pnlManual
			// 
			this.m_pnlManual.Controls.Add(this.m_lblFlagPath);
			this.m_pnlManual.Controls.Add(this.m_btnMoveAfterFlag);
			this.m_pnlManual.Controls.Add(this.m_btnSetFlag);
			this.m_pnlManual.Location = new System.Drawing.Point(329, 68);
			this.m_pnlManual.Name = "m_pnlManual";
			this.m_pnlManual.Size = new System.Drawing.Size(328, 165);
			this.m_pnlManual.TabIndex = 11;
			// 
			// m_lblFlagPath
			// 
			this.m_lblFlagPath.AutoSize = true;
			this.m_lblFlagPath.Location = new System.Drawing.Point(18, 16);
			this.m_lblFlagPath.Name = "m_lblFlagPath";
			this.m_lblFlagPath.Size = new System.Drawing.Size(127, 15);
			this.m_lblFlagPath.TabIndex = 10;
			this.m_lblFlagPath.Text = "目前旗標：未設定";
			// 
			// m_tsLayer
			// 
			this.m_tsLayer.Dock = System.Windows.Forms.DockStyle.Right;
			this.m_tsLayer.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
			this.m_tsLayer.ImageScalingSize = new System.Drawing.Size(20, 20);
			this.m_tsLayer.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.m_tsbLayer1,
            this.m_tsbLayer2,
            this.m_tsbLayer3,
            this.m_tsbLayer4,
            this.m_tsbLayer5,
            this.m_tsbLayer6,
            this.m_tsbLayer7,
            this.m_tsbLayer8,
            this.m_tsbLayer9,
            this.m_tsbLayer10,
            this.m_tsbLayerNone,
            this.m_tsbNeedProcess});
			this.m_tsLayer.Location = new System.Drawing.Point(687, 0);
			this.m_tsLayer.Name = "m_tsLayer";
			this.m_tsLayer.Size = new System.Drawing.Size(25, 435);
			this.m_tsLayer.TabIndex = 12;
			this.m_tsLayer.Text = "toolStrip1";
			// 
			// m_tsbLayer1
			// 
			this.m_tsbLayer1.AutoSize = false;
			this.m_tsbLayer1.BackColor = System.Drawing.Color.Blue;
			this.m_tsbLayer1.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer1.ForeColor = System.Drawing.Color.White;
			this.m_tsbLayer1.Name = "m_tsbLayer1";
			this.m_tsbLayer1.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer1.Text = "1";
			this.m_tsbLayer1.Click += new System.EventHandler(this.m_tsbLayer1_Click);
			// 
			// m_tsbLayer2
			// 
			this.m_tsbLayer2.AutoSize = false;
			this.m_tsbLayer2.BackColor = System.Drawing.Color.Orange;
			this.m_tsbLayer2.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer2.Name = "m_tsbLayer2";
			this.m_tsbLayer2.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer2.Text = "2";
			this.m_tsbLayer2.Click += new System.EventHandler(this.m_tsbLayer2_Click);
			// 
			// m_tsbLayer3
			// 
			this.m_tsbLayer3.AutoSize = false;
			this.m_tsbLayer3.BackColor = System.Drawing.Color.Purple;
			this.m_tsbLayer3.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer3.ForeColor = System.Drawing.Color.White;
			this.m_tsbLayer3.Name = "m_tsbLayer3";
			this.m_tsbLayer3.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer3.Text = "3";
			this.m_tsbLayer3.Click += new System.EventHandler(this.m_tsbLayer3_Click);
			// 
			// m_tsbLayer4
			// 
			this.m_tsbLayer4.AutoSize = false;
			this.m_tsbLayer4.BackColor = System.Drawing.Color.Yellow;
			this.m_tsbLayer4.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer4.Name = "m_tsbLayer4";
			this.m_tsbLayer4.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer4.Text = "4";
			this.m_tsbLayer4.Click += new System.EventHandler(this.m_tsbLayer4_Click);
			// 
			// m_tsbLayer5
			// 
			this.m_tsbLayer5.AutoSize = false;
			this.m_tsbLayer5.BackColor = System.Drawing.Color.Green;
			this.m_tsbLayer5.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer5.ForeColor = System.Drawing.Color.White;
			this.m_tsbLayer5.Name = "m_tsbLayer5";
			this.m_tsbLayer5.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer5.Text = "5";
			this.m_tsbLayer5.Click += new System.EventHandler(this.m_tsbLayer5_Click);
			// 
			// m_tsbLayer6
			// 
			this.m_tsbLayer6.AutoSize = false;
			this.m_tsbLayer6.BackColor = System.Drawing.Color.Tomato;
			this.m_tsbLayer6.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer6.Name = "m_tsbLayer6";
			this.m_tsbLayer6.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer6.Text = "6";
			this.m_tsbLayer6.Click += new System.EventHandler(this.m_tsbLayer6_Click);
			// 
			// m_tsbLayer7
			// 
			this.m_tsbLayer7.AutoSize = false;
			this.m_tsbLayer7.BackColor = System.Drawing.Color.GreenYellow;
			this.m_tsbLayer7.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer7.Name = "m_tsbLayer7";
			this.m_tsbLayer7.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer7.Text = "7";
			this.m_tsbLayer7.Click += new System.EventHandler(this.m_tsbLayer7_Click);
			// 
			// m_tsbLayer8
			// 
			this.m_tsbLayer8.AutoSize = false;
			this.m_tsbLayer8.BackColor = System.Drawing.Color.Sienna;
			this.m_tsbLayer8.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer8.ForeColor = System.Drawing.Color.White;
			this.m_tsbLayer8.Name = "m_tsbLayer8";
			this.m_tsbLayer8.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer8.Text = "8";
			this.m_tsbLayer8.Click += new System.EventHandler(this.m_tsbLayer8_Click);
			// 
			// m_tsbLayer9
			// 
			this.m_tsbLayer9.AutoSize = false;
			this.m_tsbLayer9.BackColor = System.Drawing.Color.Fuchsia;
			this.m_tsbLayer9.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer9.Name = "m_tsbLayer9";
			this.m_tsbLayer9.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer9.Text = "9";
			this.m_tsbLayer9.Click += new System.EventHandler(this.m_tsbLayer9_Click);
			// 
			// m_tsbLayer10
			// 
			this.m_tsbLayer10.AutoSize = false;
			this.m_tsbLayer10.BackColor = System.Drawing.Color.Cyan;
			this.m_tsbLayer10.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayer10.Name = "m_tsbLayer10";
			this.m_tsbLayer10.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayer10.Text = "10";
			this.m_tsbLayer10.Click += new System.EventHandler(this.m_tsbLayer10_Click);
			// 
			// m_tsbLayerNone
			// 
			this.m_tsbLayerNone.AutoSize = false;
			this.m_tsbLayerNone.BackColor = System.Drawing.Color.White;
			this.m_tsbLayerNone.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbLayerNone.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.m_tsbLayerNone.ForeColor = System.Drawing.Color.Red;
			this.m_tsbLayerNone.Name = "m_tsbLayerNone";
			this.m_tsbLayerNone.Size = new System.Drawing.Size(24, 24);
			this.m_tsbLayerNone.Text = "X";
			this.m_tsbLayerNone.Click += new System.EventHandler(this.m_tsbLayerNone_Click);
			// 
			// m_tsbNeedProcess
			// 
			this.m_tsbNeedProcess.AutoSize = false;
			this.m_tsbNeedProcess.BackColor = System.Drawing.Color.White;
			this.m_tsbNeedProcess.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
			this.m_tsbNeedProcess.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
			this.m_tsbNeedProcess.ForeColor = System.Drawing.Color.Blue;
			this.m_tsbNeedProcess.Name = "m_tsbNeedProcess";
			this.m_tsbNeedProcess.Size = new System.Drawing.Size(24, 24);
			this.m_tsbNeedProcess.Text = "✓";
			this.m_tsbNeedProcess.Click += new System.EventHandler(this.m_tsbNeedProcess_Click);
			// 
			// PathOrderDlg
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(712, 435);
			this.Controls.Add(this.m_btnSort);
			this.Controls.Add(this.m_tsLayer);
			this.Controls.Add(this.m_btnMoveDown);
			this.Controls.Add(this.m_btnMoveUp);
			this.Controls.Add(this.m_btnMoveToTop);
			this.Controls.Add(this.m_gbxSortingMethod);
			this.Controls.Add(this.m_dgvPaths);
			this.Controls.Add(this.m_pnlCylinderSort);
			this.Controls.Add(this.m_pnlManual);
			this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow;
			this.Name = "PathOrderDlg";
			this.ShowIcon = false;
			this.Text = "路徑排序";
			this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.PathOrderDlg_FormClosing);
			((System.ComponentModel.ISupportInitialize)(this.m_dgvPaths)).EndInit();
			this.m_gbxSortingMethod.ResumeLayout(false);
			this.m_gbxSortingMethod.PerformLayout();
			this.m_pnlCylinderSort.ResumeLayout(false);
			this.m_pnlCylinderSort.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_picCylinderPreview)).EndInit();
			this.m_pnlSortingOrder.ResumeLayout(false);
			this.m_pnlSortingOrder.PerformLayout();
			this.m_pnlTubeDirection.ResumeLayout(false);
			this.m_pnlTubeDirection.PerformLayout();
			this.m_pnlSortingDirection.ResumeLayout(false);
			this.m_pnlSortingDirection.PerformLayout();
			((System.ComponentModel.ISupportInitialize)(this.m_tbxBandWidth)).EndInit();
			this.m_pnlManual.ResumeLayout(false);
			this.m_pnlManual.PerformLayout();
			this.m_tsLayer.ResumeLayout(false);
			this.m_tsLayer.PerformLayout();
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion

		private DraggableGridView m_dgvPaths;
		private System.Windows.Forms.GroupBox m_gbxSortingMethod;
		private System.Windows.Forms.RadioButton m_rbtnCylinderSort;
		private System.Windows.Forms.RadioButton m_rbtnShorterstDistance;
		private System.Windows.Forms.RadioButton m_rbtnManual;
		private System.Windows.Forms.Button m_btnMoveToTop;
		private System.Windows.Forms.Button m_btnMoveUp;
		private System.Windows.Forms.Button m_btnMoveDown;
		private System.Windows.Forms.Button m_btnSort;
		private System.Windows.Forms.Button m_btnSetFlag;
		private System.Windows.Forms.Button m_btnMoveAfterFlag;
		private System.Windows.Forms.Panel m_pnlCylinderSort;
		private System.Windows.Forms.Panel m_pnlManual;
		private System.Windows.Forms.RadioButton m_rbtnHorizontal;
		private System.Windows.Forms.RadioButton m_rbtnVertical;
		private DebouncedNumericUpDown m_tbxBandWidth;
		private System.Windows.Forms.Label m_lblBandWidth;
		private System.Windows.Forms.Label m_lblDirection;
		private System.Windows.Forms.Label m_lblFlagPath;
		private System.Windows.Forms.Panel m_pnlSortingDirection;
		private System.Windows.Forms.Panel m_pnlTubeDirection;
		private System.Windows.Forms.RadioButton m_rbtnZCoord;
		private System.Windows.Forms.Label m_lblTubeDirection;
		private System.Windows.Forms.RadioButton m_rbtnYCoord;
		private System.Windows.Forms.RadioButton m_rbtnXCoord;
		private System.Windows.Forms.Panel m_pnlSortingOrder;
		private System.Windows.Forms.Label m_pnlOrder;
		private System.Windows.Forms.RadioButton m_rbtnDownOrUnderClockWise;
		private System.Windows.Forms.RadioButton m_rbtnUpORClockWise;
		private System.Windows.Forms.DataGridViewTextBoxColumn m_colNewOrder;
		private System.Windows.Forms.DataGridViewTextBoxColumn m_colTechLayer;
		private System.Windows.Forms.DataGridViewTextBoxColumn m_colProcessPath;
		private System.Windows.Forms.PictureBox m_picCylinderPreview;
		private System.Windows.Forms.ToolStrip m_tsLayer;
		private System.Windows.Forms.ToolStripButton m_tsbLayer1;
		private System.Windows.Forms.ToolStripButton m_tsbLayer2;
		private System.Windows.Forms.ToolStripButton m_tsbLayer3;
		private System.Windows.Forms.ToolStripButton m_tsbLayer4;
		private System.Windows.Forms.ToolStripButton m_tsbLayer5;
		private System.Windows.Forms.ToolStripButton m_tsbLayer6;
		private System.Windows.Forms.ToolStripButton m_tsbLayer7;
		private System.Windows.Forms.ToolStripButton m_tsbLayer8;
		private System.Windows.Forms.ToolStripButton m_tsbLayer9;
		private System.Windows.Forms.ToolStripButton m_tsbLayer10;
		private System.Windows.Forms.ToolStripButton m_tsbLayerNone;
		private System.Windows.Forms.ToolStripButton m_tsbNeedProcess;
	}
}
