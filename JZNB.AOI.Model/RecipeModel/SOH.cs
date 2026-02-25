using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera.ROI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel
{
    public class SOH : RecipeModuleBase
    {
        #region 基本设置

        private bool _isEnable = true;
        /// <summary>
        /// 是否启用SOH测量功能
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

        private bool _isCustomChipThickness;
        /// <summary>
        /// 是否自定义芯片厚度
        /// </summary>
        public bool IsCustomChipThickness
        {
            get => _isCustomChipThickness;
            set
            {
                if (value != _isCustomChipThickness)
                {
                    _isCustomChipThickness = value;
                    OnPropertyChanged();
                }
            }
        }

        private bool _isFlyMeasureEnabled;
        /// <summary>
        /// 是否启用飞拍测量
        /// </summary>
        public bool IsFlyMeasureEnabled
        {
            get => _isFlyMeasureEnabled;
            set
            {
                if (value != _isFlyMeasureEnabled)
                {
                    _isFlyMeasureEnabled = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region 测量参数

        private double _testChipThickness = 0.0;
        /// <summary>
        /// 测试芯片厚度(μm)
        /// </summary>
        public double TestChipThickness
        {
            get => _testChipThickness;
            set
            {
                // 添加数值验证，避免无效值
                if (!double.IsNaN(value) && !double.IsInfinity(value) && value >= 0 && value != _testChipThickness)
                {
                    _testChipThickness = value;
                    OnPropertyChanged();
                }
            }
        }

        private double _testSOHThreshold = 0.0;
        /// <summary>
        /// 默认SOH阈值(μm)
        /// </summary>
        public double TestSOHThreshold
        {
            get => _testSOHThreshold;
            set
            {
                // 添加数值验证，避免无效值
                if (!double.IsNaN(value) && !double.IsInfinity(value) && value >= 0 && value != _testSOHThreshold)
                {
                    _testSOHThreshold = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region Die相关
        private ObservableCollection<SingleDieInfo> _dieList = new();
        /// <summary>
        /// Die列表
        /// </summary>
        public ObservableCollection<SingleDieInfo> DieList
        {
            get => _dieList;
            set
            {
                if (value != _dieList)
                {
                    _dieList = value ?? new ObservableCollection<SingleDieInfo>();
                    OnPropertyChanged();
                }
            }
        }

        private int _selectedDieIndex = -1;
        /// <summary>
        /// 当前选择的Die索引
        /// </summary>
        public int SelectedDieIndex
        {
            get => _selectedDieIndex;
            set
            {
                if (value != _selectedDieIndex)
                {
                    _selectedDieIndex = value;
                    OnPropertyChanged();
                    // 当选择的Die变化时，更新相关属性
                    UpdateCurrentDieProperties();
                }
            }
        }

        [XmlIgnore]
        public SingleDieInfo? SelectedDie
        {
            get
            {
                if (_selectedDieIndex >= 0 && _selectedDieIndex < _dieList.Count)
                {
                    return _dieList[_selectedDieIndex];
                }
                return null;
            }
            set
            {
                if (value != null && _dieList.Contains(value))
                {
                    SelectedDieIndex = _dieList.IndexOf(value);
                }
                else
                {
                    SelectedDieIndex = -1;
                }
            }
        }

        #endregion

        #region 测量点管理

        private ObservableCollection<RoiItem> _dieheightMeasurePoints = new();
        /// <summary>
        /// 芯片测高点集合
        /// </summary>
        public ObservableCollection<RoiItem> DieHeightMeasurePoints
        {
            get => _dieheightMeasurePoints;
            set
            {
                if (value != _dieheightMeasurePoints)
                {
                    _dieheightMeasurePoints = value;
                    OnPropertyChanged();
                }
            }
        }

        private ObservableCollection<RoiItem> _boardheightMeasurePoints = new();
        /// <summary>
        /// 基板测高点集合
        /// </summary>
        public ObservableCollection<RoiItem> BoardHeightMeasurePoints
        {
            get => _boardheightMeasurePoints;
            set
            {
                if (value != _boardheightMeasurePoints)
                {
                    _boardheightMeasurePoints = value;
                    OnPropertyChanged();
                }
            }
        }

        private ObservableCollection<RoiItem> _thicknessMeasurePoints = new();
        /// <summary>
        /// 测厚点集合
        /// </summary>
        public ObservableCollection<RoiItem> ThicknessMeasurePoints
        {
            get => _thicknessMeasurePoints;
            set
            {
                if (value != _thicknessMeasurePoints)
                {
                    _thicknessMeasurePoints = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region 测量结果 (运行时数据，不需要序列化)

        [XmlIgnore]
        public ObservableCollection<SOHMeasureResult> MeasureResults { get; set; } = new();

        /// <summary>
        /// 当前Die厚度设定值
        /// </summary>
        [XmlIgnore]
        public double CurrentThicknessValue
        {
            get => SelectedDie?.CustomThickness ?? 0.0;
            set
            {
                if (SelectedDie != null && !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0 && value != SelectedDie.CustomThickness)
                {
                    SelectedDie.CustomThickness = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 最大SOH值（运行时数据，不序列化）
        /// </summary>
        [XmlIgnore]
        public double CurrentMaxSOHValue
        {
            get => SelectedDie?.SOHThresholdMax ?? 0.0;
            set
            {
                if (SelectedDie != null && !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0 && value != SelectedDie.SOHThresholdMax)
                {
                    SelectedDie.SOHThresholdMax = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 最小SOH值（运行时数据，不序列化）
        /// </summary>
        [XmlIgnore]
        public double CurrentMinSOHValue
        {
            get => SelectedDie?.SOHThresholdMin ?? 0.0;
            set
            {
                if (SelectedDie != null && !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0 && value != SelectedDie.SOHThresholdMin)
                {
                    SelectedDie.SOHThresholdMin = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        #region UnitMap相关

        public bool _isUnitMapLoaded = false;
        /// <summary>
        /// 是否已加载UnitMap（运行时状态，不序列化）
        /// </summary>
        [XmlIgnore]
        public bool IsUnitMapLoaded
        {
            get => _isUnitMapLoaded;
            set
            {
                if (value != _isUnitMapLoaded)
                {
                    _isUnitMapLoaded = value;
                    OnPropertyChanged();
                }
            }
        }

        #endregion

        public SOH()
        {
            Name = "SOH";
            DisplayName = "SOH测量";
            Description = "Stand-off Height 测量模块，用于测量芯片引脚高度和厚度";

            // 初始化默认值
            InitializeDefaults();
        }

        private void InitializeDefaults()
        {
            // 初始化集合
            DieList = new ObservableCollection<SingleDieInfo>();
            DieHeightMeasurePoints = new ObservableCollection<RoiItem>();
            BoardHeightMeasurePoints = new ObservableCollection<RoiItem>();
            ThicknessMeasurePoints = new ObservableCollection<RoiItem>();
            MeasureResults = new ObservableCollection<SOHMeasureResult>();
        }

        /// <summary>
        /// 更新当前Die相关属性
        /// </summary>
        private void UpdateCurrentDieProperties()
        {
            OnPropertyChanged(nameof(SelectedDie));
            OnPropertyChanged(nameof(CurrentThicknessValue));
            OnPropertyChanged(nameof(CurrentMaxSOHValue));
            OnPropertyChanged(nameof(CurrentMinSOHValue));
        }

        /// <summary>
        /// 添加Die到列表
        /// </summary>
        /// <param name="die">Die信息</param>
        public void AddDie(SingleDieInfo die)
        {
            if (die != null && !DieList.Contains(die))
            {
                DieList.Add(die);
            }
        }

        /// <summary>
        /// 根据索引选择Die
        /// </summary>
        /// <param name="index">Die索引</param>
        public void SelectDieByIndex(int index)
        {
            if (index >= 0 && index < DieList.Count)
            {
                SelectedDieIndex = index;
            }
        }

        public override bool Cancel()
        {
            return true;
        }

        public override bool Run(MeasureRecipe recipe)
        {
            try
            {
                // TODO: 实现具体的测量逻辑
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        /// <summary>
        /// 清除所有测量点
        /// </summary>
        public void ClearAllMeasurePoints()
        {
            DieHeightMeasurePoints.Clear();
            BoardHeightMeasurePoints.Clear();
            ThicknessMeasurePoints.Clear();
        }

        /// <summary>
        /// 清除测量结果
        /// </summary>
        public void ClearMeasureResults()
        {
            MeasureResults.Clear();
        }
    }

    /// <summary>
    /// Die信息类
    /// </summary>
    public class SingleDieInfo
    {
        public int Index { get; set; }
        public string Name { get; set; } = string.Empty;
        public double CustomThickness { get; set; } = 0.0;
        public double SOHThresholdMin { get; set; } = 0.0;
        public double SOHThresholdMax { get; set; } = 100.0;

        /// <summary>
        /// 显示名称（用于ComboBox显示）
        /// </summary>
        [XmlIgnore]
        public string DisplayName => $"Die {Index}: {Name}";
    }

    /// <summary>
    /// SOH测量点
    /// </summary>
    public class SOHMeasurePoint
    {
        // Point3D 不能直接序列化，需要分解为基本类型
        public double DetectPointX { get; set; }
        public double DetectPointY { get; set; }
        public double DetectPointZ { get; set; }
        
        [XmlIgnore]
        public Point3D DetectPoint
        {
            get => new Point3D(DetectPointX, DetectPointY, DetectPointZ);
            set
            {
                DetectPointX = value.X;
                DetectPointY = value.Y;
                DetectPointZ = value.Z;
            }
        }

        public SOHMeasureType MeasureType { get; set; } = SOHMeasureType.Height;
    }

    /// <summary>
    /// SOH测量结果（运行时数据，通常不需要序列化到Recipe中）
    /// </summary>
    public class SOHMeasureResult
    {
        public int UnitID { get; set; } = 0;
        public int DieID { get; set; } = 0;
        public int IndexID { get; set; } = 0;
        
        // 分解point3d为基本类型
        public double DieMeasurePointX { get; set; }
        public double DieMeasurePointY { get; set; }
        public double DieMeasurePointZ { get; set; }
        
        public double BoardMeasurePointX { get; set; }
        public double BoardMeasurePointY { get; set; }
        public double BoardMeasurePointZ { get; set; }
        
        public double ThicknessMeasurePointX { get; set; }
        public double ThicknessMeasurePointY { get; set; }
        public double ThicknessMeasurePointZ { get; set; }
        
        public double SOHMeasureValue { get; set; } = 0.0;
        public bool IsOK { get; set; } = false;

        // 便于使用的包装属性（不序列化）
        [XmlIgnore]
        public point3d DieMeasurePoint
        {
            get => new point3d { x = DieMeasurePointX, y = DieMeasurePointY, z = DieMeasurePointZ };
            set
            {
                DieMeasurePointX = value.x;
                DieMeasurePointY = value.y;
                DieMeasurePointZ = value.z;
            }
        }

        
        public point3d BoardMeasurePoint
        {
            get => new point3d { x = BoardMeasurePointX, y = BoardMeasurePointY, z = BoardMeasurePointZ };
            set
            {
                BoardMeasurePointX = value.x;
                BoardMeasurePointY = value.y;
                BoardMeasurePointZ = value.z;
            }
        }

        [XmlIgnore]
        public point3d ThicknessMeasurePoint
        {
            get => new point3d { x = ThicknessMeasurePointX, y = ThicknessMeasurePointY, z = ThicknessMeasurePointZ };
            set
            {
                ThicknessMeasurePointX = value.x;
                ThicknessMeasurePointY = value.y;
                ThicknessMeasurePointZ = value.z;
            }
        }
    }

    /// <summary>
    /// SOH测量类型枚举
    /// </summary>
    public enum SOHMeasureType
    {
        /// <summary>
        /// 测高
        /// </summary>
        Height,
        /// <summary>
        /// 测厚
        /// </summary>
        Thickness
    }
}