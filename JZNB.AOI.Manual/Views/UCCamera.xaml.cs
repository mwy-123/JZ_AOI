using JZNB.AOI.Manual.ViesModels;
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

namespace JZNB.AOI.Manual.Views
{
    /// <summary>
    /// UCCamera.xaml 的交互逻辑
    /// </summary>
    public partial class UCCamera : UserControl
    {
        public UCCamera()
        {
            InitializeComponent();
            this.DataContext=new UCCameraViewModel();
        }


    }
}
