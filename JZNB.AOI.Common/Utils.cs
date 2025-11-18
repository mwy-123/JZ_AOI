using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace JZNB.AOI.Common
{
    public class Utils
    {
        public static void InvokeOnUIThread(Action action)
        {
            Dispatcher dispatcher = (Application.Current != null && Application.Current.Dispatcher != null) ? Application.Current.Dispatcher : Dispatcher.CurrentDispatcher;
            if (dispatcher.CheckAccess())
            {
                action();
                return;
            }
            dispatcher.BeginInvoke(action, new object[0]);
        }
    }
}
