using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.EFEMSimulator.Global;
using JZNB.AOI.EFEMSimulator.ViewModels;
using JZNB.AOI.Globals;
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

namespace JZNB.AOI.EFEMSimulator.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            var vm = new MainWindowViewModel();
            vm.LogScrollToBottomRequested = () =>
            {
                if (logDG.Items.Count > 0)
                {

                    var item = logDG.Items[logDG.Items.Count - 1];
                    logDG.ScrollIntoView(item);
                }
            };
            vm.CommandScrollToBottomRequested = () =>
            {
                if (cmdDG.Items.Count > 0)
                {

                    var item = cmdDG.Items[cmdDG.Items.Count - 1];
                    cmdDG.ScrollIntoView(item);
                }
            };
            this.DataContext = vm;


        }

        private void chkDoorOpen_Checked(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                EFEMMessageCenter.Instance.Write("EVT:SIGSTAT/SYSTEM/FFFFFF01");
            });
            
        }

        private void chkPressureAbnormal_Checked(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                EFEMMessageCenter.Instance.Write("EVT:SIGSTAT/SYSTEM/FFFFFF02");
            });
          
        }

        private void chkVaccumAbnormal_Checked(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                EFEMMessageCenter.Instance.Write("EVT:SIGSTAT/SYSTEM/FFFFFF04");
            });
          
        }

        private void chkLP1FoupOn_Checked(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                if (GlobalData.EFEM.Brand == eEFEMBrand.FCD.ToString())
                {
                    EFEMMessageCenter.Instance.Write("EVT:POD/LP1/PRESENT");
                }
                else
                {
                    EFEMMessageCenter.Instance.Write("EVT:SIGSTAT/SYSTEM/FFFFFF08");
                }
            });
           
               
        }

        private void chk_Unchecked(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                EFEMMessageCenter.Instance.Write("EVT:SIGSTAT/SYSTEM/FFFFFF00");
            });
           
        }

        private void chkLP2FoupOn_Checked(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                if (GlobalData.EFEM.Brand == eEFEMBrand.FCD.ToString())
                {
                    EFEMMessageCenter.Instance.Write("EVT:POD/LP2/PRESENT");
                }
                else
                {
                    EFEMMessageCenter.Instance.Write("EVT:SIGSTAT/SYSTEM/FFFFFF10");
                }

            });
            
        }

        private void chkLP1FoupOn_Unchecked(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                if (GlobalData.EFEM.Brand == eEFEMBrand.FCD.ToString())
                {
                    EFEMMessageCenter.Instance.Write("EVT:POD/LP1/EMPTY");
                }
                else
                {
                    EFEMMessageCenter.Instance.Write("EVT:SIGSTAT/SYSTEM/FFFFFF00");
                }
            });
               
        }

        private void chkLP2FoupOn_Unchecked(object sender, RoutedEventArgs e)
        {
            Task.Run(() =>
            {
                if (GlobalData.EFEM.Brand == eEFEMBrand.FCD.ToString())
                {
                    EFEMMessageCenter.Instance.Write("EVT:POD/LP2/EMPTY");
                }
                else
                {
                    EFEMMessageCenter.Instance.Write("EVT:SIGSTAT/SYSTEM/FFFFFF00");
                }
            });
               
        }
    }
}