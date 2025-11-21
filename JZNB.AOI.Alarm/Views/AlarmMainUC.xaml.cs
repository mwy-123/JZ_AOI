using JZNB.AOI.Alarm.ViewModels;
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

namespace JZNB.AOI.Alarm.Views
{
    /// <summary>
    /// Interaction logic for UserControl1.xaml
    /// </summary>
    public partial class AlarmMainUC : UserControl
    {
        public AlarmMainUC()
        {
            InitializeComponent();
            DataContext = NavService.Services!.GetRequiredService<AlarmViewModel>();
        }

    }

}
