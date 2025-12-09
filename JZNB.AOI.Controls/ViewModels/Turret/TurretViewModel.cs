using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV.Flann;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Service.Turret;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;
using static JZNB.AOI.Model.Turret.TurretParam;

namespace JZNB.AOI.Controls.ViewModels.Turret
{
    public partial class TurretViewModel : ViewModelBase
    {
        //串口号
        [ObservableProperty]
        public string _TextPort = "";
        //波特率
        [ObservableProperty]
        public int _TextBaudRate = 0;
        //从机ID
        [ObservableProperty]
        public int _TextSlaveId = 0;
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

        ETurretBrand turretBrand = ETurretBrand.MFOPT;

        private DispatcherTimer? _timer;
        ITurretService turret;

        TurretInfo? turretParam = new TurretInfo();
        public TurretViewModel(ITurretService turret)
        {
            this.turret = turret;
        }


        private void InitializeTimer()
        {
            _timer = new DispatcherTimer
            {
                // 设置时间间隔为50ms
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }
        private async void Timer_Tick(object sender, EventArgs e)
        {

            TbActualPos = turret.ReadPosition();

        }
        /// <summary>
        /// 通讯
        /// </summary>
        [RelayCommand]
        public void BtnCommunicate()
        {
            this.turretParam = GlobalData.TurretInfos!.FirstOrDefault(e => e.Index == 1);
            if (TextComm == "连接" && turret.Connect(turretParam!))
            {
                LogService.Info("转塔通讯连接成功");
                TextComm = "断开";
                InitializeTimer();

                TextPort = turretParam!.Port.ToString();
                TextBaudRate = turretParam.BaudRate;
                TextSlaveId = turretParam.DeviceAddress;
                TbSetPos1 = turretParam.Pos1;
                TbSetPos2 = turretParam.Pos2;
            }
            else if (TextComm == "断开")
            {
                turret.Disconnect();
                LogService.Info("转塔通讯断开成功");
                TextComm = "连接";
                _timer!.Stop();
                TextPort = "";
                TextBaudRate = 0;
                TextSlaveId = 0;
            }
        }
        /// <summary>
        /// 绝对运动
        /// </summary>
        [RelayCommand]
        public void BtnMoveAbs()
        {
            turret.MoveAbsolute(TbAbsolutePosition);
        }
        /// <summary>
        /// 正 相对运动
        /// </summary>
        [RelayCommand]
        public void BtnMovePositive()
        {

            turret.MoveRelative(TbRelativeDistance);

        }
        /// <summary>
        /// 负 相对运动
        /// </summary>
        [RelayCommand]
        public void BtnMoveNegative()
        {
            turret.MoveRelative(-TbRelativeDistance);
        }
        /// <summary>
        /// 使能
        /// </summary>
        [RelayCommand]
        public void BtnEnable()
        {
            turret.Enable();

        }
        /// <summary>
        /// 脱机
        /// </summary>
        [RelayCommand]
        public void BtnFree()
        {
            turret.Free();
        }
        /// <summary>
        /// 暂停
        /// </summary>
        [RelayCommand]
        public void BtnPause()
        {
            turret.Pause();
        }
        /// <summary>
        /// 置零
        /// </summary>
        [RelayCommand]
        public void BtnSetZero()
        {
            turret.SetZero();
        }
        /// <summary>
        /// 归零
        /// </summary>
        [RelayCommand]
        public void BtnGoHome()
        {

            turret.Home();
        }
        /// <summary>
        /// 设置孔位1
        /// </summary>
        [RelayCommand]
        public void BtnSetPos1()
        {
            turretParam!.Pos1 = turret.ReadPosition();
            TbSetPos1 = turretParam.Pos1;
            if (BaseDBService<TurretInfo>.Instance!.AsUpdateable()
                     .SetColumns(it => it.Pos2 == turretParam!.Pos1)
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
            turretParam!.Pos2 = turret.ReadPosition();
            TbSetPos2 = turretParam.Pos2;
           if( BaseDBService<TurretInfo>.Instance!.AsUpdateable()
                      .SetColumns(it => it.Pos2 == turretParam!.Pos2)
                      .Where(it => it.Index == 1)
                      .ExecuteCommand()==1)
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
            turret.MoveAbsolute(turretParam!.Pos1);
        }
        /// <summary>
        /// 运动孔位2
        /// </summary>
        [RelayCommand]
        public void BtnMovePos2()
        {
            turret.MoveAbsolute(turretParam!.Pos2);
        }
    }
}
