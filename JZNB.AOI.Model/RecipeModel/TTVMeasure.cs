using JZNB.AOI.Common;
using JZNB.AOI.Model.WarpageAndTTV;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel
{
    public class TTVMeasure : RecipeModuleBase
    {
        private bool _isEnable;

        /// <summary>
        /// 是否启用 WarpageMeasure 功能
        /// </summary>
        public bool IsEnable
        {
            get => _isEnable;
            set
            {
                if (value != _isEnable)
                {
                    _isEnable = value;
                    OnPropertyChanged();
                }
            }
        }


        public TTVMeasure()
        {
            Name = "TTVMeasure";
            DisplayName = "TTV Measure";
        }
        public override bool Cancel()
        {
            return true;
        }

        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }
        private ObservableCollection<MeasureDotInfo> measurePoint = new();
        /// <summary>
        /// 所有测量点
        /// </summary>
        public ObservableCollection<MeasureDotInfo> MeasurePoint
        {
            get => measurePoint;
            set
            {
                if (value != measurePoint)
                {
                    measurePoint = value;
                    OnPropertyChanged();
                }
            }
        }

        private ObservableCollection<CircleInfo> measureLoop = new();
        /// <summary>
        /// 绘制圆环参数
        /// </summary>
        public ObservableCollection<CircleInfo> MeasureLoop
        {
            get => measureLoop;
            set
            {
                if (value != measureLoop)
                {
                    measureLoop = value;
                    OnPropertyChanged();
                }
            }
        }
        private ObservableCollection<AllowanceTable> allowanceTables = new();
        /// <summary>
        /// 容差表数据
        /// </summary>
        public ObservableCollection<AllowanceTable> AllowanceTables
        {
            get => allowanceTables;
            set
            {
                if (value != allowanceTables)
                {
                    allowanceTables = value;
                    OnPropertyChanged();
                }
            }
        }

    }
    public partial class TTVMeasureLoopData : ViewModelBase
    {
        /// <summary>
        /// 环号
        /// </summary>
        private int _index = 0;
        public int Index
        {
            get { return _index; }
            set { _index = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// X轴位置
        /// </summary>
        private double _xAxisPosition = 0.0;
        public double XAxisPosition
        {
            get { return _xAxisPosition; }
            set { _xAxisPosition = value; OnPropertyChanged(); }

        }
        /// <summary>
        /// 角度间隔
        /// </summary>
        private double _angleSpace = 0.0;
        public double AngleSpace
        {
            get { return _angleSpace; }
            set { _angleSpace = value; OnPropertyChanged();}

        }
        /// <summary>
        /// 一圈的所有测点数据
        /// </summary>
        private ObservableCollection<TTVCirclePoint> circlePoint = new();
        public ObservableCollection<TTVCirclePoint> CirclePoint
        {
            get { return circlePoint; }
            set { circlePoint = value; OnPropertyChanged(); }

        }
    }

    /// <summary>
    /// 点的数据类
    /// </summary>
    public class TTVCirclePoint
    {
        public int Id { get; set; } = 0;
        public double X { get; set; } = 0.0;
        public double Y { get; set; } = 0.0;
        public double Radius { get; set; } = 0.0;  // 所属圆的半径
        public double Angle { get; set; } = 0.0;   // 角度
        public bool IsSelected { get; set; } = true;
    }

    /// <summary>
    /// 同步测量数据类
    /// </summary>
    public class SynchronousMeasureData:ViewModelBase
    {
        /// <summary>
        /// 点号
        /// </summary>
        private int _index = 0;
        public int Index
        {
            get { return _index; }
            set { _index = value; OnPropertyChanged(); }
        }
        /// <summary>
        /// X轴位置
        /// </summary>
        private double _xAxisPosition = 0.0;
        public double XAxisPosition
        {
            get { return _xAxisPosition; }
            set { _xAxisPosition = value; OnPropertyChanged(); }

        }
        /// <summary>
        /// R轴位置
        /// </summary>
        private double _rAxisPosition = 0.0;
        public double RAxisPosition
        {
            get { return _rAxisPosition; }
            set { _rAxisPosition = value; OnPropertyChanged(); }

        }
        /// <summary>
        /// 当前测量值
        /// </summary>
        private double _curMeasureValue = 0.0;
        public double CurMeasureValue
        {
            get { return _curMeasureValue; }
            set { _curMeasureValue = value; OnPropertyChanged(); }

        }
        public SynchronousMeasureData(int index,double xPos,double rPos,double value)
        {
            this.Index = index;
            this.XAxisPosition = xPos;
            this.RAxisPosition = rPos;
            this.CurMeasureValue = value;
        }
    }
}
