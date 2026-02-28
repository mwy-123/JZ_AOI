using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;

namespace JZNB.AOI.Model.DbModel.Base
{
    public enum eType
    {
        HIGH,
        LOW,
    }
    /// <summary>
    /// 轴名字
    /// </summary>
    public enum eAxisName
    {
        // stage模组
        Stage_X,
        Stage_Y,
        Stage_Z,
        Stage_R,
        Stage_Y2,

        //TTV模组
        TTV_X,
        TTV_R
    }

    /// <summary>
    /// ACS轴参数信息
    /// </summary>
    public class MotionParam : ObservableObject
    {
        /// <summary>
        /// 主键
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Index { get; set; }

        /// <summary>
        /// 速度类型
        /// </summary>
        private string _Type = eType.LOW.ToString();

        [SugarColumn(IsNullable = false)]
        public string Type
        {
            get { return _Type; }
            set { SetProperty(ref _Type, value); OnPropertyChanged(); }
        }
        /// <summary>
        /// 轴名
        /// </summary>
        private string _AxisName = eAxisName.Stage_X.ToString();

        [SugarColumn(IsNullable = false)]
        public string AxisName
        {
            get { return _AxisName; }
            set { SetProperty(ref _AxisName, value); OnPropertyChanged(); }
        }

        /// <summary>
        /// 速度
        /// </summary>
        private double _Velocity = 10;

        [SugarColumn(IsNullable = false)]
        public double Velocity
        {
            get { return _Velocity; }
            set { SetProperty(ref _Velocity, value); OnPropertyChanged(); }
        }

        /// <summary>
        /// 加速度
        /// </summary>

        private double _Acceleration = 500;

        [SugarColumn(IsNullable = false)]
        public double Acceleration
        {
            get { return _Acceleration; }
            set { SetProperty(ref _Acceleration, value); OnPropertyChanged(); }
        }


        /// <summary>
        /// 减速度
        /// </summary>
        private double _Deceleration = 500;

        [SugarColumn(IsNullable = false)]
        public double Deceleration
        {
            get { return _Deceleration; }
            set { SetProperty(ref _Deceleration, value); OnPropertyChanged(); }
        }
        /// <summary>
        /// 紧急停止减速度
        /// </summary>
        private double _KillDeceleration = 500;

        [SugarColumn(IsNullable = false)]
        public double KillDeceleration
        {
            get { return _KillDeceleration; }
            set { SetProperty(ref _KillDeceleration, value); OnPropertyChanged(); }
        }
        /// <summary>
        /// 曲线速度
        /// </summary>
        private double _Jerk = 200;

        [SugarColumn(IsNullable = false)]
        public double Jerk
        {
            get { return _Jerk; }
            set { SetProperty(ref _Jerk, value); OnPropertyChanged(); }
        }
    }
}
