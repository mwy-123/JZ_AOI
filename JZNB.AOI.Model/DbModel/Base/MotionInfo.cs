using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{
    public enum eType
    {
        HIGH,
        LOW,
        HOME
    }
    public enum eAxisName
    {
        X,
        Y,
        Z,
        T
    }
    /// <summary>
    /// ACS轴参数信息
    /// </summary>
    public class MotionInfo : ObservableObject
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
            set { SetProperty(ref _Type, value); }
        }
        /// <summary>
        /// 轴名
        /// </summary>
        private string _AxisName = eAxisName.X.ToString();

        [SugarColumn(IsNullable = false)]
        public string AxisName
        {
            get { return _AxisName; }
            set { SetProperty(ref _AxisName, value); }
        }

        /// <summary>
        /// 速度
        /// </summary>
        private double _Speed = 10000;

        [SugarColumn(IsNullable = false)]
        public double Speed
        {
            get { return _Speed; }
            set { SetProperty(ref _Speed, value); }
        }

        /// <summary>
        /// 加速度
        /// </summary>

        private double _Acceleration = 0.1;

        [SugarColumn(IsNullable = false)]
        public double Acceleration
        {
            get { return _Acceleration; }
            set { SetProperty(ref _Acceleration, value); }
        }


        /// <summary>
        /// 减速度
        /// </summary>
        private double _Deceleration = 0.1;

        [SugarColumn(IsNullable = false)]
        public double Deceleration
        {
            get { return _Deceleration; }
            set { SetProperty(ref _Deceleration, value); }
        }
        /// <summary>
        /// 紧急停止减速度
        /// </summary>
        private double _KillDeceleration = 0.1;

        [SugarColumn(IsNullable = false)]
        public double KillDeceleration
        {
            get { return _KillDeceleration; }
            set { SetProperty(ref _KillDeceleration, value); }
        }
        /// <summary>
        /// 曲线速度
        /// </summary>
        private double _CurveSpeed = 0.1;

        [SugarColumn(IsNullable = false)]
        public double CurveSpeed
        {
            get { return _CurveSpeed; }
            set { SetProperty(ref _CurveSpeed, value); }
        }
    }
}
