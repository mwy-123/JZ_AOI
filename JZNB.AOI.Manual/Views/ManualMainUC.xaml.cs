using JZNB.AOI.Manual.ViesModels;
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
            this.DataContext = new ManualMainUCModel();
            //var vm = NavService.Services!.GetRequiredService<ManualMainUCModel>();
            //this.DataContext = vm;
        }
    }

}
