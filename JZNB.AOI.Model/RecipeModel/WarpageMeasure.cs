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
        private bool _isDefault;

        /// <summary>
        /// 是否启用默认测量方式
        /// </summary>
        public bool IsDefault
        {
            get => _isDefault;
            set
            {
                if (value != _isDefault)
                {
                    _isDefault = value;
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

}
