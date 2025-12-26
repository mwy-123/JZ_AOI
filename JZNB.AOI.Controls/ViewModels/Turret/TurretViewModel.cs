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
        public long _TbActualPos;

        //Abs运动位置
        [ObservableProperty]
        public long _TbAbsolutePosition;
        //相对运动距离
        [ObservableProperty]
        public long _TbRelativeDistance = 10000;
        //运行速度
        [ObservableProperty]
        public double _TbSetSpeed = 600;
        //启动速度
        [ObservableProperty]
        public double _TbStartSpeed = 10;

        //位置1
        [ObservableProperty]
        public double _TbSetPos1 = 0;

        //位置2
        [ObservableProperty]
        public double _TbSetPos2 = 0;

        [ObservableProperty]
        public string _TextComm = "连接";

        [ObservableProperty]
        private string communicateState = "未连接";

        private bool isTask = true;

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
                if (turretParam == null) return;
                TbSetPos1 = turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_5X)!.Pos;
                TbSetPos2 = turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_10X)!.Pos;
                Load();
            }
            catch
            {
                LogService.Instance.Warn($"switch to {SelectedSwitcher} abnormal");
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


                }
                else if (mfTurret!.IsConnected)
                {
                    mfTurret!.Disconnect();
                    LogService.Info("转塔通讯断开成功");
                    TextComm = "连接";

                }
            }
            catch (Exception ex)
            {
                TextComm = "连接";
                LogService.Info("转塔通讯异常" + ex.Message);
            }

        }
        /// <summary>
        /// 绝对运动
        /// </summary>
        [RelayCommand]
        public void BtnMoveAbs()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() =>
            {
                if (!mfTurret!.MoveAbsolute(TbAbsolutePosition))
                {
                    LogService.Instance.Warn("绝对运动失败，请检查是否到达极限位置，尝试反向运动");
                }
            });
        }
        /// <summary>
        /// 正 相对运动
        /// </summary>
        [RelayCommand]
        public void BtnMovePositive()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() =>
            {
                if (!mfTurret!.MoveRelative(TbRelativeDistance))
                {
                    LogService.Instance.Warn("正相对运动失败，请检查是否到达极限位置，尝试反向运动");
                }
            });


        }
        /// <summary>
        /// 负 相对运动
        /// </summary>
        [RelayCommand]
        public void BtnMoveNegative()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() =>
            {
                if (!mfTurret!.MoveRelative(-TbRelativeDistance))
                {
                    LogService.Instance.Warn("负相对运动失败，请检查是否到达极限位置，尝试反向运动");
                }
            });

        }
        /// <summary>
        /// 使能
        /// </summary>
        [RelayCommand]
        public void BtnEnable()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() => { mfTurret!.Enable(); });


        }
        /// <summary>
        /// 脱机
        /// </summary>
        [RelayCommand]
        public void BtnFree()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() => { mfTurret!.Free(); });

        }
        /// <summary>
        /// 暂停
        /// </summary>
        [RelayCommand]
        public void BtnPause()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() => { mfTurret!.Pause(); });

        }
        /// <summary>
        /// 置零
        /// </summary>
        [RelayCommand]
        public void BtnSetZero()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() => { mfTurret!.SetZero(); });

        }
        /// <summary>
        /// 归零
        /// </summary>
        [RelayCommand]
        public void BtnGoHome()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() =>
            {
                if (mfTurret!.Home())
                    LogService.Instance.Info(SelectedSwitcher + " home success");
                else
                    LogService.Instance.Info(SelectedSwitcher + " home fail");
            });

        }
        /// <summary>
        /// 设置孔位1
        /// </summary>
        [RelayCommand]
        public void BtnSetPos1()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() =>
            {
                turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_5X)!.Pos = mfTurret!.ReadPosition();
                TbSetPos1 = turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_5X)!.Pos;
                if (BaseDBService<LensConfig>.Instance!.AsUpdateable()
                         .SetColumns(it => it.Pos == TbSetPos1)
                         .Where(it => it.Magnification == Magnification.Lens_5X)
                         .ExecuteCommand() == 1)
                {
                    LogService.Instance.Warn("Set 5X Lens Fail");
                }
            });

        }
        /// <summary>
        /// 设置孔位2
        /// </summary>
        [RelayCommand]
        public void BtnSetPos2()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() =>
            {
                turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_10X)!.Pos = mfTurret!.ReadPosition();
                TbSetPos2 = turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_10X)!.Pos;
                if (BaseDBService<LensConfig>.Instance!.AsUpdateable()
                         .SetColumns(it => it.Pos == TbSetPos1)
                         .Where(it => it.Magnification == Magnification.Lens_10X)
                         .ExecuteCommand() == 1)
                {
                    LogService.Instance.Warn("Set 10X Lens Fail");
                }
            });


        }
        /// <summary>
        /// 运动孔位1
        /// </summary>
        [RelayCommand]
        public void BtnMovePos1()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() => { mfTurret!.MoveAbsolute(turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_5X)!.Pos); });

        }
        /// <summary>
        /// 运动孔位2
        /// </summary>
        [RelayCommand]
        public void BtnMovePos2()
        {
            if (mfTurret == null || !mfTurret!.IsConnected) return;
            Task.Run(() => { mfTurret!.MoveAbsolute(turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_10X)!.Pos); });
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
                isTask = true;
                Task.Run(() =>
                {
                    while (isTask)
                    {
                        if (!mfTurret!.IsConnected || mfTurret == null) return;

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
    }
}
