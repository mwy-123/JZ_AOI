using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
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

namespace JZNB.AOI.Controls.Views.EFEM
{
    /// <summary>
    /// LoadPortUC.xaml 的交互逻辑
    /// </summary>
    public partial class LoadPortUC : UserControl
    {
        public LoadPortUC()
        {
            InitializeComponent();

            WeakReferenceMessenger.Default.Register<string, string>(this, Commons.TOKEN_CLEAR_SELECT, (obj, str) =>
            {
                dg.SelectedItems.Clear();
            });
        }
    }
}
