using System;
using System.Collections.Generic;
using System.ComponentModel;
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

namespace JZNB.AOI.Manual.Views
{
    /// <summary>
    /// IoView.xaml 的交互逻辑
    /// </summary>
    public partial class IoView : System.Windows.Controls.UserControl
    {
        public IoView()
        {
            InitializeComponent();
           
        }
        public string Color
        {
            get { return (string)GetValue(ColorProperty); }
            set { SetValue(ColorProperty, value); }
        }
        public static readonly DependencyProperty ColorProperty =
            DependencyProperty.Register("Color", typeof(string), typeof(IoView), new PropertyMetadata(""));


        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register("Title", typeof(string), typeof(IoView), new PropertyMetadata(""));

        public ICommand ButtonClickCommand
        {
            get { return (ICommand)GetValue(ButtonClickCommandProperty); }
            set { SetValue(ButtonClickCommandProperty, value); }
        }
        public static readonly DependencyProperty ButtonClickCommandProperty =
            DependencyProperty.Register("ButtonClickCommand", typeof(ICommand), typeof(IoView), new PropertyMetadata(null));

    }
}
