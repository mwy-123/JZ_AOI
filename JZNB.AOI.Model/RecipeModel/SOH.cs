using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera.ROI;
using System;
using System.Collections.Concurrent;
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
    public class SOHModel : RecipeModuleBase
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

        private bool _isCustomChipThickness = true;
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

        private double _measureHeightZNum = 30;
        /// <summary>
        /// 测高Z轴高度值
        /// </summary>
        public double MeasureHeightZNum
        {
            get => _measureHeightZNum;
            set
            {
                if (value != _measureHeightZNum)
                {
                    _measureHeightZNum = value;
                    for (int i = 0; i < this._dieList.Count; i++)
                    {
                        for (int j = 0; j < this._dieList[i].PhyDieHeightMeasurePoint.Count; j++)
                        {
                            this._dieList[i].PhyDieHeightMeasurePoint[j].Z = _measureHeightZNum;
                        }
                    }
                    for (int i = 0; i < this._dieList.Count; i++)
                    {
                        for (int j = 0; j < this._dieList[i].PhyBoardHeightMeasurePoint.Count; j++)
                        {
                            this._dieList[i].PhyBoardHeightMeasurePoint[j].Z = _measureHeightZNum;
                        }
                    }
                    OnPropertyChanged();
                }
            }
        }

        private double _measureThickZNum = 30;
        /// <summary>
        /// 测高Z轴高度值
        /// </summary>
        public double MeasureThickZNum
        {
            get => _measureThickZNum;
            set
            {
                if (value != _measureThickZNum)
                {
                    _measureThickZNum = value;
                    for (int i = 0; i < this._dieList.Count; i++)
                    {
                        for (int j = 0; j < this._dieList[i].PhyThickMeasurePoint.Count; j++)
                        {
                            this._dieList[i].PhyThickMeasurePoint[j].Z = _measureHeightZNum;
                        }
                    }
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
                // 核心逻辑：如果当前已经选中了一个有效位置，且新值不为 null
                if (_selectedDieIndex >= 0 && _selectedDieIndex < _dieList.Count && value != null)
                {
                    _dieList[_selectedDieIndex] = value;
                }
            }
        }

        #endregion

        #region 测量结果 (运行时数据，不需要序列化)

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

        public SOHModel()
        {
            Name = "SOH";
            DisplayName = "SOH";
            Description = "Stand-off Height 测量模块，用于测量芯片引脚高度和厚度";

            // 初始化默认值
            InitializeDefaults();
        }

        private void InitializeDefaults()
        {
            // 初始化集合
            DieList = new ObservableCollection<SingleDieInfo>();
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
    }

    public class SerializablePoint3D
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        [XmlIgnore]
        public Point3D Point3D
        {
            get => new Point3D(X, Y, Z);
            set
            {
                X = value.X;
                Y = value.Y;
                Z = value.Z;
            }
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
        //绘图用
        public ObservableCollection<RoiItem> DieheightMeasurePoints = new();
        //绘图用
        public ObservableCollection<RoiItem> BoardHeightMeasurePoints = new();

        public List<SerializablePoint3D> PhyDieHeightMeasurePoint = new List<SerializablePoint3D>();
        public List<SerializablePoint3D> PhyBoardHeightMeasurePoint = new List<SerializablePoint3D>();
        public List<SerializablePoint3D> PhyThickMeasurePoint = new List<SerializablePoint3D>();



        /// <summary>
        /// 显示名称（用于ComboBox显示）
        /// </summary>
        [XmlIgnore]
        public string DisplayName => $"Die {Index}: {Name}";

    }

    /// <summary>
    /// SOH测量结果（运行时数据，通常不需要序列化到Recipe中）
    /// </summary>
    public class SOHSingleMeasureResult
    {
        public int UnitRow { get; set; } = 0;
        public int UnitCol { get; set; } = 0;
        public int DieID { get; set; } = 0;
        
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
    }

    public class SOHMeasureResult
    {
        public ConcurrentBag<SOHSingleMeasureResult> SOHAllResult { get; set; } = new ConcurrentBag<SOHSingleMeasureResult>();
        public bool IsOK { get; set; } = false;

        public void ClearResult()
        {
            SOHAllResult.Clear();
            IsOK = true;
        }
    }
}