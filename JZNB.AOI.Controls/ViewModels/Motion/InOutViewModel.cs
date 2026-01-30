using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Globals.Motion;
using JZNB.AOI.Globals.Turret;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.Service.Motion;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Net.NetworkInformation;
using System.Printing;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.ViewModels.Motion
{
    public partial class InOutViewModel : ViewModelBase
    {

        #region 变量


        private bool isTask = false;


        private string logModule = "InOutViewModel";

        /// <summary>
        /// 显示IO状态
        /// </summary>
        [ObservableProperty]
        private ACSIOState iOState;
        #endregion

        IMotionService motion;

        /// <summary>
        /// 构造函数 初始化数据
        /// </summary>
        public InOutViewModel(IMotionService motion, ACSIOState acsIOState)
        {
            this.motion = motion;
            IOState = acsIOState;

            //UpdataIo();
        }

        [RelayCommand]
        public void SetOutSignal(object ioParam)
        {
            if (!(ioParam is IOInfo))
            {
                LogService.Info($"IO输出信息获取异常", logModule);
                return;
            }
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion!.IsConnected) return;
            IOInfo? ioInfo = ioParam as IOInfo;
            try
            {
                Task.Run(() =>
                {
                    int card = ioInfo!.Card;
                    int bit = ioInfo.Bit;
                    bool value = !motion.IoControl!.ReadOutputBit(card, bit);
                    motion.IoControl!.WriteOutputBit(card, bit, value);
                });
            }
            catch (Exception ex)
            {
                LogService.Info($"设置IO输出:{ioInfo!.Name}异常", logModule);
            }
        }
        [RelayCommand]
        private void SetWaferAttach8Inch()
        {
            try
            {
                if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion!.IsConnected) return;
                Task.Run(() =>
                {
                    if (!motion.IoControl!.SetAttachWafer_8Inch())
                        LogService.Info("设置8寸吸片信号失败", logModule);

                });
            }
            catch (Exception ex)
            {
                LogService.Warn("设置8寸吸片信号失败" + ex, logModule);
            }
        }
        [RelayCommand]
        private void SetWaferAttach12Inch()
        {
            try
            {
                if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion!.IsConnected) return;
                Task.Run(() =>
                {
                    if (!motion.IoControl!.SetAttachWafer_12Inch())
                        LogService.Info("设置12寸吸片信号失败", logModule);

                });
            }
            catch (Exception ex)
            {
                LogService.Warn("设置12寸吸片信号失败" + ex, logModule);
            }
        }


        [RelayCommand]
        public void Unloaded()
        {
            isTask = false;
        }
        [RelayCommand]
        public void Load()
        {
            try
            {
                if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion!.IsConnected || isTask) return;

                isTask = true;
                Task.Run(() =>
                {
                    #region 输入
                    int data = 0;
                    while (isTask && data != -999)
                    {
                        int card = -1;
                        foreach (IOInfo ioInfo in IOState.InputIoList)
                        {
                            if (card != ioInfo.Card)
                            {
                                card = ioInfo.Card;
                                data = motion.IoControl!.ReadAllInputBit(ioInfo.Card);
                            }
                            if (data == -999)
                            {
                                LogService!.Info($"刷新输入IO异常卡号:{card}", logModule);
                                continue;
                            }
                            ioInfo.State = (data >> ioInfo.Bit & 0x01) == 1;
                        }
                        Task.Delay(100).Wait();
                    }

                    #endregion
                });

                Task.Run(() =>
                {
                    #region 输出
                    int data = 0;
                    while (isTask && data != -999)
                    {
                        int card = -1;
                        foreach (IOInfo ioInfo in IOState.OutputIoList)
                        {
                            if (card != ioInfo.Card)
                            {
                                card = ioInfo.Card;
                                data = motion.IoControl!.ReadAllOutputBit(ioInfo.Card);
                            }
                            if (data == -999)
                            {
                                LogService.Info($"刷新输出IO异常卡号:{card}", logModule);
                                continue;
                            }
                            ioInfo.State = (data >> ioInfo.Bit & 0x01) == 1;
                        }
                        Task.Delay(100).Wait();

                    }

                    #endregion
                });
            }
            catch (Exception ex)
            {
                isTask = false;
                LogService.Warn("刷新IO异常，退出线程", "InOutViewModel");
            }
        }

    }

}
