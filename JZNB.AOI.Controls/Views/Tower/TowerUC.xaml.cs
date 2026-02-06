using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Motion;
using Microsoft.Extensions.DependencyInjection;
using NetTaste;
using OpenCvSharp;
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
using System.Windows.Threading;

namespace JZNB.AOI.Controls.Views.Tower
{
    /// <summary>
    /// TowerUC.xaml 的交互逻辑
    /// </summary>
    public partial class TowerUC : UserControl
    {
        public string ModuleName { get; set; } = "Tower";
        public TowerUC()
        {
            InitializeComponent();


            timer = new DispatcherTimer();
            timer.Tick += TimerProc;
            timer.Interval = new TimeSpan(0, 0, 0, 1);

            WeakReferenceMessenger.Default.Register<Tuple<eTowerLed, eLedState>, string>(this, Commons.TOKEN_UPDATE_TOWER_LED, LedStateHandler);
            WeakReferenceMessenger.Default.Register<object, string>(this, Commons.TOKEN_UPDATE_BUZZER, BuzzerStateHandler);
        }



        private void BuzzerStateHandler(object recipient, object message)
        {
            Utils.InvokeOnUIThread(() =>
            {
                BuzzerState = (eBuzzerState)message;
            });
          
        }

        private void LedStateHandler(object recipient, Tuple<eTowerLed, eLedState> message)
        {
            var led = message.Item1;
            var state = message.Item2;
            if (state == eLedState.KEEP)
            {
                return;
            }
            var str = Utils.TryFindResource("UpdateTowerLEDStr", "Update Tower LED");
            LogService.Instance.Info($"{str}:{led} {state}", ModuleName);
            Utils.InvokeOnUIThread(() =>
            {
                switch (led)
                {
                    case eTowerLed.RED:
                        LedRedState = state;
                        break;
                    case eTowerLed.GREEN:
                        LedGreenState = state;
                        break;
                    case eTowerLed.YELLOW:
                        LedYellowState = state;
                        break;
                    case eTowerLed.BLUE:
                        LedBlueState = state;
                        break;
                }
            });
          

        }

        private static DispatcherTimer? timer;
        private static SolidColorBrush grayBrush = new SolidColorBrush(System.Windows.Media.Colors.Gray);
        private static SolidColorBrush greenBrush = new SolidColorBrush(System.Windows.Media.Colors.Green);
        private static SolidColorBrush redBrush = new SolidColorBrush(System.Windows.Media.Colors.Red);
        private static SolidColorBrush yellowBrush = new SolidColorBrush(System.Windows.Media.Colors.Yellow);
        private static SolidColorBrush blueBrush = new SolidColorBrush(System.Windows.Media.Colors.Blue);

        private void TimerProc(object? sender, EventArgs e)
        {
            Utils.InvokeOnUIThread(() =>
            {
                if (LedYellowState == eLedState.BLINK)
                {
                    this.LedYellow.Fill = (this.LedYellow.Fill == grayBrush) ? yellowBrush : grayBrush;
                }
                if (LedGreenState == eLedState.BLINK)
                {
                    this.LedGreen.Fill = (this.LedGreen.Fill == grayBrush) ? greenBrush : grayBrush;
                }
                if (LedRedState == eLedState.BLINK)
                {
                    this.LedRed.Fill = (this.LedRed.Fill == grayBrush) ? redBrush : grayBrush;
                }
                if (LedBlueState == eLedState.BLINK)
                {
                    this.LedBlue.Fill = (this.LedBlue.Fill == grayBrush) ? blueBrush : grayBrush;
                }
                if (LedYellowState != eLedState.BLINK && LedGreenState != eLedState.BLINK && LedRedState != eLedState.BLINK && LedBlueState != eLedState.BLINK)
                {
                    timer?.Stop();
                }
            });

        }


        public static readonly DependencyProperty BuzzerStateProperty =
        DependencyProperty.Register("BuzzerState", typeof(eBuzzerState), typeof(TowerUC), new UIPropertyMetadata(eBuzzerState.ON, ChangeBuzzerState));

        public eBuzzerState BuzzerState
        {
            get { return (eBuzzerState)GetValue(BuzzerStateProperty); }
            set { SetValue(BuzzerStateProperty, value); }
        }
        private static void ChangeBuzzerState(DependencyObject obj, DependencyPropertyChangedEventArgs r)
        {
            TowerUC BuzzerUC = (TowerUC)obj;
            eBuzzerState tmpState = (eBuzzerState)r.NewValue;
            Utils.InvokeOnUIThread(() =>
            {
                switch (tmpState)
                {
                    case eBuzzerState.OFF:
                        BuzzerUC.BuzzerImage.Source = new BitmapImage(new Uri("pack://application:,,,/JZNB.AOI.Resource;component/Assets/Images/BuzzerOff.png", UriKind.RelativeOrAbsolute));
                        break;

                    case eBuzzerState.ON:
                        BuzzerUC.BuzzerImage.Source = new BitmapImage(new Uri("pack://application:,,,/JZNB.AOI.Resource;component/Assets/Images/BuzzerOn.png", UriKind.RelativeOrAbsolute));
                        break;

                }
            });

        }

        public eLedState LedRedState
        {
            get { return (eLedState)GetValue(LedRedStateProperty); }
            set { SetValue(LedRedStateProperty, value); }
        }

        public static readonly DependencyProperty LedRedStateProperty =
            DependencyProperty.Register("LedRedState", typeof(eLedState), typeof(TowerUC), new PropertyMetadata(eLedState.ON, ChangeLedRedState));

        private static void ChangeLedRedState(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {

            TowerUC control = (TowerUC)d;
            eLedState tmpState = (eLedState)e.NewValue;
            Utils.InvokeOnUIThread(() =>
            {
                switch (tmpState)
                {
                    case eLedState.OFF:
                        control.LedRed.Fill = grayBrush;
                        break;

                    case eLedState.ON:
                        control.LedRed.Fill = redBrush;
                        break;

                    case eLedState.BLINK:
                        timer!.Start();
                        break;
                }
            });


        }

        public eLedState LedGreenState
        {
            get { return (eLedState)GetValue(LedGreenStateProperty); }
            set { SetValue(LedGreenStateProperty, value); }
        }


        public static readonly DependencyProperty LedGreenStateProperty =
            DependencyProperty.Register("LedGreenState", typeof(eLedState), typeof(TowerUC), new PropertyMetadata(eLedState.ON, ChangeLedGreenState));

        private static void ChangeLedGreenState(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            TowerUC control = (TowerUC)d;
            eLedState tmpState = (eLedState)e.NewValue;

            switch (tmpState)
            {
                case eLedState.OFF:
                    Utils.InvokeOnUIThread(() =>
                    {
                        control.LedGreen.Fill = grayBrush;
                    });

                    break;

                case eLedState.ON:
                    Utils.InvokeOnUIThread(() =>
                    {
                        control.LedGreen.Fill = greenBrush;
                    });

                    break;

                case eLedState.BLINK:
                    timer!.Start();
                    break;
            }
        }

        public eLedState LedYellowState
        {
            get { return (eLedState)GetValue(LedYellowStateProperty); }
            set { SetValue(LedYellowStateProperty, value); }
        }

        public static readonly DependencyProperty LedYellowStateProperty =
            DependencyProperty.Register("LedYellowState", typeof(eLedState), typeof(TowerUC), new PropertyMetadata(eLedState.ON, ChangeLedYellowState));

        private static void ChangeLedYellowState(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            TowerUC control = (TowerUC)d;
            eLedState tmpState = (eLedState)e.NewValue;
            Utils.InvokeOnUIThread(() =>
            {
                switch (tmpState)
                {
                    case eLedState.OFF:
                        control.LedYellow.Fill = grayBrush;
                        break;

                    case eLedState.ON:
                        control.LedYellow.Fill = yellowBrush;
                        break;

                    case eLedState.BLINK:
                        timer!.Start();
                        break;
                }
            });

        }

        public eLedState LedBlueState
        {
            get { return (eLedState)GetValue(LedBlueStateProperty); }
            set { SetValue(LedBlueStateProperty, value); }
        }


        public static readonly DependencyProperty LedBlueStateProperty =
            DependencyProperty.Register("LedBlueState", typeof(eLedState), typeof(TowerUC), new PropertyMetadata(eLedState.ON, ChangeLedBlueState));

        private static void ChangeLedBlueState(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            TowerUC control = (TowerUC)d;
            eLedState tmpState = (eLedState)e.NewValue;
            Utils.InvokeOnUIThread(() =>
            {
                switch (tmpState)
                {
                    case eLedState.OFF:
                        control.LedBlue.Fill = grayBrush;
                        break;

                    case eLedState.ON:
                        control.LedBlue.Fill = blueBrush;
                        break;

                    case eLedState.BLINK:
                        timer!.Start();
                        break;
                }
            });

        }

        private void btnBuzzer_Click(object sender, RoutedEventArgs e)
        {
            if(GlobalData.CommonConfig.EFEMEnable)
            {
                BaseEFEMService efem = NavService.Services!.GetRequiredService<BaseEFEMService>();
                efem.SetBuzzer(eBuzzerState.OFF);
            }

            if (GlobalData.CommonConfig.ACSEnable)
            {
                IMotionService motion = NavService.Services!.GetRequiredService<IMotionService>();
                motion.IoControl!.SetFourColorLightBuzzer(false);
            }

               
        }
    }
}
