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


        private DispatcherTimer? _timer;
        ITurretService iTurret;
        MFTurret? switcher;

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
                this.switcher = iTurret.GetTurret((CameraType)Enum.Parse(typeof(CameraType), SelectedSwitcher));
                this.turretParam = switcher?.TurretConfig;
                if (turretParam == null) return;
                TbSetPos1 = turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_5X)!.Pos;
                TbSetPos2 = turretParam!.LensList.FirstOrDefault(e => e.Magnification == Magnification.Lens_10X)!.Pos;
                TextComm = switcher.IsConnected ? "连接" : "断开";
            }
            catch (Exception ex)
            {
                TextComm = "断开";
                //LogService.Instance.Warn($"switch to {SelectedSwitcher} abnormal");
            }

        }

        private void InitializeTimer()
        {
            _timer = new DispatcherTimer
            {
                // 设置时间间隔为50ms
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _timer.Tick += Timer_Tick!;
            _timer.Start();
        }
        private void Timer_Tick(object sender, EventArgs e)
        {
            if (switcher != null)
                TbActualPos = switcher.ReadPosition();
            _timer.Stop();
        }
        /// <summary>
        /// 通讯
        /// </summary>
        [RelayCommand]
        public void BtnCommunicate()
        {

            if (TextComm == "连接" && switcher.Connect())
            {
                LogService.Info("转塔通讯连接成功");
                TextComm = "断开";
                InitializeTimer();

            }
            else if (TextComm == "断开")
            {
                switcher.Disconnect();
                LogService.Info("转塔通讯断开成功");
                TextComm = "连接";
                _timer!.Stop();
            }
        }
        /// <summary>
        /// 绝对运动
        /// </summary>
        [RelayCommand]
        public void BtnMoveAbs()
        {
            switcher.MoveAbsolute(TbAbsolutePosition);
        }
        /// <summary>
        /// 正 相对运动
        /// </summary>
        [RelayCommand]
        public void BtnMovePositive()
        {

            switcher.MoveRelative(TbRelativeDistance);

        }
        /// <summary>
        /// 负 相对运动
        /// </summary>
        [RelayCommand]
        public void BtnMoveNegative()
        {
            switcher.MoveRelative(-TbRelativeDistance);
        }
        /// <summary>
        /// 使能
        /// </summary>
        [RelayCommand]
        public void BtnEnable()
        {
            switcher.Enable();

        }
        /// <summary>
        /// 脱机
        /// </summary>
        [RelayCommand]
        public void BtnFree()
        {
            switcher.Free();
        }
        /// <summary>
        /// 暂停
        /// </summary>
        [RelayCommand]
        public void BtnPause()
        {
            switcher.Pause();
        }
        /// <summary>
        /// 置零
        /// </summary>
        [RelayCommand]
        public void BtnSetZero()
        {
            switcher.SetZero();
        }
        /// <summary>
        /// 归零
        /// </summary>
        [RelayCommand]
        public void BtnGoHome()
        {

            switcher.Home();
        }
        /// <summary>
        /// 设置孔位1
        /// </summary>
        [RelayCommand]
        public void BtnSetPos1()
        {
            turretParam!.LensList.FirstOrDefault(e => e.Magnification.ToString() == "5X")!.Pos = switcher.ReadPosition();
            TbSetPos1 = turretParam!.LensList.FirstOrDefault(e => e.Magnification.ToString() == "5X")!.Pos;
            if (BaseDBService<TurretInfo>.Instance!.AsUpdateable()
                     .SetColumns(it => it.Pos2 == TbSetPos1)
                     .Where(it => it.Index == 1)
                     .ExecuteCommand() == 1)
            {
                LogService.Instance.Warn("Set Pos1 Fail");
            }
        }
        /// <summary>
        /// 设置孔位2
        /// </summary>
        [RelayCommand]
        public void BtnSetPos2()
        {

            turretParam!.LensList.FirstOrDefault(e => e.Magnification.ToString() == "10X")!.Pos = switcher.ReadPosition();
            TbSetPos2 = turretParam!.LensList.FirstOrDefault(e => e.Magnification.ToString() == "10X")!.Pos;

            if (BaseDBService<TurretInfo>.Instance!.AsUpdateable()
                       .SetColumns(it => it.Pos2 == TbSetPos2)
                       .Where(it => it.Index == 1)
                       .ExecuteCommand() == 1)
            {
                LogService.Instance.Warn("Set Pos2 Fail");
            }

        }
        /// <summary>
        /// 运动孔位1
        /// </summary>
        [RelayCommand]
        public void BtnMovePos1()
        {
            switcher.MoveAbsolute(turretParam!.LensList.FirstOrDefault(e => e.Magnification.ToString() == "5X")!.Pos);
        }
        /// <summary>
        /// 运动孔位2
        /// </summary>
        [RelayCommand]
        public void BtnMovePos2()
        {
            switcher.MoveAbsolute(turretParam!.LensList.FirstOrDefault(e => e.Magnification.ToString() == "10X")!.Pos);
        }
    }
}
