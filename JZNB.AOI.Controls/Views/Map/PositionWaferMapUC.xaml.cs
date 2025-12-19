using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Model;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Map;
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

namespace JZNB.AOI.Controls.Views.Map
{
    /// <summary>
    /// PositionWaferMapUC.xaml 的交互逻辑
    /// </summary>
    public partial class PositionWaferMapUC : UserControl
    {
        public PositionWaferMapUC()
        {
            InitializeComponent();
            this.DataContext = this;
        }
        public double Scale { get; set; } = 1;


        public bool CanZoom
        {
            get { return (bool)GetValue(CanZoomProperty); }
            set { SetValue(CanZoomProperty, value); }
        }

        // Using a DependencyProperty as the backing store for CanZoom.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty CanZoomProperty =
            DependencyProperty.Register("CanZoom", typeof(bool), typeof(PositionWaferMapUC), new PropertyMetadata(false));



        public int Diameter
        {
            get { return (int)GetValue(DiameterProperty); }
            set { SetValue(DiameterProperty, value); }
        }

        // Using a DependencyProperty as the backing store for Diameter.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty DiameterProperty =
            DependencyProperty.Register("Diameter", typeof(int), typeof(PositionWaferMapUC), new PropertyMetadata(300, OnPropertyChangedCallBack));




        public int Rows
        {
            get { return (int)GetValue(RowsProperty); }
            set { SetValue(RowsProperty, value); }
        }

        // Using a DependencyProperty as the backing store for Rows.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty RowsProperty =
            DependencyProperty.Register("Rows", typeof(int), typeof(PositionWaferMapUC), new PropertyMetadata(5, OnPropertyChangedCallBack));



        public int Columns
        {
            get { return (int)GetValue(ColumnsProperty); }
            set { SetValue(ColumnsProperty, value); }
        }

        // Using a DependencyProperty as the backing store for Columns.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty ColumnsProperty =
            DependencyProperty.Register("Columns", typeof(int), typeof(PositionWaferMapUC), new PropertyMetadata(5, OnPropertyChangedCallBack));


        private static void OnPropertyChangedCallBack(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PositionWaferMapUC wafer)
            {
                wafer.InitializeDies();
            }
        }

        public static readonly DependencyProperty ShowDieShiftProperty =
           DependencyProperty.Register("ShowDieShift", typeof(bool), typeof(PositionWaferMapUC),
               new PropertyMetadata(true, OnPropertyChangedCallBack));

        public static readonly DependencyProperty ShowSOHProperty =
            DependencyProperty.Register("ShowSOH", typeof(bool), typeof(PositionWaferMapUC),
                new PropertyMetadata(false, OnPropertyChangedCallBack));



        public static readonly DependencyProperty ShowCrackProperty =
            DependencyProperty.Register("ShowCrack", typeof(bool), typeof(PositionWaferMapUC),
                new PropertyMetadata(false, OnPropertyChangedCallBack));
        public bool ShowDieShift
        {
            get => (bool)GetValue(ShowDieShiftProperty);
            set => SetValue(ShowDieShiftProperty, value);
        }

        public bool ShowSOH
        {
            get => (bool)GetValue(ShowSOHProperty);
            set => SetValue(ShowSOHProperty, value);
        }

        public bool ShowCrack
        {
            get => (bool)GetValue(ShowCrackProperty);
            set => SetValue(ShowCrackProperty, value);
        }


        public ObservableCollection<MapDie> Dies { get; set; } = new ObservableCollection<MapDie>();


        public List<MapPixelInfo> Map { get; set; }

        // 初始化晶粒
        private void InitializeDies()
        {

            AlgoEntry.GetStitchingInfo(AlgoEntry.StitchingMapPath, AlgoEntry.StitchingMapParamTuplePath, out List<MapPixelInfo> map);
            Task.Run(() =>
            {
                Utils.InvokeOnUIThread(() =>
                {
                    Dies.Clear();
                    Random random = new Random();
                   for (int i = 0; i < map.Count; i++) 
                    {                        
                        var die = new MapDie()
                        {
                            Index = i+1,
                            PosX = map[i].PhysicalX,
                            PosY = map[i].PhysicalY,
                            DieShift = random.Next(1, 10),
                            SOH = random.Next(1, 10),
                            Crack = random.Next(1, 10),
                            IsGood = random.Next(0, 2) > 0 ? true : false,
                            ToolTip = $"Position: ({map[i].PhysicalX}, {map[i].PhysicalY})"

                        };
                        if (ShowDieShift)
                        {
                            die.ToolTip += $"\nDieShift: {die.DieShift.ToString("F3")}";
                        }
                        if (ShowSOH)
                        {
                            die.ToolTip += $"\nSOH: {die.SOH.ToString("F3")}";
                        }
                        if (ShowCrack)
                        {
                            die.ToolTip += $"\nCrack: {die.Crack.ToString("F3")}";
                        }
                        Dies.Add(die);
                    };  
                   
                });
            });

        }

        private void grid_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (!CanZoom) return;
            Point mousePosition = e.GetPosition(grid);

            if (e.Delta > 0)
            {
                Scale *= 1.1;
            }
            else
            {
                Scale *= 0.9;
            }
            scaleTransform.CenterX = mousePosition.X;
            scaleTransform.CenterY = mousePosition.Y;
            scaleTransform.ScaleX = Scale;
            scaleTransform.ScaleY = Scale;
        }

        private void grid_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            Scale = 1;
            scaleTransform.ScaleX = Scale;
            scaleTransform.ScaleY = Scale;
        }
    }
}
