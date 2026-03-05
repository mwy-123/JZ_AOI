using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZNB.AOI.Common;
using JZNB.AOI.Model.WarpageAndTTV;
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
        /// 测量高度（Z轴位置）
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

        private ObservableCollection<WarpageRowParam> measureRow = new();
        /// <summary>
        /// 绘制行参数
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



}
