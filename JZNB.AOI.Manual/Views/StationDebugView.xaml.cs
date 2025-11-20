using JZNB.AOI.Manual.ViesModels;
using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace JZNB.AOI.Manual.Views
{
    /// <summary>
    /// StationDebugView.xaml 的交互逻辑
    /// </summary>
    public partial class StationDebugView : System.Windows.Controls.UserControl
    {
        public StationDebugView()
        {
            InitializeComponent();
            this.DataContext = new StationDebugViewModel();
        }
    }
}
