using JZNB.AOI.Recipe.SOH.ViewModel;
using System;
using System;
using System.Collections.Generic;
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
using System.Windows.Shapes;

namespace JZNB.AOI.Recipe.SOH.Views
{
    /// <summary>
    /// SOHEditView.xaml 的交互逻辑
    /// </summary>
    public partial class SOHEditView : UserControl
    {
        public SOHEditViewModel ViewModel { get; private set; }

        public SOHEditView()
        {
            InitializeComponent();
            ViewModel = new SOHEditViewModel();
            DataContext = ViewModel;
        }

        public SOHEditView(SOHEditViewModel viewModel)
        {
            InitializeComponent();
            ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            DataContext = ViewModel;
        }
    }
}
