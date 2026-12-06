using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using MyCAM.Editor;

namespace EditorActionCheck
{
	// Counts every event a dialog raises to its action; closing is not one of them.
	internal sealed class DialogEventCounter
	{
		public int Count
		{
			get;
			private set;
		}

		/// <summary>
		/// Count the events the dialog raises from now on.
		/// </summary>
		public static DialogEventCounter Listen( ActionDialogBase dialog )
		{
			DialogEventCounter counter = new DialogEventCounter();
			MethodInfo increment = typeof( DialogEventCounter ).GetMethod( nameof( Increment ) );
			foreach( EventInfo eventInfo in GetActionEvents( dialog ) ) {
				ParameterExpression[] parameterArray = eventInfo.EventHandlerType.GetMethod( "Invoke" )
					.GetParameters().Select( parameter => Expression.Parameter( parameter.ParameterType ) ).ToArray();
				System.Delegate handler = Expression.Lambda( eventInfo.EventHandlerType,
					Expression.Call( Expression.Constant( counter ), increment, Expression.Constant( eventInfo.Name ) ),
					parameterArray ).Compile();
				eventInfo.AddEventHandler( dialog, handler );
			}
			return counter;
		}

		/// <summary>
		/// Whether an action still listens to an event of the dialog.
		/// </summary>
		public static bool HasActionSubscriber( ActionDialogBase dialog )
		{
			// field-like events keep their handlers in a field of the same name
			foreach( EventInfo eventInfo in GetActionEvents( dialog ) ) {
				FieldInfo field = dialog.GetType().GetField( eventInfo.Name,
					BindingFlags.Instance | BindingFlags.NonPublic );
				System.Delegate handlerList = field?.GetValue( dialog ) as System.Delegate;
				bool isActionListening = handlerList != null
					&& handlerList.GetInvocationList().Any( item => item.Target is IEditorAction );
				if( isActionListening ) {
					return true;
				}
			}
			return false;
		}

		public void Increment( string szEventName )
		{
			Count++;
			m_EventNameList.Add( szEventName );
		}

		/// <summary>
		/// The events raised so far, for a failure message.
		/// </summary>
		public string Describe()
		{
			return string.Join( ", ", m_EventNameList );
		}

		private readonly List<string> m_EventNameList = new List<string>();

		private static IEnumerable<EventInfo> GetActionEvents( ActionDialogBase dialog )
		{
			return dialog.GetType().GetEvents( BindingFlags.Instance | BindingFlags.Public
				| BindingFlags.DeclaredOnly );
		}
	}
}
