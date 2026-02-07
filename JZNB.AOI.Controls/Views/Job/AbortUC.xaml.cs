using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Service.Dialog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace JZNB.AOI.Controls.Views.Job
{
    /// <summary>
    /// AbortUC.xaml 的交互逻辑
    /// </summary>
    public partial class AbortUC : UserControl, IUserControl
    {
        public AbortUC()
        {
            InitializeComponent();
        }

        private void btnAbortCurrentJob_Click(object sender, RoutedEventArgs e)
        {
            GlobalData.AbortCurrentJob = true;
            var win = Utils.FindParentWindow(this);
            win?.Close();
        }

        private void btnAbortAllJob_Click(object sender, RoutedEventArgs e)
        {
            GlobalData.AbortAllJob = true;
            var win = Utils.FindParentWindow(this);
            win?.Close();
        }

      

    }
}
