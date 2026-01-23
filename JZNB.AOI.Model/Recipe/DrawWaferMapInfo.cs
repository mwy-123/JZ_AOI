using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    public class DrawWaferMapInfo : ObservableObject
    {
        private string _waferMapName = "waferMap";
        public string WaferMapName
        {
            get => _waferMapName;
            set
            {
                SetProperty(ref _waferMapName, value);
            }
        }

        private DrawNotchInfo _drawNotchInfo  = new DrawNotchInfo();
        public DrawNotchInfo DrawNotchInfo
        {
            get => _drawNotchInfo;
            set
            {
                SetProperty(ref _drawNotchInfo, value);
            }
        }

        /// <summary>
        /// 网格间距
        /// </summary>
        private double step = 1;
        public double Step
        {
            get => step;
            set
            {
                SetProperty(ref step, value);
            }
        }

        private int _rowCount = 49;
        public int RowCount
        {
            get => _rowCount;
            set
            {
                SetProperty(ref _rowCount, value);
            }
        }

        private int _columnCount = 48;
        public int ColumnCount
        {
            get => _columnCount;
            set
            {
                SetProperty(ref _columnCount, value);
            }
        }

        private Position2D _unitStep = new Position2D(5.8, 5.6);
        public Position2D UnitStep
        {
            get => _unitStep;
            set
            {
                SetProperty(ref _unitStep, value);
            }
        }

        private double _waferRadius = 150;
        public double WaferRadius
        {
            get => _waferRadius;
            set
            {
                SetProperty(ref _waferRadius, value);
            }
        }

        private List<List<UnitInfo>> _allUnits = new List<List<UnitInfo>>();

        public List<List<UnitInfo>> AllUnits
        {
            get => _allUnits;
            set
            {
                SetProperty(ref _allUnits, value);
            }
        }

        public DrawWaferMapInfo()
        {
          
        }
    }

    public class DrawNotchInfo : ObservableObject
    {
        public string NotchName { get; set; }

        public NotchDirection NotchDirection { get; set; } 

        private double _notchAngle = 2; // notch缺口的扇形角度（度）
        public double NotchAngle
        {
            get => _notchAngle;
            set
            {
                SetProperty(ref _notchAngle, value);
            }
        }

        private double _notchDepth = 0.5; // notch缺口的深度（格数）
        public double NotchDepth
        {
            get => _notchDepth;
            set
            {
                SetProperty(ref _notchDepth, value);
            }
        }

        private double _notchPositionAngle = 90.0d; // notch的位置角度（0=右侧，90=上方，180=左侧，270=下方）
        public double NotchPositionAngle
        {
            get => _notchPositionAngle;
            set
            {
                SetProperty(ref _notchPositionAngle, value);
            }
        }
        private bool _showNotch = true;
        public bool ShowNotch
        {
            get => _showNotch;
            set
            {
                SetProperty(ref _showNotch, value);
            }
        }
        private double _notchRadius = 0.5; // notch缺口的半径（格数）
        public double NotchRadius
        {
            get => _notchRadius;
            set
            {
                SetProperty(ref _notchRadius, value);
            }
        }
    }
}
