using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV.Flann;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Turret;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Turret;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.ViewModels.Turret
{
    public partial class TurretViewModel : ViewModelBase
    {
        string logModule = "TurretViewModel";

        //串口号
        [ObservableProperty]
        public ObservableCollection<string> switcherItems;
        /// <summary>
        /// 当前选择的切换器
        /// </summary>

        private string selectedSwitcher = CameraType.RedLightCamera.ToString();

        public string SelectedSwitcher
        {
            get { return selectedSwitcher; }
            set { selectedSwitcher = value; OnPropertyChanged(); GetSwitcher(); }
        }
        //当前位置
        [ObservableProperty]
        private long _TbActualPos;


        //Abs运动位置
        [ObservableProperty]
        private long _TbAbsolutePosition;
        //相对运动距离
        [ObservableProperty]
        private long _TbRelativeDistance = 10000;
        //运行速度
        [ObservableProperty]
        private double _TbSetSpeed = 600;
        //启动速度
        [ObservableProperty]
        private double _TbStartSpeed = 10;

        //位置2X
        [ObservableProperty]
        private double lensPos2X = 0;

        //位置5X
        [ObservableProperty]
        private double lensPos5X = 0;
        //位置10X
        [ObservableProperty]
        private double lensPos10X = 0;

        /// <summary>
        /// 2X镜头是否启用
        /// </summary>
        [ObservableProperty]
        private bool isEnable2XLens = false;
        /// <summary>
        /// 5X镜头是否启用
        /// </summary>
        [ObservableProperty]
        private bool isEnable5XLens = false;
        /// <summary>
        /// 10X镜头是否启用
        /// </summary>
        [ObservableProperty]
        private bool isEnable10XLens = false;


        [ObservableProperty]
        private string _TextComm = "连接";

        [ObservableProperty]
        private string communicateState = "未连接";

        private bool isTask = false;

        ITurretService iTurret;
        MFTurret? mfTurret;

        TurretConfig? turretParam = new TurretConfig();
        public TurretViewModel(ITurretService turret)
        {
            this.iTurret = turret;
            SwitcherItems = new ObservableCollection<string>() { CameraType.RedLightCamera.ToString(), CameraType.WhiteLightCamera.ToString() };
            SelectedSwitcher = CameraType.RedLightCamera.ToString();

        }
        private void GetSwitcher()
        {
            try
            {
                if (iTurret == null) return;
                this.mfTurret = iTurret.GetTurret((CameraType)Enum.Parse(typeof(CameraType), SelectedSwitcher));
                this.turretParam = mfTurret?.TurretConfig;
                if (turretParam == null || turretParam.LensList == null) return;
                UpdatePos();
                Load();
            }
            catch
            {
                LogService.Instance.Warn($"switch to {SelectedSwitcher} abnormal", logModule);
            }
            finally
            {
                TextComm = mfTurret!.IsConnected ? "断开" : "连接";
                CommunicateState = mfTurret!.IsConnected ? "已连接" : "未连接";
            }
        }


        /// <summary>
        /// 通讯
        /// </summary>
        [RelayCommand]
        public void BtnCommunicate()
        {
            try
            {
                if (!mfTurret!.IsConnected && mfTurret!.Connect())
                {
                    LogService.Info("转塔通讯连接成功");
                    TextComm = "断开";
                    CommunicateState = mfTurret!.IsConnected ? "已连接" : "未连接";
                    Load();

                }
                else if (mfTurret!.IsConnected)
                {
                    isTask = false;
                    mfTurret!.Disconnect();
                    LogService.Info("转塔通讯断开成功", logModule);
                    TextComm = "连接";
                    CommunicateState = mfTurret!.IsConnected ? "已连接" : "未连接";

                }
            }
            catch (Exception ex)
            {
                TextComm = "连接";
                CommunicateState = mfTurret!.IsConnected ? "已连接" : "未连接";
                LogService.Info("转塔通讯异常" + ex.Message, logModule);
            }

        }
        /// <summary>
        /// 绝对运动
        /// </summary>
        [RelayCommand]
        public async Task BtnMoveAbs()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            await Task.Run(() =>
             {
                 if (!mfTurret!.MoveAbsolute(TbAbsolutePosition))
                 {
                     LogService.Instance.Warn("绝对运动失败，请检查是否到达极限位置，尝试反向运动", logModule);
                 }
             });
        }
        /// <summary>
        /// 正 相对运动
        /// </summary>
        [RelayCommand]
        public async Task BtnMovePositive()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            await Task.Run(() =>
             {
                 if (!mfTurret!.MoveRelative(TbRelativeDistance))
                 {
                     LogService.Instance.Warn("正相对运动失败，请检查是否到达极限位置，尝试反向运动", logModule);
                 }
             });


        }
        /// <summary>
        /// 负 相对运动
        /// </summary>
        [RelayCommand]
        public async Task BtnMoveNegative()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            await Task.Run(() =>
             {
                 if (!mfTurret!.MoveRelative(-TbRelativeDistance))
                 {
                     LogService.Instance.Warn("负相对运动失败，请检查是否到达极限位置，尝试反向运动", logModule);
                 }
             });

        }
        /// <summary>
        /// 使能
        /// </summary>
        [RelayCommand]
        public async Task BtnEnable()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
           await Task.Run(() => { mfTurret!.Enable(); });


        }
        /// <summary>
        /// 脱机
        /// </summary>
        [RelayCommand]
        public async Task BtnFree()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
          await  Task.Run(() => { mfTurret!.Free(); });

        }
        /// <summary>
        /// 暂停
        /// </summary>
        [RelayCommand]
        public async Task BtnPause()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
           await Task.Run(() => { mfTurret!.Pause(); });

        }
        /// <summary>
        /// 置零
        /// </summary>
        [RelayCommand]
        public async Task BtnSetZero()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            await Task.Run(() => { mfTurret!.SetZero(); });

        }
        /// <summary>
        /// 归零
        /// </summary>
        [RelayCommand]
        public async Task BtnGoHome()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
           await Task.Run(() =>
            {
                if (mfTurret!.Home())
                    LogService.Instance.Info(SelectedSwitcher + " home success", logModule);
                else
                    LogService.Instance.Info(SelectedSwitcher + " home fail", logModule);
            });

        }
        /// <summary>
        /// 设置孔位
        /// </summary>
        [RelayCommand]
        public async Task BtnSetPos(string lens)
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            try
            {
               await Task.Run(() =>
                {
                    Magnification magnification = (Magnification)Enum.Parse(typeof(Magnification), lens);
                    double curPos = turretParam!.LensList.FirstOrDefault(e => e.Magnification == magnification)!.Pos = mfTurret!.ReadPosition();
                    if (BaseDBService<LensConfig>.Instance!.AsUpdateable()
                             .SetColumns(it => it.Pos == curPos)
                             .Where(it => it.Magnification == magnification && it.TurretId == turretParam.TurretId)
                             .ExecuteCommand() == 1)
                    {
                        UpdatePos();
                        LogService.Instance.Warn("Set 5X Lens Succeed", logModule);
                    }
                });
            }
            catch (Exception)
            {
                throw;
            }


        }

        /// <summary>
        /// 运动孔位1
        /// </summary>
        [RelayCommand]
        public async Task BtnMovePos(string lens)
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            try
            {
              await  Task.Run(() =>
                {
                    Magnification magnification = (Magnification)Enum.Parse(typeof(Magnification), lens);
                    mfTurret!.MoveAbsolute(turretParam!.LensList.FirstOrDefault(e => e.Magnification == magnification)!.Pos);
                });
            }
            catch (Exception)
            {
                throw;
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
                if (!mfTurret!.IsConnected || mfTurret == null || isTask) return;

                isTask = true;
                Task.Run(() =>
                {
                    while (isTask)
                    {
                        TbActualPos = mfTurret!.ReadPosition();
                        Thread.Sleep(500);
                    }
                });
            }
            catch (Exception ex)
            {
                isTask = false;
            }
        }
        private void UpdatePos()
        {
            try
            {
                LensConfig lensConfig = turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_2X)!;
                IsEnable2XLens = lensConfig != null ? lensConfig.Enable : false;
                LensPos2X = IsEnable2XLens ? lensConfig!.Pos : 0;

                lensConfig = turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_5X)!;
                IsEnable5XLens = lensConfig != null ? lensConfig.Enable : false;
                LensPos5X = IsEnable5XLens ? lensConfig!.Pos : 0;

                lensConfig = turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_10X)!;
                IsEnable10XLens = lensConfig != null ? lensConfig.Enable : false;
                LensPos10X = IsEnable10XLens ? lensConfig!.Pos : 0;

            }
            catch (Exception)
            {
                LogService.Instance.Warn("更新位置失败", logModule);
                throw;
            }
        }
    }
}
