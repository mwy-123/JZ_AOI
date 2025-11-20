using ACS.SPiiPlusNET;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Manual.MotionIO;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace JZNB.AOI.Manual.ViesModels
{
    public partial class StationDebugViewModel : INotifyPropertyChanged
    {
        bool _isProcessing = false;
        private DispatcherTimer _timer;

        Dictionary<string, int> AxisNum = new Dictionary<string, int>();

        // 增加字段用于存储上一次的值，避免不必要的更新

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }


        private ObservableCollection<StationDebugModel> _products;
        /// <summary>
        /// 加载单元格信息
        /// </summary>
        public ObservableCollection<StationDebugModel> Products
        {
            get { return _products; }
            set
            {
                _products = value;
                OnPropertyChanged();
            }
        }

        //轴名称方向
        private ObservableCollection<bool> _isMoveMode;
        public ObservableCollection<bool> IsMoveMode
        {
            get => _isMoveMode;
            set
            {
                _isMoveMode = value;
                OnPropertyChanged();

            }
        }

        private AxisParams _mAxisParams;
        public AxisParams mAxisParams
        {
            get { return _mAxisParams; }
            set
            {
                _mAxisParams = value;
                OnPropertyChanged();
            }
        }

        private AxisMonitorInfo _axisMonitorInfo;
        public AxisMonitorInfo _AxisMonitorInfo
        {
            get { return _axisMonitorInfo; }
            set
            {
                _axisMonitorInfo = value;
                OnPropertyChanged();
            }
        }

        private ObservableCollection<string> _axServo;
        public ObservableCollection<string> AxServo
        {
            get { return _axServo; }
            set
            {
                _axServo = value;
                OnPropertyChanged();
            }
        }



        public StationDebugViewModel()
        {

            IsMoveMode = new ObservableCollection<bool>() { false, true, false };
            AxisNum.Add("X", 0);
            AxisNum.Add("Y", 1);
            AxisNum.Add("Z", 2);
            AxisNum.Add("T", 3);
            mAxisParams = new AxisParams
            {
                Speed = new double[] { 10, 10, 10, 10 },
                Pos = new double[] { 1, 1, 1, 1 }
            };
            AxServo = new ObservableCollection<string>();
            for (int i = 0; i < 4; i++)
            {
                AxServo.Add("svo on");
            }
            _AxisMonitorInfo = new AxisMonitorInfo();
            InitializeTimer();
        }
        private void InitializeTimer()
        {
            _timer = new DispatcherTimer
            {
                // 设置时间间隔为50ms
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }
        /// <summary>
        /// io扫描定时器
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void Timer_Tick(object sender, EventArgs e)
        {
            if (_isProcessing)
                return;

            _isProcessing = true;
            try
            {
                await Task.Run(() =>
                {
                    ReadAxisMonitorInfo();
                });

            }
            finally
            {
                _isProcessing = false;
            }
        }

        private void ReadAxisMonitorInfo()
        {
            foreach (int axis in AxisNum.Values)
            {

                AMotion motion = MotionMgr.GetHandler().GetMotionCard(axis);
                if (motion == null)
                {
                    continue;
                }
                Motion_ACS aCS = motion as Motion_ACS;
                aCS.RefreshAxisStatus();
                int i = axis;
                _AxisMonitorInfo.AxCurPos[i] = aCS.GetAxisEncPos();
                _AxisMonitorInfo.AxAlarm[i] = aCS.ServoAlarm ? "#FF0AEF38" : "Gray";
                _AxisMonitorInfo.AxPEL[i] = aCS.IsAxisPL ? "#FF0AEF38" : "Gray";
                _AxisMonitorInfo.AxMEL[i] = aCS.IsAxisNL ? "#FF0AEF38" : "Gray";
                _AxisMonitorInfo.AxORG[i] = false ? "#FF0AEF38" : "Gray";
                _AxisMonitorInfo.AxEMG[i] = false ? "#FF0AEF38" : "Gray";
                _AxisMonitorInfo.AxHome[i] = true ? "#FF0AEF38" : "Gray";
                _AxisMonitorInfo.AxArrive[i] = aCS.IsInPos ? "#FF0AEF38" : "Gray";
                _AxisMonitorInfo.AxServo[i] = aCS.IsServoEnable ? "#FF0AEF38" : "Gray";
            }
        }

        /// <summary>
        /// 轴移动,可选择绝对、相对、Jog运动模式
        /// </summary>
        /// <param name="nIndex">轴号</param>
        /// <param name="bPositive">方向 true正  false负</param>
        [RelayCommand]
        public void SingAxisMove(string strAxis)
        {
            if (IsMoveMode[0])
            {
                return;
            }
            if (MessageBoxResult.No == MessageBox.Show("请确认轴运动是否安全？", "提示", MessageBoxButton.YesNo, MessageBoxImage.Warning))
                return;

            try
            {
                Task.Run(() =>
                {
                    string axisName = strAxis[0].ToString();//轴名
                    bool axisDir = strAxis[1].ToString() == "+" ? true : false;//true为正方向

                    int nAxin = AxisNum[axisName];
                    AxisClass axis = AxisMgr.GetHandler().GetAxis(nAxin);
                    MotionMgr.GetHandler().SetVelocity(nAxin, mAxisParams.Speed[nAxin]);
                    if (axis != null)
                    {

                        if (IsMoveMode[1] == true)
                        {
                            double pos = axisDir ? mAxisParams.Pos[nAxin] : mAxisParams.Pos[nAxin] * (-1);
                            axis.RelativeMoveWithCfg(pos, mAxisParams.Speed[nAxin]);
                        }
                        else if (IsMoveMode[2] == true)
                        {
                            axis.AbsMoveWithCfg(mAxisParams.Pos[nAxin], mAxisParams.Speed[nAxin]);
                        }
                    }
                });
            }
            catch (Exception)
            {
                throw;
            }
        }

        [RelayCommand]
        public void SingAxisJogStop(string strAxis)
        {
            SingAxisJog(strAxis, false);
        }
        [RelayCommand]
        public void SingAxisJogStart(string strAxis)
        {
            SingAxisJog(strAxis, true);
        }
        public void SingAxisJog(string strAxis, bool bIsStart)
        {
            if (!IsMoveMode[0])
                return;
            Task.Run(() =>
            {
                string axisName = strAxis[0].ToString();//轴名
                bool axisDir = strAxis[1].ToString() == "+" ? true : false;//true为正方向

                int nAxin = AxisNum[axisName];
                AxisClass axis = AxisMgr.GetHandler().GetAxis(nAxin);
                MotionMgr.GetHandler().SetVelocity(nAxin, mAxisParams.Speed[nAxin]);
                if (axis != null)
                {
                    if (bIsStart)
                    {
                        double speed = axisDir ? mAxisParams.Speed[nAxin] : mAxisParams.Speed[nAxin] * (-1);
                        axis.JogMove(speed);
                    }
                    else
                    {
                        axis.AxisStop();
                    }

                }
            });
        }

        [RelayCommand]
        private void Servo(string axis)
        {
            int nAxin = AxisNum[axis];
            AxisClass axisClass = AxisMgr.GetHandler().GetAxis(nAxin);
            if (axisClass != null)
            {
                if (MotionMgr.GetHandler().CheckServoEnable(nAxin))
                {
                    axisClass.AxisEnable(false);
                    AxServo[nAxin] = "svo on";
                }
                else
                {
                    axisClass.AxisEnable(true);
                    AxServo[nAxin] = "svo off";
                }
            }
        }
        [RelayCommand]
        private void AxisHome(string axis)
        {
            int nAxin = AxisNum[axis];
            AxisClass axisClass = AxisMgr.GetHandler().GetAxis(nAxin);
            if (axisClass != null)
            {
                axisClass.AxisHome();
            }
        }
        [RelayCommand]
        private void AxisClearError(string axis)
        {
            //StationBase sta = StationManager.GetInstance().GetStation(strStationName);

            //if (sta != null)
            //{
            //    int nStartIndex = Array.IndexOf(sta.strAxisName, axis);
            //    int nAxisNo = sta.GetAxisNo(nStartIndex);
            //    if (nAxisNo > 0)
            //    {
            //        MotionManager.GetInstance().ClearError(nAxisNo);
            //    }
            //}
        }
        [RelayCommand]
        private void AxisStop(string axis)
        {
            foreach (var item in AxisNum.Values)
            {
                AxisClass axisClass = AxisMgr.GetHandler().GetAxis(item);
                if (axisClass != null)
                {
                    axisClass.AxisStop();
                }
            }
        }
        [RelayCommand]
        private void AxisMouseUp(string axis)
        {

        }
    }

    public class StationDebugModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        private int _id;
        private string _name;
        private double _x;
        private double _y;
        private double _z;
        private double _u;

        public int Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }
        public double X
        {
            get => _x;
            set { _x = value; OnPropertyChanged(); }
        }
        public double Y
        {
            get => _y;
            set { _y = value; OnPropertyChanged(); }
        }
        public double Z
        {
            get => _z;
            set { _z = value; OnPropertyChanged(); }
        }
        public double U
        {
            get => _u;
            set { _u = value; OnPropertyChanged(); }
        }

    }
    public class AxisParams : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        private double[] _speed;
        public double[] Speed
        {
            get => _speed;
            set { _speed = value; OnPropertyChanged(); }
        }
        private double[] _pos;
        public double[] Pos
        {
            get => _pos;
            set { _pos = value; OnPropertyChanged(); }
        }
    }
    public class AxisMonitorInfo : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        private ObservableCollection<double> _axCurPos;
        public ObservableCollection<double> AxCurPos
        {
            get { return _axCurPos; }
            set
            {
                _axCurPos = value;
                OnPropertyChanged();
            }
        }
        private ObservableCollection<string> _axAlarm;
        public ObservableCollection<string> AxAlarm
        {
            get { return _axAlarm; }
            set
            {
                _axAlarm = value;
                OnPropertyChanged();
            }
        }
        private ObservableCollection<string> _axPEL;
        public ObservableCollection<string> AxPEL
        {
            get { return _axPEL; }
            set
            {
                _axPEL = value;
                OnPropertyChanged();
            }
        }
        private ObservableCollection<string> _axMEL;
        public ObservableCollection<string> AxMEL
        {
            get { return _axMEL; }
            set
            {
                _axMEL = value;
                OnPropertyChanged();
            }
        }
        private ObservableCollection<string> _axORG;
        public ObservableCollection<string> AxORG
        {
            get { return _axORG; }
            set
            {
                _axORG = value;
                OnPropertyChanged();
            }
        }
        private ObservableCollection<string> _axEMG;
        public ObservableCollection<string> AxEMG
        {
            get { return _axEMG; }
            set
            {
                _axEMG = value;
                OnPropertyChanged();
            }
        }
        private ObservableCollection<string> _axHome;
        public ObservableCollection<string> AxHome
        {
            get { return _axHome; }
            set
            {
                _axHome = value;
                OnPropertyChanged();
            }
        }
        private ObservableCollection<string> _axArrive;
        public ObservableCollection<string> AxArrive
        {
            get { return _axArrive; }
            set
            {
                _axArrive = value;
                OnPropertyChanged();
            }
        }
        private ObservableCollection<string> _axServo;
        public ObservableCollection<string> AxServo
        {
            get { return _axServo; }
            set
            {
                _axServo = value;
                OnPropertyChanged();
            }
        }


        public AxisMonitorInfo()
        {
            AxCurPos = new ObservableCollection<double>();
            AxAlarm = new ObservableCollection<string>();
            AxPEL = new ObservableCollection<string>();
            AxMEL = new ObservableCollection<string>();
            AxORG = new ObservableCollection<string>();
            AxEMG = new ObservableCollection<string>();
            AxHome = new ObservableCollection<string>();
            AxArrive = new ObservableCollection<string>();
            AxServo = new ObservableCollection<string>();
            for (int i = 0; i < 4; i++)
            {
                AxCurPos.Add(0);
                AxAlarm.Add("Gray");
                AxPEL.Add("Gray");
                AxMEL.Add("Gray");
                AxORG.Add("Gray");
                AxEMG.Add("Gray");
                AxHome.Add("Gray");
                AxArrive.Add("Gray");
                AxServo.Add("Gray");
            }
        }
    }
}
