using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
        /// r轴角度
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

    public partial class WarpageMeasureEvent : ViewModelBase
    {

        /// <summary>
        /// 通知界面更新
        /// </summary>
        public event Action<WarpageMeasurePosition, double, double, double, double>? OnNoticeUpdateMap;

        /// <summary>
        /// 更新圆环map
        /// </summary>
        public event Action? OnUpdateLoopMap;

        /// <summary>
        /// 更新热力图
        /// </summary>
        public event Action? OnUpdateHeatMap;

        /// <summary>
        /// 清除圆环画布和热力图画布
        /// </summary>
        public event Action? OnClearAllCanvas;

        /// <summary>
        /// 更新圆环map
        /// </summary>
        public event Action? OnUpdateDotMap;

        /// <summary>
        /// 通知界面更新
        /// </summary>
        /// <param name="point">需要更新的点</param>
        /// <param name="endAngle">结束角度</param>
        /// <param name="outerRadius"> 外圆半径</param>
        /// <param name="innerRadius"> 内圆半径</param>
        public void NoticeUpdateMap(WarpageMeasurePosition point, double startAngle, double endAngle, double outerRadius, double innerRadius)
        {
            OnNoticeUpdateMap?.Invoke(point, startAngle, endAngle, outerRadius, innerRadius);
        }

        public void UpdateLoopMap()
        {
            OnUpdateLoopMap?.Invoke();
        }

        public void ClearAllCanvas()
        {
            OnClearAllCanvas?.Invoke();
        }
        public void UpdateDotMap()
        {
            OnUpdateDotMap?.Invoke();
        }
        public void UpdateHeatMap()
        {
            OnUpdateHeatMap?.Invoke();
        }

    }

}
