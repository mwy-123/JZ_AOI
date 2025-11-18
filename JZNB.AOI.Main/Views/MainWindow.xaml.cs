using JZNB.AOI.Main.ViewModels;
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

namespace JZNB.AOI.Main.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            var vm = NavService.Services!.GetRequiredService<MainWindowViewModel>();
            vm.ScrollToBottomRequested = () =>
            {
                if (dgLog.Items.Count > 0)
                {

                    var item = dgLog.Items[dgLog.Items.Count - 1];
                    dgLog.ScrollIntoView(item);
                }
            };
            this.DataContext = vm;
        }
    }
}