using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Turret;
using JZNB.AOI.Logging;
using JZNB.AOI.Manual.ViewModels;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System.Text;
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
    /// Interaction logic for UserControl1.xaml
    /// </summary>
    public partial class ManualMainUC : UserControl
    {
      

        public ManualMainUC()
        {
            InitializeComponent();
            DataContext = NavService.Services!.GetRequiredService<ManualMainUCModel>();
           
        }
    }

}
