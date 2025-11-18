using JZNB.AOI.Controls.ViewModels.EFEM;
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
        public AutoMainUC()
        {
            InitializeComponent();
            LP1.DataContext = NavService.Services?.GetKeyedService<LoadPortViewModel>("LP1");
            LP2.DataContext = NavService.Services?.GetKeyedService<LoadPortViewModel>("LP2");

        }
    }

}
