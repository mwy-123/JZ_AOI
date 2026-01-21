using CommunityToolkit.Mvvm.ComponentModel;
using HandyControl.Expression.Shapes;
using JZNB.AOI.Model;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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

namespace JZNB.AOI.Controls.Views.Recipe
{
    /// <summary>
    /// SetModelFindArgView.xaml 的交互逻辑
    /// </summary>
    public partial class SetModelFindArgView : UserControl
    {
        public SetModelFindArgView()
        {
            InitializeComponent();
            Loaded+= (s, e) =>
            {
                UpDateModelArgs();
            };
        }
        public static readonly DependencyProperty FindArgProperty = DependencyProperty.Register(
           "FindArg", typeof(object), typeof(SetModelFindArgView), new PropertyMetadata(null, OnModelChanged));

        public object FindArg
        {
            get => GetValue(FindArgProperty);
            set => SetValue(FindArgProperty, value);
        }

        public ObservableCollection<ShapeModelFindArg> ShapeModelFindArgs { get; set; } = new ObservableCollection<ShapeModelFindArg>();
        public ObservableCollection<NCCModelFindArg> NCCModelFindArgs { get; set; } = new ObservableCollection<NCCModelFindArg>();

        private static void OnModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SetModelFindArgView ed)
            {
                ed.UpDateModelArgs();
            }
        }
        private void UpDateModelArgs()
        {
            shapeGrid.Visibility = Visibility.Collapsed;
            nccGrid.Visibility = Visibility.Collapsed;
            if (FindArg == null)
                return;
      
            ShapeModelFindArgs.Clear();
            NCCModelFindArgs.Clear();
            if (FindArg.GetType() == typeof(ShapeModelFindArg))
            {
                
                var arg = FindArg as ShapeModelFindArg;
                ShapeModelFindArgs.Add(arg);
                shapeGrid.Visibility = Visibility.Visible;
            }
            else if(FindArg.GetType() == typeof(NCCModelFindArg))
            {
                var arg = FindArg as NCCModelFindArg;
                NCCModelFindArgs.Add(arg);
                shapeGrid.Visibility = Visibility.Visible;
            }
            else
            {

            }
   
        }

        //public Visibility Visibility 

    }
}
