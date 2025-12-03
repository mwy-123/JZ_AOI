using JZNB.AOI.Controls.ViewModels.AxisIo;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.MotionIo;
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

namespace JZNB.AOI.Controls.Views.MotionIo
{
    /// <summary>
    /// IoOutUC.xaml 的交互逻辑
    /// </summary>
    public partial class InOutUC : UserControl
    {
        public InOutUC()
        {
            InitializeComponent();
            // 判断是否处于设计模式
            if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
                return;
            
            DataContext = NavService.Services!.GetRequiredService<InOutViewModel>();
        }
    }
}
