using System;
using System.Collections.Generic;
using System.Windows.Forms;
using MyCAM.Helper;

namespace MyCAM.Editor.Dialog
{
	internal partial class StartPointDlg : ActionDialogBase
	{
		public StartPointDlg()
		{
			InitializeComponent();
			ApplyLanguage();
			m_numTolerance.Maximum = decimal.MaxValue;
			m_numTolerance.Minimum = 0;
		}

		/// <summary>
		/// The user switched between picking the start point and choosing it automatically.
		/// </summary>
		public event Action ModeChanged;

		/// <summary>
		/// The user applied the automatic choice to the selected paths.
		/// </summary>
		public event Action ApplyRequested;

		/// <summary>
		/// The user checked (true) or unchecked (false) a strategy.
		/// </summary>
		public event Action<StartPointSelectStrategy, bool> AddOrRemoveStrategy;

		/// <summary>
		/// The user raised (true) or lowered (false) the priority of a strategy.
		/// </summary>
		public event Action<StartPointSelectStrategy, bool> IncreaseOrDecreasePriority;

		/// <summary>
		/// The user changed the tolerance of the automatic choice.
		/// </summary>
		public event Action<double> ToleranceChanged;

		void m_clbStrategy_Format( object sender, ListControlConvertEventArgs e )
		{
			StartPointSelectStrategy strategy = (StartPointSelectStrategy)e.ListItem;

			switch( strategy ) {
				case StartPointSelectStrategy.LongestSegmentMidpoint:
					e.Value = m_LanguageManager.TryGetString( "LongestSegmentMidpoint", "長邊中點" );
					break;
				case StartPointSelectStrategy.XNegative:
					e.Value = m_LanguageManager.TryGetString( "XNegative", "最小X座標" );
					break;
				case StartPointSelectStrategy.XPositive:
					e.Value = m_LanguageManager.TryGetString( "XPositive", "最大X座標" );
					break;
				case StartPointSelectStrategy.YNegative:
					e.Value = m_LanguageManager.TryGetString( "YNegative", "最小Y座標" );
					break;
				case StartPointSelectStrategy.YPositive:
					e.Value = m_LanguageManager.TryGetString( "YPositive", "最大Y座標" );
					break;
				case StartPointSelectStrategy.ZNegative:
					e.Value = m_LanguageManager.TryGetString( "ZNegative", "最小Z座標" );
					break;
				case StartPointSelectStrategy.ZPositive:
					e.Value = m_LanguageManager.TryGetString( "ZPositive", "最大Z座標" );
					break;
				default:
					e.Value = e.ListItem.ToString();
					break;
			}
		}
		/// <summary>
		/// Show the mode and the strategies without raising events; null when there is nothing to edit.
		/// </summary>
		public void ResetParam( StartPointParam param )
		{
			using( BeginFill() ) {
				m_Param = param;
				if( m_Param == null ) {
					m_pnlStartPoint.Enabled = false;
					return;
				}
				m_pnlStartPoint.Enabled = true;

				m_rdoManualSelect.Enabled = m_Param.IsSingleSelectMode;
				m_rdoManualSelect.Checked = !m_Param.IsAutoMode;
				m_rdoAutoSelect.Checked = m_Param.IsAutoMode;
				m_pnlAutoSelect.Enabled = m_Param.IsAutoMode;

				m_numTolerance.SilentSetValue = (decimal)m_Param.Tolerance;

				ResetPriorityRuleList();
				UpdateControlState();
			}
		}

		void ResetPriorityRuleList()
		{
			StartPointSelectStrategy? selectedStrategy = GetSelectedStrategy();
			m_clbStrategy.Items.Clear();


			foreach( StartPointSelectStrategy strategy in m_Param.Strategies ) {
				m_clbStrategy.Items.Add( strategy, true );
			}

			foreach( StartPointSelectStrategy strategy in Enum.GetValues( typeof( StartPointSelectStrategy ) ) ) {
				if( !m_Param.Strategies.Contains( strategy ) ) {
					m_clbStrategy.Items.Add( strategy, false );
				}
			}

			for( int i = 0; i < m_clbStrategy.Items.Count; ++i ) {
				if( (StartPointSelectStrategy)m_clbStrategy.Items[ i ] == selectedStrategy ) {
					m_clbStrategy.SelectedIndex = i;
					break;
				}
			}
		}

		void UpdateControlState()
		{
			StartPointSelectStrategy? selectedStrategy = GetSelectedStrategy();
			int priorityIndex = GetSelectedStrategy().HasValue
				? m_Param.Strategies.IndexOf( GetSelectedStrategy().Value )
				: -1;

			m_btnIncreasePriority.Enabled = priorityIndex > 0;
			m_btnDecreasePriority.Enabled = priorityIndex >= 0 && priorityIndex < m_Param.Strategies.Count - 1;
			m_btnApply.Enabled = m_Param.Strategies.Count > 0;
		}
		#region UI events

		void m_rdoManualSelect_CheckedChanged( object sender, EventArgs e )
		{
			if( m_Param == null || !m_rdoManualSelect.Checked || !m_Param.IsAutoMode ) {
				return;
			}
			RaiseToAction( () => ModeChanged?.Invoke() );
		}

		void m_rdoAutoSelect_CheckedChanged( object sender, EventArgs e )
		{
			if( m_Param == null || !m_rdoAutoSelect.Checked || m_Param.IsAutoMode ) {
				return;
			}
			RaiseToAction( () => ModeChanged?.Invoke() );
		}

		void m_clbStrategy_ItemCheck( object sender, ItemCheckEventArgs e )
		{
			if( IsFilling || m_Param == null ) {
				return;
			}

			StartPointSelectStrategy strategy = (StartPointSelectStrategy)m_clbStrategy.Items[ e.Index ];

			// invoke action after winform UI Check event, to prevent conflict of CheckBoxList
			BeginInvoke( new Action( () =>
			{
				if( !IsDisposed && IsHandleCreated ) {
					AddOrRemoveStrategy?.Invoke( strategy, e.NewValue == CheckState.Checked );
				}
			} ) );
		}

		void m_clbStrategy_SelectedIndexChanged( object sender, EventArgs e )
		{
			if( IsFilling || m_Param == null ) {
				return;
			}
			UpdateControlState();
		}

		void m_btnIncreasePriority_Click( object sender, EventArgs e )
		{
			RaisePriorityChange( true );
		}

		void m_btnDecreasePriority_Click( object sender, EventArgs e )
		{
			RaisePriorityChange( false );
		}

		void RaisePriorityChange( bool isIncrease )
		{
			StartPointSelectStrategy? strategy = GetSelectedStrategy();
			if( m_Param == null || strategy.HasValue == false ) {
				return;
			}
			RaiseToAction( () => IncreaseOrDecreasePriority?.Invoke( strategy.Value, isIncrease ) );
		}

		void m_tbxTolerance_DebouncedValueChanged( object sender, EventArgs e )
		{
			if( m_Param == null ) {
				return;
			}
			RaiseToAction( () => ToleranceChanged?.Invoke( (double)m_numTolerance.Value ) );
		}

		void m_btnApply_Click( object sender, EventArgs e )
		{
			if( m_Param == null ) {
				return;
			}
			RaiseToAction( () => ApplyRequested?.Invoke() );
		}

		void m_btnComplete_Click( object sender, EventArgs e )
		{
			RequestClose();
		}

		#endregion

		StartPointSelectStrategy? GetSelectedStrategy()
		{
			if( m_clbStrategy.SelectedIndex < 0 ) {
				return null;
			}

			return (StartPointSelectStrategy)m_clbStrategy.SelectedItem;
		}
		StartPointParam m_Param;
		LanguageManager.LanguageManager m_LanguageManager = new LanguageManager.LanguageManager( "StartPointDlg" );
	}

	internal class StartPointParam
	{
		public bool IsAutoMode { get; set; }

		public bool IsSingleSelectMode { get; set; }

		public List<StartPointSelectStrategy> Strategies { get; set; }

		public double Tolerance { get; set; }

		public StartPointParam( bool isAutoMode, bool isSinglesElectMode, List<StartPointSelectStrategy> strategies, double tolerance )
		{
			IsAutoMode = isAutoMode;
			IsSingleSelectMode = isSinglesElectMode;
			Strategies = strategies;
			Tolerance = tolerance;
		}
	}
}
