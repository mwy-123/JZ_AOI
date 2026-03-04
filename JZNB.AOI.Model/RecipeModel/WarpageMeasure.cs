using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using static JZNB.AOI.Algo.WarpageCal;

namespace JZNB.AOI.Model.RecipeModel
{
    public class WarpageMeasure : RecipeModuleBase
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

        private bool isLoopMeasure;
        /// <summary>
        /// 是否选中圆环测量方式
        /// </summary>
        public bool IsLoopMeasure
        {
            get => isLoopMeasure;
            set
            {
                if (value != isLoopMeasure)
                {
                    isLoopMeasure = value;
                    OnPropertyChanged();
                }
            }
        }
        private bool isLineMeasure;
        /// <summary>
        /// 是否选中直线测量方式
        /// </summary>
        public bool IsLineMeasure
        {
            get => isLineMeasure;
            set
            {
                if (value != isLineMeasure)
                {
                    isLineMeasure = value;
                    OnPropertyChanged();
                }
            }
        }
        private bool isRandomMeasure;
        /// <summary>
        /// 是否选中圆环测量方式
        /// </summary>
        public bool IsRandomMeasure
        {
            get => isRandomMeasure;
            set
            {
                if (value != isRandomMeasure)
                {
                    isRandomMeasure = value;
                    OnPropertyChanged();
                }
            }
        }

        private double allowanceUpperLimit;
        /// <summary>
        /// 容差上限
        /// </summary>
        public double AllowanceUpperLimit
        {
            get => allowanceUpperLimit;
            set
            {
                if (value != allowanceUpperLimit)
                {
                    allowanceUpperLimit = value;
                    OnPropertyChanged();
                }
            }
        }
        private double allowanceLowerLimit;
        /// <summary>
        /// 容差下限
        /// </summary>
        public double AllowanceLowerLimit
        {
            get => allowanceLowerLimit;
            set
            {
                if (value != allowanceLowerLimit)
                {
                    allowanceLowerLimit = value;
                    OnPropertyChanged();
                }
            }
        }

        private double measureHeight;
        /// <summary>
        /// 容差下限
        /// </summary>
        public double MeasureHeight
        {
            get => measureHeight;
            set
            {
                if (value != measureHeight)
                {
                    measureHeight = value;
                    OnPropertyChanged();
                }
            }
        }

        private ObservableCollection<WarpageMeasurePosition> measurePoint = new();
        /// <summary>
        /// 所有测量点
        /// </summary>
        public ObservableCollection<WarpageMeasurePosition> MeasurePoint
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

        private ObservableCollection<WarpageLoopParam> measureLoop = new();
        /// <summary>
        /// 绘制圆环参数
        /// </summary>
        public ObservableCollection<WarpageLoopParam> MeasureLoop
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

        private ObservableCollection<WarpageRowParam> measureRow = new();
        /// <summary>
        /// 绘制圆环参数
        /// </summary>
        public ObservableCollection<WarpageRowParam> MeasureRow
        {
            get => measureRow;
            set
            {
                if (value != measureRow)
                {
                    measureRow = value;
                    OnPropertyChanged();
                }
            }
        }

        private ObservableCollection<AllowanceTable> allowanceTables = new();
        /// <summary>
        /// 绘制圆环参数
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

        public WarpageMeasure()
        {
            Name = "WarpageMeasure";
            DisplayName = "Warpage Measure";
        }
        public override bool Cancel()
        {
            return true;
        }

        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }
    }
    public partial class WarpageMeasurePosition : ViewModelBase
    {
        [ObservableProperty]
        private int _index = 0;

        [ObservableProperty]
        private double _x = 0;

        /// <summary>
        /// 图像坐标
        /// </summary>
        [ObservableProperty]
        private System.Windows.Point imagePoint = new System.Windows.Point();

        [ObservableProperty]
        private double _y = 0;

        [ObservableProperty]
        private double _r = 0;

        [ObservableProperty]
        private double _warpageValue = 0;
        /// <summary>
        /// 算法值
        /// </summary>
        [ObservableProperty]
        private double _algValue = 0;

    }

    public partial class WarpageLoopParam : ViewModelBase
    {
        /// <summary>
        /// 环号
        /// </summary>
        [ObservableProperty]
        private int index = 0;
        /// <summary>
        /// x轴位置
        /// </summary>
        [ObservableProperty]
        private double x = 0;
        /// <summary>
        /// r轴角度间隔
        /// </summary>
        [ObservableProperty]
        private double angle = 0;

        private int count = 0;
        public int Count
        {
            get
            {
                count = (int)(360 / Angle);
                return count;
            }
            set { count = value; OnPropertyChanged(); }
        }
    }
    public partial class WarpageRowParam : ViewModelBase
    {
        /// <summary>
        /// 环号
        /// </summary>
        [ObservableProperty]
        private int index = 0;
        /// <summary>
        /// Y轴位置
        /// </summary>
        [ObservableProperty]
        private double y = 0;
        /// <summary>
        /// x轴间隔
        /// </summary>
        [ObservableProperty]
        private double x = 0;

        private int count = 0;
        public int Count
        {
            get
            {
                count = (int)(300 / X);
                return count;
            }
            set { count = value; OnPropertyChanged(); }
        }
    }

    /// <summary>
    /// 容差表参数
    /// </summary>
    public partial class AllowanceTable : ViewModelBase
    {
        [ObservableProperty]
        private int _index = 0;
        /// <summary>
        /// 下限
        /// </summary>
        [ObservableProperty]
        private double _lowerLimit = 0;
        /// <summary>
        /// 上限
        /// </summary>
        [ObservableProperty]
        private double _upperLimit = 0;

        [ObservableProperty]
        private Color selectedColor = Colors.Green;


    }

    public class HeatPoint
    {
        public double X { get; set; }
        public double Y { get; set; }

        public double AlgValue { get; set; }
        public double Value { get; set; }
    }

    /// <summary>
    /// 通用无参消息基类
    /// </summary>
    public class EmptyMessage : ValueChangedMessage<object?>
    {
        public EmptyMessage() : base(null) { }
    }
    /// <summary>
    /// 更新点图消息（携带WarpageMeasurePosition数据）
    /// </summary>
    public class UpdateDotMapMessage : ValueChangedMessage<WarpageMeasurePosition>
    {
        public UpdateDotMapMessage(WarpageMeasurePosition point) : base(point) { }
    }

    /// <summary>
    /// 更新晶圆图消息（无参数）
    /// </summary>
    public class UpdateWaferMapMessage : ValueChangedMessage<MeasureRecipe>
    {
        public UpdateWaferMapMessage(MeasureRecipe recipe) : base(recipe) { }
    }

    /// <summary>
    /// 更新热力图消息（携带HeatPoint列表）
    /// </summary>
    public class UpdateHeatMapMessage : ValueChangedMessage<List<HeatPoint>>
    {
        public UpdateHeatMapMessage(List<HeatPoint> heatPoints) : base(heatPoints) { }
    }

    /// <summary>
    /// 清除所有画布消息
    /// </summary>
    public class ClearAllCanvasMessage : EmptyMessage { }

}
