using Dm.util;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.CameraDebugCali;
using JZNB.AOI.Model;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Service.CaliperService;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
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


namespace JZNB.AOI.Recipe.Model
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
        /// <summary>
        ///  Dieshift 范围
        /// </summary>
        public double ShiftRange
        {
            get => _shiftRange;
            set
            {
                SetProperty(ref _shiftRange, value);
                OnPropertyChanged();
            }
        }
        
        private bool _isOneDie;
        /// <summary>
        /// 是否仅对单条 Dieshift
        /// </summary>
        public bool IsOneDie
        {
            get => _isOneDie;
            set
            {
                SetProperty(ref _isOneDie, value);
            }
        }

        public bool IsYAxisReflection { get; set; } = false;

        private CaliperType _referenceCaliperType;
        /// <summary>
        /// Unit的卡尺类型
        /// </summary>
        public CaliperType ReferenceCaliperType
        {
            get => _referenceCaliperType;
            set
            {
                SetProperty(ref _referenceCaliperType, value);
            }
        }

        private CaliperType _measureCaliperType;
        /// <summary>
        /// Die的卡尺类型
        /// </summary>
        public CaliperType MeasureCaliperType
        {
            get => _measureCaliperType;
            set
            {
                SetProperty(ref _measureCaliperType, value);
            }
        }

        private List<DieInfo> _measureDies;
        public List<DieInfo> MeasureDies
        {
            get => _measureDies;
            set
            {
                SetProperty(ref _measureDies, value);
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

        private List<UnitInfo> _measureUnits = new List<UnitInfo>();
        public List<UnitInfo> MeasureUnits
        {
            get => _measureUnits;
            set
            {
                SetProperty(ref _measureUnits, value);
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

        private bool _isHeightMeasure = true;
        public bool IsHeightMeasure
        {
            get => _isHeightMeasure;
            set
            {
                SetProperty(ref _isHeightMeasure, value);
            }
        }
        private DateTime newJobTime;
        private string timeStr = "";
        

        public override bool Run(MeasureRecipe recipe)
        {
            _isCancel = false;
            newJobTime = DateTime.Now;
            timeStr = newJobTime.ToString("yy_MM_dd_HH_mm_ss");
            IMotionService motionService = NavContainer.NavService.Services.GetService<IMotionService>();
            IHeightMeasureSensorService heightMeasureService = NavContainer.NavService.Services.GetService<IHeightMeasureSensorService>();
            ICameraService cameraService = NavContainer.NavService.Services.GetService<ICameraService>();
            ICaliperService caliperService = NavContainer.NavService.Services.GetService<ICaliperService>();

            //补全基准点拍照得到值
            List<Position2D> allmarks = new List<Position2D>();

            //深拷贝并且补全偏移量校准offset
            var referenceUnit = GetOffsetRefenctUnits(recipe, ReferenceUnits);
            if (_isCancel)
                return false;
            //测高并且拍照识别获取基准点结果
            Position2D offset = recipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            List<Position2D> remarks;
            var references = SetUnitPos(referenceUnit, offset, recipe.RecipeName,caliperService,heightMeasureService,motionService,cameraService,out remarks);
            if(references ==null)
            {
                return false;
            }
            List<Position2D> refencePos = new List<Position2D>();
            refencePos.Clear();
            foreach (var reference in references)
            {
                var pos = new Position2D();

                pos = reference.GetCenterPos();
                refencePos.Add(pos);
            }
            foreach (var pos in remarks) 
            {
                allmarks.Add(pos);
            }

            //深拷贝选测Unit，补上偏移量校正的offset
            var measureUnit = GetOffsetUnits(recipe, MeasureUnits);

            //获取所有选测Die信息,并且赋值diemark点的stage坐标
            var res = GetAllDiesAndSetXY(measureUnit,recipe.WaferMapInfo.CameraKey, recipe.WaferMapInfo.LensKey);

            //测高并且补全选测Die的拍照高度
            SetDiesCameraHeight(measureUnit, heightMeasureService, motionService);

            List<Position2D> marks;

            List<MeasureUnitResult> unitResults = new List<MeasureUnitResult>();
            GrabAndGetRes(refencePos, measureUnit,recipe.RecipeName,recipe.DieShift.IsYAxisReflection, cameraService, motionService, caliperService, out unitResults,out marks);
            foreach (var pos in marks)
            {
                allmarks.Add(pos);
            }
            List< DieShiftResultInfo > resultsForCSV = new List< DieShiftResultInfo >();
            //todo 打印结果
            foreach(var unit in  unitResults)
            {
                foreach(var die in unit.Dies)
                {
                    var resultsInfo = new DieShiftResultInfo();
                    resultsInfo.ID = unit.ID;
                    resultsInfo.Row = unit.Row;
                    resultsInfo.Col = unit.Col;
                    resultsInfo.DieNo = die.ID;
                    resultsInfo.DeltaR = die.Result.Angle;
                    resultsInfo.DeltaX = die.Result.Midpoint.X;
                    resultsInfo.DeltaY = die.Result.Midpoint.Y;
                    resultsForCSV.Add(resultsInfo);
                }
            }
            ;
            string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", recipe.RecipeName, "DieShift", timeStr);
            string csvName = "resultsCSV.csv";
            string markcsvName = "marks.json";
            string path = Path.Combine(imageSaveDir, csvName);
            string markpath = Path.Combine(imageSaveDir, markcsvName);
            CsvHelper.ExportToCsv<DieShiftResultInfo>(resultsForCSV, path);
            JsonSerializerHelper.SerializeToFile<Position2D>(allmarks, markpath);
            SetRunningMarksPath(markpath);

            GC.Collect();
            return true;
        }
        //设置偏移量
        private List<UnitInfo> GetOffsetUnits(MeasureRecipe recipe, List<UnitInfo> units)
        {
            List<UnitInfo> newUnits = new List<UnitInfo>();
            Position2D offset = recipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            foreach (var unit in units) 
            {
                if(unit == null)
                {
                    continue;
                }
                UnitInfo newUnit = unit.DeepCopyBySerialization();
                newUnit.StagePosition.X = unit.StagePosition.X - offset.X;
                newUnit.StagePosition.Y = unit.StagePosition.Y - offset.Y;
                newUnits.Add(newUnit);
            }

            return newUnits;
        }
        //设置偏移量
        private List<UnitInfo> GetOffsetRefenctUnits(MeasureRecipe recipe, List<UnitInfo> units)
        {
            List<UnitInfo> newUnits = new List<UnitInfo>();
            if(_isCancel)
                return newUnits;
            foreach (var unit in units)
            {
                if (_isCancel)
                    break;
                if (unit == null)
                {
                    continue;
                }
                UnitInfo newUnit = unit.DeepCopyBySerialization();
              
                newUnits.Add(newUnit);
            }

            return newUnits;
        }

        private List<DieResult> SetUnitPos(List<UnitInfo> units,Position2D offset, string recipeName, ICaliperService caliperService, IHeightMeasureSensorService heightMeasure, IMotionService motionService,ICameraService cameraService,out List<Position2D> marks)
        {
            marks = new List<Position2D>();
            var dieResults = new List<DieResult>();
            //补全，获取高度差
            /*var heightMeasureOffset = MeasureRecipe.GetOffsetBetweenWhite10XHeightMeasure();
            double heighBaseValue = MeasureRecipe.HeightBaseValue;
            double heighMeasureZPos = MeasureRecipe.HeightMeasureZPos;*/
       
            foreach ( var unit in units)
            {
                unit.LeftTopPosition.X = unit.LeftTopPosition.X - offset.X;
                unit.LeftTopPosition.Y = unit.LeftTopPosition.Y - offset.Y;
                unit.RightBottomPosition.X = unit.RightBottomPosition.X - offset.X;
                unit.RightBottomPosition.Y = unit.RightBottomPosition.Y - offset.Y;

                unit.RightTopPosition.X = unit.RightTopPosition.X - offset.X;
                unit.RightTopPosition.Y = unit.RightTopPosition.Y - offset.Y;
                unit.LeftBottomPosition.X = unit.LeftBottomPosition.X - offset.X;
                unit.LeftBottomPosition.Y = unit.LeftBottomPosition.Y - offset.Y;
            }
        

            if (_isHeightMeasure)
            {
                foreach (var unit in units)
                {
                    if (_isCancel)
                        return dieResults;
                    HeightMeasureAndSetZ(unit.LeftTopPosition, motionService, heightMeasure);
                    if (_isCancel)
                        return dieResults;
                    HeightMeasureAndSetZ(unit.LeftBottomPosition, motionService, heightMeasure);
                    if (_isCancel)
                        return dieResults;
                    HeightMeasureAndSetZ(unit.RightBottomPosition, motionService, heightMeasure);
                    if (_isCancel)
                        return dieResults;
                    HeightMeasureAndSetZ(unit.RightTopPosition, motionService, heightMeasure);
                    // unitInfo.RightBottomPosition.Z = heightResult.FirstOrDefault() - heightOffset.;
                }
            }
           
            string cameraKey = string.Empty;
            string lensKey = string.Empty;
          
            foreach (var unit in units)
            {
                if (_isCancel)
                    return dieResults;
                var dieCenter = new Point();
                //设置对应镜头
                if (cameraKey == string.Empty || lensKey == string.Empty)
                {
                    if(ReferenceMarkType == MarkType.LeftTopTwoCorner)
                    {
                        cameraKey = unit.LeftTopPosition.CameraKey;
                        lensKey = unit.LeftTopPosition.LensKey;
                    }
                    else if(ReferenceMarkType == MarkType.RightTopTwoCorner)
                    {
                        cameraKey = unit.RightTopPosition.CameraKey;
                        lensKey = unit.RightTopPosition.LensKey;
                    }
     
                    SynthesisService.ChangeLens  (cameraKey, lensKey);
                }
              
                //需要补全图像保存位置
                string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", recipeName,"DieShift", timeStr, "Reference");
                if (!Directory.Exists(imageSaveDir))
                {
                    Directory.CreateDirectory(imageSaveDir);
                }
                int dieId = 0;
                if(unit.DieInfos.Count ==0)
                {
                    dieId = 0;
                }
                else
                {
                    dieId = 0;
                }
                
                string name = $"unitRow_{unit.Row}_unitCol_{unit.Column}_dieID_{dieId}";
                string savePath = Path.Combine(imageSaveDir, name);

                var dieResult = new DieResult();
                dieResult.MarkType = ReferenceMarkType;
                if (ReferenceMarkType == MarkType.LeftTopTwoCorner)
                {
                    var leftTop = new Position2D();
                    var rightBottom = new Position2D();
                    MoveAndGrab(unit.LeftTopPosition, savePath,caliperService,motionService,cameraService,out leftTop);
                    if (_isCancel)
                        return dieResults;
                    MoveAndGrab(unit.RightBottomPosition, savePath,caliperService,motionService,cameraService, out rightBottom);
                    if (_isCancel)
                        return dieResults;
                    marks.Add(leftTop);
                    marks.Add(rightBottom);
                    dieResult.LeftTopPos = leftTop;
                    dieResult.RightBottomPos = rightBottom;
                }
                else if(ReferenceMarkType == MarkType.RightTopTwoCorner)
                {
                    var rightTop = new Position2D();
                    var leftBottom = new Position2D();
                    MoveAndGrab(unit.RightTopPosition, savePath, caliperService, motionService, cameraService, out rightTop);
                    if (_isCancel)
                        return dieResults;
                    MoveAndGrab(unit.LeftBottomPosition, savePath, caliperService, motionService, cameraService, out leftBottom);
                    if (_isCancel)
                        return dieResults;
                    marks.Add(rightTop);
                    marks.Add(leftBottom);
                    dieResult.RightTopPos = rightTop;
                    dieResult.LeftBottomPos = leftBottom;
                }
                dieResults.Add(dieResult);
                if (_isCancel)
                    return dieResults;
            }
            return dieResults;
        }
        /// <summary>
        /// 测高并且补全选测Die的拍照高度，先判断该mark是否激活再测高补全
        /// </summary>
        /// <param name="mark">传入的Mark</param>
        /// <param name="motionService">运控服务</param>
        /// <param name="heightMeasure">测高服务</param>
        /// <returns></returns>
        public bool HeightMeasureAndSetZ(MarkPosition mark, IMotionService motionService, IHeightMeasureSensorService heightMeasure)
        {
            //以后从数据库拿
            /*double heighBaseValue = MeasureRecipe.HeightBaseValue;
            double heighMeasureZPos = MeasureRecipe.HeightMeasureZPos;*/
            double heighBaseValue = SynthesisService.GetHeightMeasureBaseValue();


            if (mark.IsActive)
            {
                var heightMeasureOffset = SynthesisService.GetOffsetHeighMeasure(mark.CameraKey, mark.LensKey);

                var changedMarkPos = new Position3D(mark.X - heightMeasureOffset.X, mark.Y - heightMeasureOffset.Y, mark.Z - heightMeasureOffset.Z);
                var heightPos = new Position3D();
                heightPos.X = changedMarkPos.X - mark.HeightMeasurePos.X;
                heightPos.Y = changedMarkPos.Y - mark.HeightMeasurePos.Y;
                heightPos.Z = changedMarkPos.Z;
                motionService.AxesAbsMove3D(heightPos);
                var heightResult = heightMeasure.StartOneAcquisition();
                heightMeasure.StopAcquisition();
                if (heightResult == null)
                {
                    return false;
                }
                if(heightResult.Count<2)
                {
                    return false;
                }
                if (heightResult[1] == 0)
                {
                    //Mark测高失败，设置默认值
                    LogService.Instance.Error($"heightMeasure:errer set default value:{mark.Z - heightMeasureOffset.Z + heightMeasureOffset.Z}", "DieShift");
                    return false;
                }
                else
                {
                    double heightValue1 = heightResult.FirstOrDefault();

                    if (Math.Abs(heighBaseValue - heightValue1) >100)
                    {
                        LogService.Instance.Error($"heightMeasure:errer set default value:{heightValue1}", "DieShift");
                        return false;
                    }
                }
               
      
                double heightValue = heightResult.FirstOrDefault();
                LogService.Instance.Info($"heightMeasure:{mark.Name},{heightPos.X},{heightPos.Y},{heightPos.Z}：{heightValue}", "DieShift");

                mark.Z = mark.Z  + (heighBaseValue - heightValue) / 1000 ;
            }
            return true;
        }
        /// <summary>
        /// 拍照卡尺匹配，得到stage坐标
        /// </summary>
        /// <param name="mark"></param>
        /// <param name="savePath"></param>
        /// <param name="caliperService"></param>
        /// <param name="motionService"></param>
        /// <param name="cameraService"></param>
        /// <param name="stagePos"></param>
        /// <returns></returns>
        public bool MoveAndGrab(MarkPosition mark,string savePath,ICaliperService caliperService, IMotionService motionService,ICameraService cameraService,out Position2D stagePos)
        {
            stagePos = new Position2D();
            if (!mark.IsActive)
            {
                return true;
            }
            string saveNamePos = $"_stageX_{mark.X.ToString("0.0000")}_stageY_{mark.Y.ToString("0.0000")}_stageZ_{mark.Z.ToString("0.0000")}.bmp";
            savePath = savePath + saveNamePos;
            string cameraKey = mark.CameraKey;
            string lensKey = mark.LensKey;
            var scale = cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey);
            var CameraSize = new Position2D(cameraService.GetCamera(cameraKey).Config.Width, cameraService.GetCamera(cameraKey).Config.Height);
            motionService.AxesAbsMove3D(mark);
            var image = cameraService.GetImageByCameraKey(cameraKey);
            try 
            {
                image.ToBitmap().Save(savePath, ImageFormat.Bmp);
            }
            catch (Exception e)
            {
                return false;
            }
            
            CaliperInfo caliper = mark.CaliperInfo.GetCaliperInfo();
            HObject h_image = new HObject();
            HOperatorSet.ReadImage(out h_image, savePath);
            var caliperPos = caliperService.GetMarkeLocal(h_image, caliper);
            h_image.Dispose();
            LogService.Instance.Info($"caliper result:{caliperPos.x},{caliperPos.y}", "DieShift");
            if(caliperPos.x.Equals(double.NaN)  || caliperPos.Equals(double.NaN))
            {
                stagePos = new Position2D(-999,-999);
                return false;
            }
           
            var imagePos = new Position2D(caliperPos.x, caliperPos.y);
            stagePos = OpenCVAlgService.GetTemplatePosOfStage(imagePos, mark, (int)CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X, scale.Y));

            return true;
        }

        //获取所有Die,并且把Die的mark点坐标替换为目标相机镜头坐标系
        private bool GetAllDiesAndSetXY(List<UnitInfo> measureUnits,string waferCamera,string waferLens) 
        {
            //深拷贝die的信息
            List<DieInfo> dies = new List<DieInfo>();
            foreach (var d in MeasureDies)
            {
                var newDie = new DieInfo();
                newDie = d.DeepCopyBySerialization();
                dies.Add(newDie);
            }

            //给选测Unit赋值Die信息并且补全实际stage坐标
            foreach (var unit in measureUnits)
            {
                List<DieInfo> unitDies = new List<DieInfo>();

                foreach (var die in dies)
                {
                    var newDie = die.DeepCopyBySerialization();
                    //先把Unit中心坐标转换为目标相机镜头坐标系

                    string dieCameraKey = newDie.LeftTopPosition.CameraKey;
                    string dieLenskey = newDie.LeftTopPosition.LensKey;
                    if (MeasureMarkType == MarkType.LeftTopTwoCorner )
                    {
                        dieCameraKey = newDie.LeftTopPosition.CameraKey;
                        dieLenskey = newDie.LeftTopPosition.LensKey;
                    }
                    else if(MeasureMarkType == MarkType.RightTopTwoCorner)
                    {
                        dieCameraKey = newDie.RightTopPosition.CameraKey;
                        dieLenskey = newDie.RightTopPosition.LensKey;

                    }
                    //获取unit相机镜头和实际测量die的相机镜头偏移量
                    var cameraOffset = SynthesisService.GetOffsetByKey(dieCameraKey, dieLenskey, waferCamera, waferLens);
    
                    //补全unit相机镜头和实际测量die的相机镜头偏移量
                    double uX = unit.StagePosition.X - cameraOffset.X;
                    double uY = unit.StagePosition.Y - cameraOffset.Y;
                    var unitStagePos = new Position2D(uX, uY);

                    //写入选测die的stage坐标
                    SetDieMarkPos(newDie.LeftTopPosition, unitStagePos);
                    SetDieMarkPos(newDie.RightBottomPosition, unitStagePos);
                    SetDieMarkPos(newDie.LeftBottomPosition, unitStagePos);
                    SetDieMarkPos(newDie.RightTopPosition, unitStagePos);
                    unitDies.Add(newDie);
                }
                unit.DieInfos = unitDies;
            }
            return true;
        }

        private void SetDieMarkPos(MarkPosition mark, Position2D unitstagePos)
        {
            if(!mark.IsActive)
            {
                return;
            }
            mark.X = unitstagePos.X - mark.X;
            mark.Y = unitstagePos.Y - mark.Y;
         
        }

        //测高获取拍照Z轴坐标
        private bool SetDiesCameraHeight(List<UnitInfo> measureDies,IHeightMeasureSensorService heightMeasure,IMotionService motionService)
        {
            foreach (var unit in measureDies)
            {
                if(_isCancel)
                {
                    return false;
                }
                if(_isHeightMeasure)
                {
                    foreach (var die in unit.DieInfos)
                    {
                        if (_isCancel)
                        {
                            return false;
                        }
                        HeightMeasureAndSetZ(die.LeftTopPosition, motionService, heightMeasure);
                        if (_isCancel)
                        {
                            return false;
                        }
                        HeightMeasureAndSetZ(die.RightBottomPosition, motionService, heightMeasure);
                        if (_isCancel)
                        {
                            return false;
                        }
                        HeightMeasureAndSetZ(die.LeftBottomPosition, motionService, heightMeasure);
                        if (_isCancel)
                        {
                            return false;
                        }
                        HeightMeasureAndSetZ(die.RightTopPosition, motionService, heightMeasure);
                    }

                }
                else
                {

                    foreach (var die in unit.DieInfos)
                    {
                        /*die.LeftTopPosition.Z = height;
                        die.RightBottomPosition.Z = height;
                        die.LeftBottomPosition.Z = height;
                        die.RightTopPosition.Z = height;*/
                    }
                }

            }
            return true;
        }

        /// <summary>
        /// 拍照量测所有Die的mark点并且输出结果
        /// </summary>
        /// <param name="referenceDies">参考点的stageXY坐标</param>
        /// <param name="measureDies">所有量测Unit包含的量测Die</param>
        /// <param name="cameraService"></param>
        /// <param name="motionService"></param>
        /// <param name="caliperService"></param>
        /// <param name="res">量测结果</param>
        /// <returns></returns>
        private bool GrabAndGetRes(List<Position2D> referenceDies,List<UnitInfo> measureDies,string recipeName,bool yAxisReflection, ICameraService cameraService,IMotionService motionService, ICaliperService caliperService,out  List<MeasureUnitResult> res,out List<Position2D> marks)
        {
            res = new List<MeasureUnitResult>();
            marks = new List<Position2D>();
         
            //获取参考点以建立坐标系
            var basePoss = new List<Point>();
            foreach (var pos in referenceDies)
            {
                basePoss.Add(new Point(pos.X, pos.Y));
            }
            if(basePoss.Count != 2)
            {
                marks = new List<Position2D>();

                return false;
            }

            //设定拍照存图路径
            string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", recipeName, "DieShift", timeStr, "Measure");
            if(!Directory.Exists(imageSaveDir))
            {
                Directory.CreateDirectory(imageSaveDir);
            }
            foreach (var unit in measureDies)
            {
                List<MeasureDieResult> measureDieResults = new List<MeasureDieResult>();
                foreach (var die in unit.DieInfos)
                {
                    if(_isCancel)
                    {
                        return false;
                    }
                    MeasureDieResult dieResult = new MeasureDieResult();
                    dieResult.ID = die.Index;

                    string unitSaveName = $"unitRow_{unit.Row}_unitCol_{unit.Column}_dieID_{die.Index}";
                    string imageSavePath = Path.Combine(imageSaveDir, unitSaveName);
                    ;
                    var leftTopStgaePos = new Position2D();
                    bool leftTopRes = MoveAndGrab(die.LeftTopPosition, imageSavePath,caliperService,motionService,cameraService, out leftTopStgaePos);

                    var leftBottomStgaePos = new Position2D();
                    bool leftBottomRes = MoveAndGrab(die.LeftBottomPosition, imageSavePath, caliperService, motionService, cameraService, out leftBottomStgaePos);

                    var rightTopStgaePos = new Position2D();
                    bool rightTopRes = MoveAndGrab(die.RightTopPosition, imageSavePath, caliperService, motionService, cameraService, out rightTopStgaePos);

                    var rightBottomStgaePos = new Position2D();
                    bool rightBottomRes = MoveAndGrab(die.RightBottomPosition, imageSavePath, caliperService, motionService, cameraService, out rightBottomStgaePos);
                    
                    List<Point> measurePoints = new List<Point>();
                    TransformResult dieShiftResult = new TransformResult();
                    if (_isCancel)
                    {
                        return false;
                    }
                    if (MeasureMarkType == MarkType.LeftTopTwoCorner)
                    {
                        measurePoints.Add(new Point(leftTopStgaePos.X, leftTopStgaePos.Y));
                        measurePoints.Add(new Point(rightBottomStgaePos.X, rightBottomStgaePos.Y));
                        marks.Add(leftTopStgaePos);
                        marks.Add(rightBottomStgaePos);

                        dieShiftResult = HalconService.CalculateLineInNewCoordinate(basePoss, measurePoints, yAxisReflection);
                    }
                    if (_isCancel)
                    {
                        return false;
                    }
                    else if(MeasureMarkType == MarkType.RightTopTwoCorner)
                    {
                        measurePoints.Add(new Point(rightTopStgaePos.X, rightTopStgaePos.Y));
                        measurePoints.Add(new Point(leftBottomStgaePos.X, leftBottomStgaePos.Y));
                        marks.Add(rightTopStgaePos);
                        marks.Add(leftBottomStgaePos);
                        dieShiftResult = HalconService.CalculateLineInNewCoordinate(basePoss, measurePoints, yAxisReflection);
                    }
                    else if(MeasureMarkType == MarkType.FourCorner)
                    {
                        //四角暂时没有更新
                      
                        //dieShiftResult = HalconService.CalculateLineInNewCoordinate(basePoss, measurePoints);
                    }
                    else if (MeasureMarkType == MarkType.Custom)
                    {
                        //自定义mark暂时没有更新
                    }
              
                    dieResult.Result = dieShiftResult;
                    measureDieResults.Add(dieResult);
                }
                var unitResults = new MeasureUnitResult(unit.Id, unit.Row, unit.Column, measureDieResults);
                res.Add(unitResults);
            }
            return true;
        }
        private bool _isCancel = false;
        //切换对应镜头方法，需实现
        private bool ChangeLens(string cameraKey,string lensKey,ICameraService cameraService)
        {
            /*var  camera = cameraService.GetCamera(cameraKey);
            LensConfig lensConfig = new LensConfig();
            camera?.MFTurret?.MoveDesignateLens(lensConfig!.Magnification);*/
            return true;
        }

        public override bool Cancel()
        {
            _isCancel = true;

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


    public static class CsvHelper
    {
        /// <summary>
        /// 将 List 对象导出为 CSV 文件
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="list">数据列表</param>
        /// <param name="filePath">文件路径</param>
        /// <param name="includeHeader">是否包含表头</param>
        /// <param name="delimiter">分隔符，默认逗号</param>
        public static void ExportToCsv<T>(List<T> list, string filePath, bool includeHeader = true, char delimiter = ',')
        {
            if (list == null || list.Count == 0)
                return;

            var csvContent = GenerateCsvContent(list, includeHeader, delimiter);
            File.WriteAllText(filePath, csvContent, Encoding.UTF8);
        }

        /// <summary>
        /// 生成 CSV 字符串内容
        /// </summary>
        public static string GenerateCsvContent<T>(List<T> list, bool includeHeader = true, char delimiter = ',')
        {
            var sb = new StringBuilder();
            var type = typeof(T);
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                               .Where(p => p.CanRead)
                               .ToArray();

            // 写入表头
            if (includeHeader && properties.Length > 0)
            {
                var headers = properties.Select(p => EscapeCsvField(p.Name));
                sb.AppendLine(string.Join(delimiter, headers));
            }

            // 写入数据行
            foreach (var item in list)
            {
                var values = properties.Select(p =>
                {
                    try
                    {
                        var value = p.GetValue(item, null);
                        return EscapeCsvField(value?.ToString() ?? string.Empty);

                    }
                    catch 
                    {
                        return null;
                    }

                });
                sb.AppendLine(string.Join(delimiter, values));
            }

            return sb.ToString();
        }

        /// <summary>
        /// CSV 字段转义处理
        /// </summary>
        private static string EscapeCsvField(string field)
        {
            if (string.IsNullOrEmpty(field))
                return string.Empty;

            // 如果字段包含逗号、双引号或换行符，用双引号包围
            if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
            {
                // 将字段中的双引号替换为两个双引号
                field = field.Replace("\"", "\"\"");
                return $"\"{field}\"";
            }

            return field;
        }
    }

    public class JsonSerializerHelper
    {
        // 序列化
        public static string SerializeList<T>(List<T> list)
        {
            return JsonSerializer.Serialize(list);
        }

        // 序列化到文件
        public static void SerializeToFile<T>(List<T> list, string filePath)
        {
            var json = JsonSerializer.Serialize(list, new JsonSerializerOptions
            {
                WriteIndented = true // 格式化的JSON
            });
            File.WriteAllText(filePath, json);
        }

        // 反序列化
        public static List<T> DeserializeList<T>(string json)
        {
            return JsonSerializer.Deserialize<List<T>>(json);
        }

        // 从文件反序列化
        public static List<T> DeserializeFromFile<T>(string filePath)
        {
           
            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<List<T>>(json);
        }
    }

}
