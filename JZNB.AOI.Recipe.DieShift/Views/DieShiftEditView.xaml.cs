using JZNB.AOI.Model;
using JZNB.AOI.Model.Recipe;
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

namespace JZNB.AOI.Recipe.DieShiftModule.Views
{
    /// <summary>
    /// DieShiftEditView.xaml 的交互逻辑
    /// </summary>
    public partial class DieShiftEditView : UserControl
    {
        public DieShiftEditView()
        {
            InitializeComponent();
            
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DieShiftArgs dieShiftArgs = new DieShiftArgs();
            dieShiftArgs.DieMark1 = e.AddedItems[0] as MarkPosition;
        }
    }
}
