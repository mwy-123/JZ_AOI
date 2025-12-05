using JZNB.AOI.Controls.ViewModels.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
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

namespace JZNB.AOI.Controls.Views.Common
{
    /// <summary>
    /// CommonConfigUC.xaml 的交互逻辑
    /// </summary>
    public partial class CommonConfigUC : UserControl
    {
        public CommonConfigUC()
        {
            InitializeComponent();
            DataContext = NavService.Services!.GetRequiredService<CommonConfigViewModel>();
        }
    }
}
