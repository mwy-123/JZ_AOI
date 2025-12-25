using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using System;
using System.Collections.Concurrent;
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
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace JZNB.AOI.Controls.Views.EFEM
{
    /// <summary>
    /// AnimationEFEMUC.xaml 的交互逻辑
    /// </summary>
    public partial class AnimationEFEMUC : UserControl
    {

        ConcurrentQueue<string> queue = new ConcurrentQueue<string>();
        public AnimationEFEMUC()
        {
            InitializeComponent();
          

            WeakReferenceMessenger.Default.Register<string, string>(this, Commons.TOKEN_UPDATE_EFEM, (obj, message) =>
            {
                AddAnimation(message);
            });

            WeakReferenceMessenger.Default.Register<WaferOccupyMessage, string>(this, Commons.TOKEN_UPDATE_EFEM, (obj, info) =>
            {
                UpdateOccupyInfo(info);
            });

            WeakReferenceMessenger.Default.Register<Tuple<int,bool>, string>(this, Commons.TOKEN_UPDATE_FOUP, (obj, info) =>
            {
                Utils.InvokeOnUIThread(() =>
                {
                    var lpNum = info.Item1;
                    var state = info.Item2;
                    if (lpNum == 1)
                    {
                        LP1.IsPlaced = state;
                    }
                    else
                    {
                        LP2.IsPlaced = state;
                    }
                });
                
            });


        }

        public void AddAnimation(string animation)
        {
            queue.Enqueue(animation);
            RunAnimation();
        }

        private void UpdateOccupyInfo(WaferOccupyMessage message)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                switch (message.UnoccupyDevice)
                {
                    case eEFEMDevice.ARM1:
                        BArm1Wafer.Visibility = Visibility.Hidden;
                        //TBArm1SlotNum.Visibility = Visibility.Hidden;
                        break;
                    case eEFEMDevice.ARM2:
                        BArm2Wafer.Visibility = Visibility.Hidden;
                        TBArm2SlotNum.Visibility = Visibility.Hidden;
                        break;
                    case eEFEMDevice.ALIGNER:
                        BAlignerWafer.Visibility = Visibility.Hidden;
                        //TBAlignerSlotNum.Visibility = Visibility.Hidden;
                        break;
                    case eEFEMDevice.STAGE:
                        BPMWafer.Visibility = Visibility.Hidden;
                        //TBPMSlotNum.Visibility = Visibility.Hidden;
                        break;
                    case eEFEMDevice.FLIPPER:
                        BFlipperWafer.Visibility = Visibility.Hidden;
                        //TBPMSlotNum.Visibility = Visibility.Hidden;
                        break;
                    default:
                        break;
                }

                switch (message.OccupyDevice)
                {
                    case eEFEMDevice.ARM1:
                        BArm1Wafer.Visibility = Visibility.Visible;
                        TBArm1SlotNum.Visibility = Visibility.Visible;
                        TBArm1SlotNum.Text = message.SlotNum;
                        break;
                    case eEFEMDevice.ARM2:
                        BArm2Wafer.Visibility = Visibility.Visible;
                        TBArm2SlotNum.Visibility = Visibility.Visible;
                        TBArm2SlotNum.Text = message.SlotNum;
                        break;
                    case eEFEMDevice.ALIGNER:
                        BAlignerWafer.Visibility = Visibility.Visible;
                        TBAlignerSlotNum.Visibility = Visibility.Visible;
                        TBAlignerSlotNum.Text = message.SlotNum;
                        break;
                    case eEFEMDevice.STAGE:
                        BPMWafer.Visibility = Visibility.Visible;
                        TBPMSlotNum.Visibility = Visibility.Visible;
                        TBPMSlotNum.Text = message.SlotNum;
                        break;
                    case eEFEMDevice.FLIPPER:
                        BFlipperWafer.Visibility = Visibility.Visible;
                        TBFlipperSlotNum.Visibility = Visibility.Visible;
                        TBFlipperSlotNum.Text = message.SlotNum;
                        break;
                }
            });
        }
        private void RunAnimation()
        {
            Utils.InvokeOnUIThread(() =>
            {
                if (queue.Count > 0)
                {
                    queue.TryDequeue(out string str);
                    Storyboard sb = this.Resources[str] as Storyboard;
                    sb.Completed += Sb_Completed;
                    sb.Begin();
                }
            });
           
        }

        private void Sb_Completed(object? sender, EventArgs e)
        {
            if (queue.Count > 0)
            {
                queue.TryDequeue(out string str);
                Storyboard sb = this.Resources[str] as Storyboard;
                sb.Completed += Sb_Completed;
                sb.Begin();
            }
        }
    }
}
