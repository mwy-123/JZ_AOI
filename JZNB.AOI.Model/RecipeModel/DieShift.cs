using Dm.util;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Serialization;
using System.Reflection;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Logging;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.Camera;


namespace JZNB.AOI.Model.RecipeModel
{
    /// <summary>
    ///  Dieshift 数据模型
    /// </summary>
    public class DieShift: RecipeModuleBase
    {
        private bool _isEnable;

        /// <summary>
        /// 是否启用 Dieshift 功能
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

        //是否测高再拍照
        private bool _isHeightMeasure = true;
        public bool IsHeightMeasure
        {
            get => _isHeightMeasure;
            set
            {
                SetProperty(ref _isHeightMeasure, value);
            }
        }

        private MarkType _referenceMarkType;
        public MarkType ReferenceMarkType
        {
            get => _referenceMarkType;
            set
            {
                if (value != _referenceMarkType)
                {
                    _referenceMarkType = value;
                    OnPropertyChanged();
                }
            }
        }

        private MarkType _measureMarkType;
        public MarkType MeasureMarkType
        {
            get => _measureMarkType;
            set
             {
                if (value != _measureMarkType)
                {
                    _measureMarkType = value;
                    OnPropertyChanged();
                }
            }
        }

        private double _shiftRange;

        public string MethodName { get; set;}

        /// <summary>
        ///  Dieshift 范围
        /// </summary>
        public double DeltaXRange { get; set; }
        public double DeltaYRange { get; set; }
        public double DeltaRRange { get; set; }
        public double DeltaDistanceRange { get; set; }
        public bool IsYAxisReflection { get; set; } = false;

        //所有的Mark点
        private List<MarkPosition> markPositions = new List<MarkPosition>();
        public List<MarkPosition> MarkPositions
        {
            get => markPositions;
            set
            {
                SetProperty(ref markPositions, value);
            }
        }
        public List<int> Mynumber { get; set; } = new List<int>();
        public List<ImageRectangle> MarkRectangles { get; set; } = new List<ImageRectangle>();
    
        //可选的坐标系（基准）
        private List<CoordinatesInfo> coordinatesInfos = new List<CoordinatesInfo>();
        public List<CoordinatesInfo> CoordinatesInfos
        {
            get => coordinatesInfos;
            set
            {
                SetProperty(ref coordinatesInfos, value);
            }
        }

        //一个unit内die的信息
        private List<DieInfo> _measureDies = new List<DieInfo>();
        public List<DieInfo> MeasureDies
        {
            get => _measureDies;
            set
            {
                SetProperty(ref _measureDies, value);
            }
        }

        private List<UnitInfo> _measureUnits = new List<UnitInfo>();
        public List<UnitInfo> MeasureUnits
        {
            get => _measureUnits;
            set
            {
                SetProperty(ref _measureUnits, value);
            }
        }

        private List<UnitInfo> _referenceUnits = new List<UnitInfo>();
        public List<UnitInfo> ReferenceUnits
        { 
            get => _referenceUnits;
            set
            {
                SetProperty(ref _referenceUnits, value);
            }
        }

        public List<UnitInfo> BaseVales
        {
            get => _referenceUnits;
            set
            {
                SetProperty(ref _referenceUnits, value);
            }
        }

        private string _runningMarksPath = "";
        public void SetRunningMarksPath(string path)
        {
            _runningMarksPath = path;
        }
        public string GetRunningMarksPath()
        {
            return _runningMarksPath;
        }

        public string MeasureDiesSaveName { get; set; } = "MeasureDies";
        public string ReferenceUnitsSaveName { get; set; } = "ReferenceUnits";
        public DieShift()
        {
            Name = "DieShift";
            DisplayName = "Die Shift";
        }


        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }

        public override bool Cancel()
        {
            return true;
        }
    }
    public class DieResult
    {
        public MarkType MarkType { get; set; } = MarkType.LeftTopTwoCorner;
        //x y
        public Position2D LeftTopPos { get; set;}
        public Position2D RightBottomPos { get; set; }
        public Position2D LeftBottomPos { get; set; }
        public Position2D RightTopPos { get; set; }
        public Position2D GetCenterPos ()
        {
            if(MarkType == MarkType.LeftTopTwoCorner)
            {
                return new Position2D((LeftTopPos.X + RightBottomPos.X) / 2, (LeftTopPos.Y + RightBottomPos.Y) / 2);
            }
            else if(MarkType == MarkType.RightTopTwoCorner)
            {
                return new Position2D((LeftBottomPos.X + RightTopPos.X) / 2, (LeftBottomPos.Y + RightTopPos.Y) / 2);
            }
            else if(MarkType == MarkType.FourCorner)
            {
                return new Position2D();

                //return new Position2D((LeftTopPos.X + LeftBottomPos.X + RightTopPos.X + RightBottomPos.X) / 4, (LeftTopPos.Y + LeftBottomPos.Y + RightTopPos.Y + RightBottomPos.Y) / 4);
            }
            else
            {
                return new Position2D();
            }
            
        }

    }

    public class MeasureUnitResult
    {
        public int ID { get; set; }
        public int Row { get; set; }
        public int Col { get; set; }

        public List<MeasureDieResult> Dies = new List<MeasureDieResult>();

        public MeasureUnitResult(int iD, int row, int col, List<MeasureDieResult> dies)
        {
            ID = iD;
            Row = row;
            Col = col;
            Dies = dies;
        }
    }

    public class MeasureDieResult
    {
        public int ID { get; set; }
        public TransformResult Result{ get; set; }
        public MeasureDieResult(int id, TransformResult result)
        {
            ID = id;
            Result = result;
        }
        public MeasureDieResult()
        {

        }
    }




}
