using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Crack.ViewModel;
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

namespace JZNB.AOI.Recipe.Crack.Views
{
    /// <summary>
    /// SelectCreateGoldenDieView.xaml 的交互逻辑
    /// </summary>
    public partial class SelectCreateGoldenDieView : UserControl
    {
        public SelectCreateGoldenDieView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var viewmodel = NavService.Services?.GetRequiredService<CrackEditViewModel>();
            if (viewmodel != null)
            {
                viewmodel.EnableMultiSelect = false;
            }
        }
    }
}
