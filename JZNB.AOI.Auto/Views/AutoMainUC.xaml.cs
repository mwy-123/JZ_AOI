using Dm.util;
using JZNB.AOI.Auto.ViewModel;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.HeatMap;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.Logging;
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

namespace JZNB.AOI.Auto.Views
{
    /// <summary>
    /// Interaction logic for UserControl1.xaml
    /// </summary>
    public partial class AutoMainUC : UserControl
    {

        public string ModuleName { get; set; } = "Auto";
        public AutoMainUC()
        {
            InitializeComponent();
            LP1VM = NavService.Services?.GetKeyedService<LoadPortViewModel>("LP1")!;
            LP1VM!.LoadPort = eLoadPort.LP1;
            LP1VM!.LoadPortNum = 1;

            LP1.DataContext = LP1VM;
            LP2VM = NavService.Services?.GetKeyedService<LoadPortViewModel>("LP2")!;
            LP2VM!.LoadPort = eLoadPort.LP2;
            LP2VM!.LoadPortNum = 2;

            LP2.DataContext = LP2VM;
            DataContext = NavService.Services?.GetRequiredService<AutoMainViewModel>();

            

        }


        public LoadPortViewModel LP1VM { get; set; }
        public LoadPortViewModel LP2VM { get; set; }

        private void tabLP_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = tabLP.SelectedItem as TabItem;
            if (item != null)
            {
                LogService.Instance.Info(item.Header.toString(), ModuleName);
                AutoMainViewModel vm = (DataContext as AutoMainViewModel)!;
                if (item.Header.toString() == "LP1")
                {
                    vm.LPVM = LP1VM;
                }
                else
                {
                    vm.LPVM = LP2VM;
                }
                vm.LPVM.LotNo = "Lot_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss");
            }


        }
    }

}
