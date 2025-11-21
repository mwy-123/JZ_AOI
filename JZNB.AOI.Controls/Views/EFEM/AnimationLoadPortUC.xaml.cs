using JZNB.AOI.Common;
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

namespace JZNB.AOI.Controls.Views.EFEM
{
    /// <summary>
    /// AnimationLoadPortUC.xaml 的交互逻辑
    /// </summary>
    public partial class AnimationLoadPortUC : UserControl
    {
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register("Title", typeof(string), typeof(AnimationLoadPortUC), new PropertyMetadata(null));

        public static readonly DependencyProperty CommandProperty = DependencyProperty.Register("Command", typeof(ICommand), typeof(AnimationLoadPortUC), new PropertyMetadata(null));

        public static readonly DependencyProperty DockStateProperty = DependencyProperty.Register("DockState", typeof(FoupDockState), typeof(AnimationLoadPortUC), new FrameworkPropertyMetadata(OnDockSateChanged));

        private static void OnDockSateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            AnimationLoadPortUC loadPort = (AnimationLoadPortUC)d;
            if ((FoupDockState)e.NewValue == FoupDockState.Dock)
                loadPort.cassette.VerticalAlignment = VerticalAlignment.Top;
            else
                loadPort.cassette.VerticalAlignment = VerticalAlignment.Bottom;
        }



        public bool IsPlaced
        {
            get { return (bool)GetValue(IsPlacedProperty); }
            set { SetValue(IsPlacedProperty, value); }
        }

        // Using a DependencyProperty as the backing store for IsPlaced.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty IsPlacedProperty =
            DependencyProperty.Register("IsPlaced", typeof(bool), typeof(AnimationLoadPortUC), new PropertyMetadata(OnIsPlacedChanged));

        private static void OnIsPlacedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            AnimationLoadPortUC loadPort = (AnimationLoadPortUC)d;
            if ((bool)e.NewValue)
                loadPort.cassette.Visibility = Visibility.Visible;
            else
                loadPort.cassette.Visibility = Visibility.Hidden;
        }

        public static readonly DependencyProperty DoorStateProperty = DependencyProperty.Register("DoorState", typeof(FoupDoorState), typeof(AnimationLoadPortUC), new FrameworkPropertyMetadata(OnDoorStateChanged));

        private static void OnDoorStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            AnimationLoadPortUC loadPort = (AnimationLoadPortUC)d;
            if ((FoupDoorState)e.NewValue == FoupDoorState.Open)
                loadPort.door.Visibility = Visibility.Hidden;
            else
                loadPort.door.Visibility = Visibility.Visible;
        }

        public static readonly DependencyProperty StationProperty = DependencyProperty.Register("Station", typeof(ModuleName), typeof(AnimationLoadPortUC), new PropertyMetadata(ModuleName.SYSTEM));

        public static readonly DependencyProperty RotateAngelProperty = DependencyProperty.Register("RotateAngel", typeof(int), typeof(AnimationLoadPortUC), new PropertyMetadata(0));


        public string Title
        {
            get
            {
                return (string)GetValue(TitleProperty);
            }
            set
            {
                SetValue(TitleProperty, value);
            }
        }

        public ICommand Command
        {
            get
            {
                return (ICommand)GetValue(CommandProperty);
            }
            set
            {
                SetValue(CommandProperty, value);
            }
        }

        /// <summary>
        /// wafer 盒子的状态
        /// </summary>
        public FoupDockState DockState
        {
            get
            {
                return (FoupDockState)GetValue(DockStateProperty);
            }
            set
            {
                SetValue(DockStateProperty, value);
            }
        }

        public FoupDoorState DoorState
        {
            get
            {
                return (FoupDoorState)GetValue(DoorStateProperty);
            }
            set
            {
                SetValue(DoorStateProperty, value);
            }
        }

        public ModuleName Station
        {
            get
            {
                return (ModuleName)GetValue(StationProperty);
            }
            set
            {
                SetValue(StationProperty, value);
            }
        }

        public int RotateAngel
        {
            get
            {
                return (int)GetValue(RotateAngelProperty);
            }
            set
            {
                SetValue(RotateAngelProperty, value);
            }
        }

        public AnimationLoadPortUC()
        {
            InitializeComponent();
            root.DataContext = this;
            IsPlaced = true;
            IsPlaced = false;
        }


        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {
            object tag = ((MenuItem)sender).Tag;

            //Singleton<OperationManager>.Instance.DoOperation($"{Title}.{tag}", null);//dxm

            //DoorState = FoupDoorState.Open;

            //Thread thread = new Thread(T=> {
            //	Thread.Sleep(5000);
            //	this.Dispatcher.BeginInvoke(new Action(() => { DoorState = FoupDoorState.Close; }), null); 

            //});thread.IsBackground = true;thread.Start();
            //Command.Execute(new object[2]
            //{
            //	Station.ToString(),
            //	tag
            //});
        }
    }
}
