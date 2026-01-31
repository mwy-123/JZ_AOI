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



        private ObservableCollection<WarpageMeasureLoop> _warpageMeasureLoop = new();

        /// <summary>
        /// 默认测量方式
        /// </summary>
        public ObservableCollection<WarpageMeasureLoop> WarpageMeasureLoop
        {
            get => _warpageMeasureLoop;
            set
            {
                if (value != _warpageMeasureLoop)
                {
                    _warpageMeasureLoop = value;
                    OnPropertyChanged();
                }
            }
        }

        private List<UnitInfo> _unitInfos = new List<UnitInfo>();
        /// <summary>
        /// 自定义方式测量点信息列表
        /// </summary>
        public List<UnitInfo> UnitInfos
        {
            get => _unitInfos;
            set
            {
                if (value != _unitInfos)
                {
                    _unitInfos = value;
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

        private int _index = 0;
        public int Index
        {
            get { return _index; }
            set { _index = value; OnPropertyChanged(); }
        }

        private double _positionX = 0;
        public double PositionX
        {
            get { return _positionX; }
            set { _positionX = value; OnPropertyChanged(); }

        }
        private double _positionY = 0;
        public double PositionY
        {
            get { return _positionY; }
            set { _positionY = value; OnPropertyChanged(); }

        }
        private double _warpageValue = 0;
        public double WarpageValue
        {
            get { return _warpageValue; }
            set { _warpageValue = value; OnPropertyChanged(); }
        }
    }

    public partial class WarpageMeasureLoop : ViewModelBase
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
        /// 每环测量点数
        /// </summary>
        private int _positionCount = 0;
        public int PositionCount
        {
            get { return _positionCount; }
            set { _positionCount = value; OnPropertyChanged(); }

        }
    }

}
