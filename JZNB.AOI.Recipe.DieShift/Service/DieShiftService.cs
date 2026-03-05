using Dm.util;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
using SqlSugar;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.IO;


namespace JZNB.AOI.Recipe.DieShiftModule.Service
{
    public class DieShiftService
    {
        IHeightMeasureSensorService _heightMeasureSensorService;
        ICameraService _cameraService;
        IMotionService _motionService;
        public DieShiftService(MeasureRecipe recipe)
        {
            _heightMeasureSensorService = NavService.Services.GetService<IHeightMeasureSensorService>();
            _cameraService = NavService.Services?.GetService<ICameraService>();
            _motionService = NavService.Services?.GetService<IMotionService>();
            _recipe = recipe;
            _nowDieShift = recipe.DieShift;
        }
        private MeasureRecipe _recipe;
        private DieShift _nowDieShift;

        //异步线程控制CTS区分运动线程和处理线程
        private CancellationTokenSource _grabCTS;
        private CancellationTokenSource _processCTS;
        public bool RunDieShift()
        {
            return true;
        }
        private DateTime newJobTime;
        string timeStr;
        public bool RunNew(MeasureRecipe recipe)
        {
            if (recipe == null || _nowDieShift == null)
            {
                LogService.Instance.Error("DieShiftService:Run:recipe or DieShift is null","DieShiftService");
                return false;
            }
            newJobTime = DateTime.Now;
            timeStr = newJobTime.ToString("yy_MM_dd_HH_mm_ss");

            //补全基准点拍照得到值
            List<Position2D> allmarks = new List<Position2D>();

            //深拷贝并且补全偏移量校准offset
            var referenceUnit = GetOffsetRefenctUnits(recipe, _nowDieShift.ReferenceUnits);
        
            //测高并且拍照识别获取基准点结果
            Position2D offset = recipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            var references = new List<DieResult>();
            List<Position2D> remarks;
      
            references = SetUnitPos(referenceUnit, offset, recipe.RecipeName, _heightMeasureSensorService, _motionService, _cameraService, out remarks);

            if (references == null)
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
            var measureUnit = GetOffsetUnits(recipe, _nowDieShift.MeasureUnits);

            //获取所有选测Die信息,并且赋值diemark点的stage坐标
            var res = GetAllDiesAndSetXY(measureUnit, recipe.WaferMapInfo.WaferMapCameraKey, recipe.WaferMapInfo.WaferMapLensKey);

            //测高并且补全选测Die的拍照高度
            SetDiesCameraHeight(measureUnit, _heightMeasureSensorService, _motionService);

            List<Position2D> marks;



            //GrabAndGetRes(refencePos, measureUnit, recipe.RecipeName, recipe.DieShift.IsYAxisReflection, _cameraService, _motionService, _caliperService, out unitResults, out marks);

            //异步获取Mark图像并且处理
            AsycnGrabAndGetRes(refencePos, measureUnit,_recipe.RecipeName,_nowDieShift.IsYAxisReflection);

            string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", recipe.RecipeName, "DieShift", timeStr);
            string csvName = "resultsCSV.csv";
            string markcsvName = "marks.json";
            string path = Path.Combine(imageSaveDir, csvName);
            string markpath = Path.Combine(imageSaveDir, markcsvName);
            //SynthesisService.ChangeLens(recipe.WaferMapInfo.WaferMapLensKey);
            //CsvHelper.ex<DieShiftResultInfo>(resultsForCSV, path);
            JsonSerializerHelper.SerializeToFile<Position2D>(allmarks, markpath);
            _nowDieShift.SetRunningMarksPath(markpath);
           
            GC.Collect();
            return true;
        }

        public bool Run(MeasureRecipe recipe,CancellationTokenSource cts)
        {
            if (recipe == null || _nowDieShift == null)
            {
                LogService.Instance.Error("DieShiftService:Run:recipe or DieShift is null", "DieShiftService");
                return false;
            }
            newJobTime = DateTime.Now;
            timeStr = newJobTime.ToString("yy_MM_dd_HH_mm_ss");
            string savePath = Path.Combine(_recipe.RecipeRunningDirPath,"Job", recipe.RecipeName, "DieShift", timeStr);

            //深拷贝量测Die
            var measureDies = new List<DieInfo>();

            foreach(var die in _nowDieShift.MeasureDies)
            {
                measureDies.Add( die.DeepCopyBySerialization() );
            }
            if(measureDies.Count < 0)
            {
                return true;
            }
            //查找是否有全局坐标系
            var activeDies = measureDies.Where(die => die.DieShiftArgs.IsEnable).ToList();
            var waferCoordinateDies = activeDies.Where(die => die.DieShiftArgs.Coordinates?.CoordinatesType == CoordinatesType.WaferCoordinates).ToList();
            foreach(var waferCoordinateDie in waferCoordinateDies)
            {
                List<ReferencePoint> points = new List<ReferencePoint>();
                points.Add(waferCoordinateDie.DieShiftArgs.Coordinates.ReferencePoint1);
                points.Add(waferCoordinateDie.DieShiftArgs.Coordinates.ReferencePoint2);
                List<Position2D> stagePos =new List<Position2D>();
                foreach(var point in points)
                {
                    var unit = point.UnitInfo;
            
                    //识别两个Mark取中点
                    MoveMarkGetHeight(point.Mark1, point.UnitInfo);
                    MoveMarkGetHeight(point.Mark2, point.UnitInfo);
                    string unitSaveName1 = $"{point.Mark1.Name}";
                    string unitSaveName2 = $"{point.Mark2.Name}";

                    var markPos1 = new Position2D();
                    MoveAndGrab(point.Mark1, Path.Combine(savePath, "Reference", unitSaveName1),_motionService,_cameraService, out markPos1);

                    var markPos2 = new Position2D();
                    MoveAndGrab(point.Mark2, Path.Combine(savePath, "Reference", unitSaveName2), _motionService, _cameraService, out markPos2);
                    if(point.ReferencePointType == ReferencePointType.ReferenceByDie)
                    {
                        var pos = new Position2D((markPos1.X+ markPos2.X)/2, (markPos1.Y + markPos2.Y) / 2);
                        stagePos.Add(pos);
                    }
                    else
                    {
                        stagePos.Add(markPos1);
                    }

                }
                waferCoordinateDie.DieShiftArgs.ReferencePoints = stagePos;
            }
            //深拷贝所有的量测Unit和Die，并且把坐标系赋值给
            var measureUnit = GetOffsetUnitsSetDies(recipe, _nowDieShift.MeasureUnits);
            foreach(var unit in measureUnit)
            {
                foreach(var die in unit.DieInfos)
                {
                    foreach(var measureDie in measureDies)
                    {
                        if(cts.IsCancellationRequested)
                        {
                            return false;
                        }
                        if(die.Index == measureDie.Index)
                        {
                            var copyDie = measureDie.DeepCopyBySerialization();
                            copyDie.DieShiftArgs.XBase = die.DieShiftArgs.XBase;
                            copyDie.DieShiftArgs.YBase = die.DieShiftArgs.YBase;
                            copyDie.DieShiftArgs.RBase = die.DieShiftArgs.RBase;
                            copyDie.DieShiftArgs.DistanceBase = die.DieShiftArgs.DistanceBase;
                            die.DieShiftArgs = copyDie.DieShiftArgs;
                        }
                    }
                }
            }
      
           

            // 给所有mark测高
            HeightMeasureAllMarks(measureUnit);

            //采集所有die并且获取结果
            MeasureAllDies(measureUnit,savePath);
            string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", recipe.RecipeName, "DieShift", timeStr);
            string csvName = "resultsCSV.csv";
            string path = Path.Combine(imageSaveDir, csvName);
            AOI.Service.VisionService.CsvHelper.ExportToCsv<DieShiftResultInfo>(_results, path);
            GC.Collect();
            return true;
        }

        
        private void MoveMarkGetHeight(MarkPosition mark, UnitInfo unit = null)
        {
            if(mark.IsActive == false)
            {
                return;
            }
            var offsetHeightMeasure = _recipe.HeightMeasureInfo.GetHeightMeasureOffsetInfo(mark.CameraKey, mark.LensKey);
            var waferOffset = _recipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            Position3D heightMeasurePos = new Position3D();
            if (unit == null)
            {
                //绝对坐标
                heightMeasurePos = mark.SetOffsetValue3D(offsetHeightMeasure.Offset);
                heightMeasurePos.X = heightMeasurePos.X + waferOffset.X;
                heightMeasurePos.Y = heightMeasurePos.Y + waferOffset.Y;
                heightMeasurePos.Z = mark.Z;
                //获取测高位置

            }
            else
            {
                //相对坐标
                var unitStagePos = unit.StagePosition;
                var markStagePos = new Position3D();
                markStagePos.X = unitStagePos.X - mark.X;
                markStagePos.Y = unitStagePos.Y - mark.Y;
                markStagePos.Z = mark.Z;
                heightMeasurePos = markStagePos.SetOffsetValue3D(offsetHeightMeasure.Offset);
            }
            if (SynthesisService.HeightMeasure(heightMeasurePos, _motionService, _heightMeasureSensorService, out double heightValue, mark.HeightMeasurePos.X, mark.HeightMeasurePos.Y))
            {
                double detHeight = heightValue - offsetHeightMeasure.BaseValue;
                mark.Z = mark.Z - detHeight / 1000;
            }
            else
            {
                LogError($"{heightMeasurePos.toString()}测高失败！");
            }
        }

        private bool HeightMeasureAllMarks(List<UnitInfo> measureUnits)
        { 
            List<MarkPosition> allMarks = new List<MarkPosition>();
           
            foreach(var unit in measureUnits)
            {
                Dictionary<string, CoordinatesInfo> unitCoordsDic = new Dictionary<string, CoordinatesInfo>();
                //先给Unit全局坐标系参考点测高
                var unitCoords = unit.DieInfos.Where(die => die.DieShiftArgs.Coordinates.CoordinatesType == CoordinatesType.UnitCoordinates).Select(p => p.DieShiftArgs.Coordinates).ToList();
                if(unitCoords != null && unitCoords?.Count>0)
                {
                    foreach (var coord in unitCoords)
                    {
                        if (unitCoordsDic.ContainsKey(coord.Name))
                            continue;
                        unitCoordsDic.Add(coord.Name, coord);
                        List<MarkPosition> coordMarks = new();
                        coordMarks.Add(coord.ReferencePoint1.Mark1);
                        if(coord.ReferencePoint1.ReferencePointType == ReferencePointType.ReferenceByDie)
                        {
                            coordMarks.Add(coord.ReferencePoint1.Mark2);
                        }
                        coordMarks.Add(coord.ReferencePoint2.Mark1);
                        if (coord.ReferencePoint2.ReferencePointType == ReferencePointType.ReferenceByDie)
                        {
                            coordMarks.Add(coord.ReferencePoint2.Mark2);
                        }
                        foreach (var mark in coordMarks)
                        {
                            MoveMarkGetHeight(mark, unit);
                        }
                    }
                   
                }
                
                foreach (var die in unit.DieInfos)
                {

                    if(!die.DieShiftArgs.IsEnable)
                    {
                        continue;
                    }
                    var coordName = die.DieShiftArgs.Coordinates.Name;
                    if(unitCoordsDic.ContainsKey(coordName))
                    {
                        die.DieShiftArgs.Coordinates = unitCoordsDic[coordName];
                    }
                    List<MarkPosition> dieAllMarks = new List<MarkPosition>();
                    dieAllMarks.Add(die.DieShiftArgs.DieMark1);
                    dieAllMarks.Add(die.DieShiftArgs.DieMark2);
                    foreach (var mark in dieAllMarks)
                    {
                        MoveMarkGetHeight(mark, unit);
                    }
                }
            }




            return true;
        }

        //
        private bool GetReferencePoints(CoordinatesInfo Coordinates,string savePath, UnitInfo unit,out List<Position2D> points)
        {
         
            points = new List<Position2D>();
            if (Coordinates.IsGrab == true && Coordinates.ReferencePoints.Count == 2)
            {
                points = Coordinates.ReferencePoints;
                return true;
            }
            List<ReferencePoint> referencePoints = new List<ReferencePoint>();
            referencePoints.Add(Coordinates.ReferencePoint1);
            referencePoints.Add(Coordinates.ReferencePoint2);
            foreach(var point in referencePoints)
            {
                string unitSaveName1 = $"{point.Mark1.Name}";
               
               
                var markPos1 = new Position2D();
                var markPos2 = new Position2D();
                var mark1StagePos = point.Mark1.DeepCopyBySerialization();
                //相对坐标
                var unitStagePos = unit.StagePosition;

                mark1StagePos.X = unitStagePos.X - point.Mark1.X;
                mark1StagePos.Y = unitStagePos.Y - point.Mark1.Y;
                mark1StagePos.Z = point.Mark1.Z;
            
                bool res = MoveAndGrab(mark1StagePos, Path.Combine(savePath, "Reference", unitSaveName1), _motionService, _cameraService, out markPos1);
                if (point.Mark2 != null)
                {
                    string unitSaveName2 = $"{point.Mark2.Name}";
                   
                    MoveAndGrab(point.Mark2, Path.Combine(savePath, "Reference", unitSaveName2), _motionService, _cameraService, out markPos2);
                }


                if (point.ReferencePointType == ReferencePointType.ReferenceByDie)
                {
                    //识别两个mark取中点
                    var pos = new Position2D((markPos1.X + markPos2.X) / 2, (markPos1.Y + markPos2.Y) / 2);
                    points.Add(pos);

                }
                else
                {
                    points.Add(markPos1);
                }
            }

            Coordinates.IsGrab = true;
            Coordinates.ReferencePoints = points;


            return true;
        }

        
        //同步量测所有的Die
        private bool MeasureAllDies(List<UnitInfo> measureUnits,string savePath)
        {
            foreach (var unit in measureUnits)
            {
                foreach(var die in unit.DieInfos)
                {
                    if (!die.DieShiftArgs.IsEnable)
                    {
                        continue;
                    }
                    List<Position2D> refPoints = new List<Position2D>();
                    List<Position2D> diePoints = new List<Position2D>();
                    if (die.DieShiftArgs.Coordinates.CoordinatesType == CoordinatesType.UnitCoordinates)
                    {
                        //先测基准点
                        if (GetReferencePoints(die.DieShiftArgs.Coordinates, savePath, unit,out refPoints))
                        {

                        }
                        else
                        {
                            //todo 异常处理
                        }
                    }
                    else
                    {
                        //前面已经测过了直接获取
                        refPoints = die.DieShiftArgs.ReferencePoints;
                    }    

              
                    if(die.DieShiftArgs.DieMark1 != null)
                    {
                        var markPos1 = new Position2D();
                        var mark1Stage = die.DieShiftArgs.DieMark1.DeepCopyBySerialization();
                        mark1Stage.X = unit.StagePosition.X - die.DieShiftArgs.DieMark1.X;
                        mark1Stage.Y = unit.StagePosition.Y - die.DieShiftArgs.DieMark1.Y;
                        mark1Stage.Z = die.DieShiftArgs.DieMark1.Z;
                
                        MoveAndGrab(mark1Stage, Path.Combine(savePath, "Measure", $"{unit}_{die.Index}_{die.DieShiftArgs.DieMark1.Name}"), _motionService, _cameraService, out markPos1);
                        diePoints.Add(markPos1);
                    }

                    if(die.DieShiftArgs.DieMark2 != null)
                    {
                        var markPos2 = new Position2D();
                        var mark2Stage = die.DieShiftArgs.DieMark2.DeepCopyBySerialization();
                        mark2Stage.X = unit.StagePosition.X - die.DieShiftArgs.DieMark2.X;
                        mark2Stage.Y = unit.StagePosition.Y - die.DieShiftArgs.DieMark2.Y;
                        mark2Stage.Z = die.DieShiftArgs.DieMark2.Z;
                        MoveAndGrab(mark2Stage, Path.Combine(savePath, "Measure", $"{unit}_{die.Index}_{die.DieShiftArgs.DieMark2.Name}"), _motionService, _cameraService, out markPos2);
                        diePoints.Add(markPos2);
                    }

                    //得到这个Die的结果
                    var result = new TransformResult();
                    if(CalculateDieShift(refPoints, diePoints, die.DieShiftArgs,out result))
                    {
                        
                        var res =GetDieShiftResult(result,unit,die);
                        _results.Add(res);
                    }
                }
            }

            return true;
        }

        private List<DieShiftResultInfo> _results=new List<DieShiftResultInfo>();
        private bool CalculateDieShift(List<Position2D> refPoints, List<Position2D> diePonits, DieShiftArgs args,out TransformResult result)
        {
            result = new TransformResult();
            switch (args.FuncName)
            {
                case DieShiftFunc.Distance:
                    if(refPoints.Count == 0 && diePonits.Count == 0)
                    {
                        LogError("Disrance计算没有有效的数据！");
                        return false;
                    }
                    DieShiftCalculate.CalculateDistance(refPoints.FirstOrDefault(), diePonits.FirstOrDefault(), out result);
                    //得到偏移量
                    break;
                case DieShiftFunc.Angle:
                    //得到旋转角度
                    break;
                case DieShiftFunc.CenterOffset:
                    
                    break;
                case DieShiftFunc.CenterOffsetAngle:

                    break;
                case DieShiftFunc.DeltaXYAngleRef:
                    List<Model.Point> basePoints = new List<Point>();
                    basePoints.Add(new Point(refPoints[0].X, refPoints[0].Y));
                    basePoints.Add(new Point(refPoints[1].X, refPoints[1].Y));
                    List<Model.Point> targetPoints = new List<Point>();
                    targetPoints.Add(new Point(diePonits[0].X, diePonits[0].Y));
                    targetPoints.Add(new Point(diePonits[1].X, diePonits[1].Y));
                    result = DieShiftCalculate.CalculateLineInNewCoordinate(basePoints, targetPoints);
                    break;
                case DieShiftFunc.StandardLCS:
                    result = DieShiftCalculate.CalculateStandardLCS(refPoints[0], refPoints[1], diePonits[0], diePonits[1], args.ReferenceAngle);
                    break;
                default:
                    break;
            }

            return true;
        }
        private void LogError(string message)
        {
            LogService.Instance.Error(message, "DieShiftService");
        }
        private void LogInfo(string message)
        {
            LogService.Instance.Info(message, "DieShiftService");
        }
        public void Cancel()
        {
            if(_grabCTS != null)
                _grabCTS.Cancel();
            if(_processCTS != null)
                _processCTS.Cancel();
        }



        //设置偏移量
        private List<UnitInfo> GetOffsetUnitsSetDies(MeasureRecipe recipe, List<UnitInfo> units)
        {
            List<UnitInfo> newUnits = new List<UnitInfo>();
            Position2D offset = recipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            foreach (var unit in units)
            {
                if (unit == null)
                {
                    continue;
                }
                UnitInfo newUnit = unit.DeepCopyBySerialization();
                newUnit.StagePosition.X = unit.StagePosition.X + offset.X;
                newUnit.StagePosition.Y = unit.StagePosition.Y + offset.Y;
                List<DieInfo> dies = new List<DieInfo>();

                foreach (var die in recipe.DieShift.MeasureDies)
                {
                    var newDie = die.DeepCopyBySerialization();
                    dies.Add(newDie);
                }
                newUnit.DieInfos = dies;
                newUnits.Add(newUnit);
            }

            return newUnits;
        }

        //设置偏移量
        private List<UnitInfo> GetOffsetUnits(MeasureRecipe recipe, List<UnitInfo> units)
        {
            List<UnitInfo> newUnits = new List<UnitInfo>();
            Position2D offset = recipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            foreach (var unit in units)
            {
                if (unit == null)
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
  
            foreach (var unit in units)
            {
                if (unit == null)
                {
                    continue;
                }
                UnitInfo newUnit = unit.DeepCopyBySerialization();

                newUnits.Add(newUnit);
            }

            return newUnits;
        }

        private List<DieResult> SetUnitPos(List<UnitInfo> units, Position2D offset, string recipeName, IHeightMeasureSensorService heightMeasure, IMotionService motionService, ICameraService cameraService, out List<Position2D> marks)
        {
            marks = new List<Position2D>();
            var dieResults = new List<DieResult>();

            foreach (var unit in units)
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

            if (_nowDieShift.IsHeightMeasure)
            {
                foreach (var unit in units)
                {
                    HeightMeasureAndSetZ(unit.LeftTopPosition, motionService, heightMeasure);
                    HeightMeasureAndSetZ(unit.LeftBottomPosition, motionService, heightMeasure);
                    HeightMeasureAndSetZ(unit.RightBottomPosition, motionService, heightMeasure);
                    HeightMeasureAndSetZ(unit.RightTopPosition, motionService, heightMeasure);
                    // unitInfo.RightBottomPosition.Z = heightResult.FirstOrDefault() - heightOffset.;
                }
            }

            string cameraKey = string.Empty;
            string lensKey = string.Empty;

            foreach (var unit in units)
            {
                var dieCenter = new Point();
                //设置对应镜头
                if (cameraKey == string.Empty || lensKey == string.Empty)
                {
                    if (_nowDieShift.ReferenceMarkType == MarkType.LeftTopTwoCorner)
                    {
                        cameraKey = unit.LeftTopPosition.CameraKey;
                        lensKey = unit.LeftTopPosition.LensKey;
                    }
                    else if (_nowDieShift.ReferenceMarkType == MarkType.RightTopTwoCorner)
                    {
                        cameraKey = unit.RightTopPosition.CameraKey;
                        lensKey = unit.RightTopPosition.LensKey;
                    }

                    SynthesisService.ChangeLens(cameraKey, lensKey);
                }

                //需要补全图像保存位置
                string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", recipeName, "DieShift", timeStr, "Reference");
                if (!Directory.Exists(imageSaveDir))
                {
                    Directory.CreateDirectory(imageSaveDir);
                }
                int dieId = 0;
                if (unit.DieInfos.Count == 0)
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
                dieResult.MarkType = _nowDieShift.ReferenceMarkType;
                if (_nowDieShift.ReferenceMarkType == MarkType.LeftTopTwoCorner)
                {
                    var leftTop = new Position2D();
                    var rightBottom = new Position2D();
                    MoveAndGrab(unit.LeftTopPosition, savePath, motionService, cameraService, out leftTop);
               
                    MoveAndGrab(unit.RightBottomPosition, savePath, motionService, cameraService, out rightBottom);
           
                    marks.Add(leftTop);
                    marks.Add(rightBottom);
                    dieResult.LeftTopPos = leftTop;
                    dieResult.RightBottomPos = rightBottom;
                }
                else if (_nowDieShift.ReferenceMarkType == MarkType.RightTopTwoCorner)
                {
                    var rightTop = new Position2D();
                    var leftBottom = new Position2D();
                    MoveAndGrab(unit.RightTopPosition, savePath, motionService, cameraService, out rightTop);
                
                    MoveAndGrab(unit.LeftBottomPosition, savePath, motionService, cameraService, out leftBottom);
               
                    marks.Add(rightTop);
                    marks.Add(leftBottom);
                    dieResult.RightTopPos = rightTop;
                    dieResult.LeftBottomPos = leftBottom;
                }
                dieResults.Add(dieResult);
         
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
                if (heightResult.effectivePercentage == 0)
                {
                    //Mark测高失败，设置默认值
                    LogService.Instance.Error($"heightMeasure:errer set default value:{mark.Z - heightMeasureOffset.Z + heightMeasureOffset.Z}", "DieShift");
                    return false;
                }
                else
                {
                    double heightValue1 = heightResult.measureValue;

                    if (Math.Abs(heighBaseValue - heightValue1) > 100)
                    {
                        LogService.Instance.Error($"heightMeasure:errer set default value:{heightValue1}", "DieShift");
                        return false;
                    }
                }


                double heightValue = heightResult.measureValue;
                LogService.Instance.Info($"heightMeasure:{mark.Name},{heightPos.X},{heightPos.Y},{heightPos.Z}：{heightValue}", "DieShift");

                mark.Z = mark.Z + (heighBaseValue - heightValue) / 1000;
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
        public bool MoveAndGrab(MarkPosition mark, string savePath, IMotionService motionService, ICameraService cameraService, out Position2D stagePos)
        {
            stagePos = new Position2D();
            if (!mark.IsActive)
            {
                return true;
            }

            string saveNamePos = $"_stageX_{mark.X.ToString("0.0000")}_stageY_{mark.Y.ToString("0.0000")}_stageZ_{mark.Z.ToString("0.0000")}.bmp";
            savePath = savePath + saveNamePos;
            var dir = Path.GetDirectoryName(savePath);
            if(!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string cameraKey = mark.CameraKey;
            string lensKey = mark.LensKey;
            bool res = SynthesisService.ChangeLens(cameraKey, lensKey);
            if (!res)
            {
                LogError("ChangeLens error!");
                return false;
            }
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
            var caliperPos = HalconService.GetMarkeLocal(h_image, caliper);
            h_image.Dispose();
            LogService.Instance.Info($"caliper result:{caliperPos.x},{caliperPos.y}", "DieShift");
            if (caliperPos.x.Equals(double.NaN) || caliperPos.Equals(double.NaN))
            {
                stagePos = new Position2D(-999, -999);
                return false;
            }

            var imagePos = new Position2D(caliperPos.x, caliperPos.y);
            stagePos = OpenCVAlgService.GetTemplatePosOfStage(imagePos, mark, (int)CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X, scale.Y));
            return true;
        }

        //获取所有Die,并且把Die的mark点坐标替换为目标相机镜头坐标系
        private bool GetAllDiesAndSetXY(List<UnitInfo> measureUnits, string waferCamera, string waferLens)
        {
            //深拷贝die的信息
            List<DieInfo> dies = new List<DieInfo>();
            foreach (var d in _nowDieShift.MeasureDies)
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
                    if (_nowDieShift.MeasureMarkType == MarkType.LeftTopTwoCorner)
                    {
                        dieCameraKey = newDie.LeftTopPosition.CameraKey;
                        dieLenskey = newDie.LeftTopPosition.LensKey;
                    }
                    else if (_nowDieShift.MeasureMarkType == MarkType.RightTopTwoCorner)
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
            if (!mark.IsActive)
            {
                return;
            }
            mark.X = unitstagePos.X - mark.X;
            mark.Y = unitstagePos.Y - mark.Y;
        }

        //测高获取拍照Z轴坐标
        private bool SetDiesCameraHeight(List<UnitInfo> measureDies, IHeightMeasureSensorService heightMeasure, IMotionService motionService)
        {
            foreach (var unit in measureDies)
            {
               
                if (_nowDieShift.IsHeightMeasure)
                {
                    foreach (var die in unit.DieInfos)
                    {
                       
                        HeightMeasureAndSetZ(die.LeftTopPosition, motionService, heightMeasure);
                        HeightMeasureAndSetZ(die.RightBottomPosition, motionService, heightMeasure);
                        HeightMeasureAndSetZ(die.LeftBottomPosition, motionService, heightMeasure);
                        HeightMeasureAndSetZ(die.RightTopPosition, motionService, heightMeasure);
                    }

                }
                else
                {
                    foreach (var die in unit.DieInfos)
                    {

                    }
                }

            }
            return true;
        }


        private bool AsyncHeightMeasureAndSetZ(List<UnitInfo> measureDies, IMotionService motionService, IHeightMeasureSensorService heightMeasure)
        {

            foreach (var unit in measureDies)
            {

               

            }

            return true;
        }
        private List<Position3D> GetHeightMeasurePos(List<UnitInfo> measureUnits)
        {
            var res = new List<Position3D>();
            int lastUnitRow = 0;
            foreach (var unit in measureUnits)
            {
               
                if(unit.Row == lastUnitRow)
                {
                    int lastDieIndex = 0;
                    foreach (var die in unit.DieInfos)
                    {
                        lastDieIndex = die.Index;
                    }
                }
                else
                {

                }
       

            }
            return res;
        }

        private List<Position3D> GetInterpolationPositions()
        { 
            var res = new List<Position3D>();

            return res; 
        }
        //线程安全队列存储采集的图片
        BlockingCollection<MarkImageInfo> _dieMarkImages = new BlockingCollection<MarkImageInfo>();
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
        private bool GrabAndGetRes(List<Position2D> referenceDies, List<UnitInfo> measureDies, string recipeName, bool yAxisReflection, ICameraService cameraService, IMotionService motionService, out List<MeasureUnitResult> res, out List<Position2D> marks)
        {
            res = new List<MeasureUnitResult>();
            marks = new List<Position2D>();

            //获取参考点以建立坐标系
            var basePoss = new List<Point>();
            foreach (var pos in referenceDies)
            {
                basePoss.Add(new Point(pos.X, pos.Y));
            }
            if (basePoss.Count != 2)
            {
                marks = new List<Position2D>();

                return false;
            }

            //设定拍照存图路径
            string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", recipeName, "DieShift", timeStr, "Measure");
            if (!Directory.Exists(imageSaveDir))
            {
                Directory.CreateDirectory(imageSaveDir);
            }
            foreach (var unit in measureDies)
            {
                List<MeasureDieResult> measureDieResults = new List<MeasureDieResult>();
                foreach (var die in unit.DieInfos)
                {
      
                    MeasureDieResult dieResult = new MeasureDieResult();
                    dieResult.ID = die.Index;

                    string unitSaveName = $"unitRow_{unit.Row}_unitCol_{unit.Column}_dieID_{die.Index}";
                    string imageSavePath = Path.Combine(imageSaveDir, unitSaveName);
                    ;
                    var leftTopStgaePos = new Position2D();
                    bool leftTopRes = MoveAndGrab(die.LeftTopPosition, imageSavePath, motionService, cameraService, out leftTopStgaePos);

                    var leftBottomStgaePos = new Position2D();
                    bool leftBottomRes = MoveAndGrab(die.LeftBottomPosition, imageSavePath, motionService, cameraService, out leftBottomStgaePos);

                    var rightTopStgaePos = new Position2D();
                    bool rightTopRes = MoveAndGrab(die.RightTopPosition, imageSavePath, motionService, cameraService, out rightTopStgaePos);

                    var rightBottomStgaePos = new Position2D();
                    bool rightBottomRes = MoveAndGrab(die.RightBottomPosition, imageSavePath, motionService, cameraService, out rightBottomStgaePos);

                    List<Point> measurePoints = new List<Point>();
                    TransformResult dieShiftResult = new TransformResult();
    
                    if (_nowDieShift.MeasureMarkType == MarkType.LeftTopTwoCorner)
                    {
                        measurePoints.Add(new Point(leftTopStgaePos.X, leftTopStgaePos.Y));
                        measurePoints.Add(new Point(rightBottomStgaePos.X, rightBottomStgaePos.Y));
                        marks.Add(leftTopStgaePos);
                        marks.Add(rightBottomStgaePos);

                        dieShiftResult = DieShiftCalculate.CalculateLineInNewCoordinate(basePoss, measurePoints, yAxisReflection);
                    }
          
                    else if (_nowDieShift.MeasureMarkType == MarkType.RightTopTwoCorner)
                    {
                        measurePoints.Add(new Point(rightTopStgaePos.X, rightTopStgaePos.Y));
                        measurePoints.Add(new Point(leftBottomStgaePos.X, leftBottomStgaePos.Y));
                        marks.Add(rightTopStgaePos);
                        marks.Add(leftBottomStgaePos);
                        dieShiftResult = DieShiftCalculate.CalculateLineInNewCoordinate(basePoss, measurePoints, yAxisReflection);
                    }
                    else if (_nowDieShift.MeasureMarkType == MarkType.FourCorner)
                    {
                        //四角暂时没有更新

                        //dieShiftResult = HalconService.CalculateLineInNewCoordinate(basePoss, measurePoints);
                    }
                    else if (_nowDieShift.MeasureMarkType == MarkType.Custom)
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

        //处理线程已经获取的图片数量
        private int _getImageCount = 0;
        //根据mark总数应有的图片数量
        private int _imageCount = 0;

        private ConcurrentDictionary<int, MarkPositionInfo> _marksDict;
        /// <summary>
        /// 异步抓取量测mark并且计算结果
        /// </summary>
        /// <param name="referenceDies">参考Die的值</param>
        /// <param name="measureDies">量测Unit数组</param>
        /// <param name="recipeName">recipe Name 用于保存图片的路径</param>
        /// <param name="yAxisReflection">计算Die的真实位置是否启用Y轴翻转</param>
        /// <param name="cameraService"></param>
        /// <param name="motionService"></param>
        /// <param name="caliperService"></param>
        /// <param name="res"></param>
        /// <param name="marks"></param>
        /// <returns></returns>
        private bool AsycnGrabAndGetRes(List<Position2D> referenceDies, List<UnitInfo> measureDies, string recipeName, bool yAxisReflection)
        {
            _getImageCount = 0;
            _imageCount = 0;
        
            //获取参考点以建立坐标系
            var basePoss = new List<Point>();
            foreach (var pos in referenceDies)
            {
                basePoss.Add(new Point(pos.X, pos.Y));
            }
            if (basePoss.Count != 2)
            {
                return false;
            }

            //设定拍照存图路径
            string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", recipeName, "DieShift", timeStr, "Measure");
            if (!Directory.Exists(imageSaveDir))
            {
                Directory.CreateDirectory(imageSaveDir);
            }

             _marksDict = GetAllMarks(measureDies);
            if(_marksDict.Count == 0)
            {
                return false;
            }
            _imageCount = _marksDict.Count;
            MarkPositionInfo firstMarkInfo = null;
            var isSucceed = _marksDict.TryGetValue(0, out firstMarkInfo);
            if(!isSucceed)
            {
                LogService.Instance.Error("MarkPositionInfo 字典获取值失败！", "DieShiftService");
                return false;
            }
            //开启硬触发IO抓图
            StartIOGrab(firstMarkInfo.Mark.CameraKey);

            _processCTS = new CancellationTokenSource();
            //尝试获取结果并且取图,消费者
            var processTask = Task.Run(() =>
            {
                //循环等待图片获取,IsCancellationRequested 此令牌是否已请求取消
                while (_processCTS.Token.IsCancellationRequested == false)
                {
                    MarkImageInfo imgInfo;
                    if (_getImageCount >= _imageCount)
                    {
                        //所有图片都获取完毕，正常退出循环
                        break;
                    }
                    try
                    {
                        if (_dieMarkImages.TryTake(out imgInfo, -1, _processCTS.Token))
                        {
                            if (imgInfo != null)
                            {
                                MarkPositionInfo markInfo = null;
                                MarkPosition mark = null;
                                try
                                {
                                    //用图片的序号获取对应序号的Mark信息
                                    var isSucceed = _marksDict.TryGetValue(imgInfo.Index, out markInfo);
                                    if (!isSucceed || markInfo == null)
                                    {
                                        LogService.Instance.Error("获取对应图片的Mark信息异常！", "DieShiftService");
                                        CancelRunningTask();
                                    }
                                    mark = markInfo.Mark;
                                }
                                catch (Exception e)
                                {
                                    LogService.Instance.Error("获取对应图片的Mark信息异常！", "DieShiftService");
                                    CancelRunningTask();
                                }
                                if (mark == null || markInfo == null)
                                {
                                    LogService.Instance.Error("Mark为NULL！", "DieShiftService");
                                    CancelRunningTask();
                                }

                                //写入保存路径并且保存图片
                                string unitSaveName = $"unitRow_{markInfo.Unit.Row}_unitCol_{markInfo.Unit.Column}_dieID_{markInfo.Die.Index}";
                                string imageSavePath = Path.Combine(imageSaveDir, unitSaveName);
                                string saveNamePos = $"_stageX_{mark.X.ToString("0.0000")}_stageY_{mark.Y.ToString("0.0000")}_stageZ_{mark.Z.ToString("0.0000")}.bmp";
                                string savePath = imageSavePath + saveNamePos;
                                imgInfo.Image.ToBitmap().Save(savePath, ImageFormat.Bmp);

                                //识别mark位置并且转为机械坐标
                                var markStgaePos = new Position2D();
                                if (!GetImageMarkStagePos(mark, imgInfo.Image, markStgaePos))
                                {
                                    //识别Die位置失败，暂时不退出
                                    LogService.Instance.Error("识别Die位置失败", "DieShiftService");
                                    continue;
                                }
                                //写入结果到字典中
                                markInfo.IsProcessed = true;
                                markInfo.MarkStagePos = markStgaePos;

                                //计算Die结果并且上报
                                ReportDieResult(markInfo, basePoss, yAxisReflection);

                            }
                            _getImageCount++;
                        }
                    }
                    catch (Exception ex1)
                    {

                    }
                }
            }, _processCTS.Token);

            _grabCTS = new CancellationTokenSource();
            //依次移动到Mark位置并且触发IO,生产者
            var grabTask = Task.Run(() => 
            {
                int count = _marksDict.Count;
                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        MarkPositionInfo markInfo = null;
                        MarkPosition mark = null;
                        var isSucceed = _marksDict.TryGetValue(0, out markInfo);
                        if (!isSucceed || markInfo == null)
                        {
                            LogService.Instance.Error("获取对应图片的Mark信息异常！", "DieShiftService");
                            CancelRunningTask();
                        }
                        mark = markInfo.Mark;
                        _motionService.AxesAbsMove3D(mark);
                        _motionService.IoControl!.SetCameraFixedTigger(true);
                    }
                    catch (Exception ex)
                    {
                        //移动失败
                        LogService.Instance.Error("轴运动失败！退出DieShift执行线程", "DieShiftService");
                        CancelRunningTask();
                    }
                }
                _dieMarkImages.CompleteAdding();
            },_grabCTS.Token);

            try
            {
                //等待20分钟
                bool result = processTask.Wait(1200000, _processCTS.Token);
            }
            catch (OperationCanceledException e)
            {
                
            }
            return true;
        }

        private void ReportDieResult(MarkPositionInfo markInfo, List<Point> basePoints,bool yAxisReflection)
        {
            List<Point> measurePoints = new List<Point>();
            MarkPositionInfo leftTopMarkInfo = null;
            MarkPositionInfo rightBottomMarkInfo = null;
            MarkPositionInfo rightTopMarkInfo = null;
            MarkPositionInfo leftBottomMarkInfo = null;
            DieShiftResultInfo dieShiftResultInfo = new DieShiftResultInfo();
            //检测该Die其他Mark是否计算完毕
            if (_nowDieShift.MeasureMarkType == MarkType.LeftTopTwoCorner)
            {
                var dieInfo = markInfo.Die;
                int leftTopMarkIndex = dieInfo.LeftTopPosition.Index;
                int rightBottomMarkIndex = dieInfo.RightBottomPosition.Index;

                try 
                {
                    _marksDict.TryGetValue(leftTopMarkIndex, out leftTopMarkInfo);
                    _marksDict.TryGetValue(rightBottomMarkIndex, out rightBottomMarkInfo);
                }
                catch (Exception e)
                {
                    LogService.Instance.Error("获取Die的Mark信息异常！", "DieShiftService");
                    CancelRunningTask();
                }
                if(leftTopMarkInfo == null || rightBottomMarkInfo == null)
                {
                    LogService.Instance.Error("获取Die的Mark信息异常！", "DieShiftService");
                    CancelRunningTask();
                }
                else
                {
                    if (leftTopMarkInfo.IsProcessed && rightBottomMarkInfo.IsProcessed)
                    {
                        var leftTopStgaePos = leftTopMarkInfo.MarkStagePos;
                        var rightBottomStgaePos = rightBottomMarkInfo.MarkStagePos;
                        //计算该Die的坐标
                        measurePoints.Add(new Point(leftTopStgaePos.X, leftTopStgaePos.Y));
                        measurePoints.Add(new Point(rightBottomStgaePos.X, rightBottomStgaePos.Y));
                        var dieResult = DieShiftCalculate.CalculateLineInNewCoordinate(basePoints, measurePoints, yAxisReflection);
                        markInfo.Die.IsProcessedDieShift = true;
                        DieShiftResultInfo resultInfo = GetDieShiftResult(dieResult, markInfo, _nowDieShift.MeasureMarkType);
                        TriggerDieResultEvent(resultInfo);
                        ReportUnitResult(markInfo);
                    }
                }
            }
            else if(_nowDieShift.MeasureMarkType == MarkType.RightTopTwoCorner)
            {
                var dieInfo = markInfo.Die;
                int rightTopMarkIndex = dieInfo.RightTopPosition.Index;
                int leftBottomMarkIndex = dieInfo.LeftBottomPosition.Index;
                try
                {
                    _marksDict.TryGetValue(rightTopMarkIndex, out rightTopMarkInfo);
                    _marksDict.TryGetValue(leftBottomMarkIndex, out leftBottomMarkInfo);
                }
                catch (Exception e)
                {
                    LogService.Instance.Error("获取Die的Mark信息异常！", "DieShiftService");
                    CancelRunningTask();
                }
                if (rightTopMarkInfo == null || leftBottomMarkInfo == null)
                {
                    LogService.Instance.Error("获取Die的Mark信息异常！", "DieShiftService");
                    CancelRunningTask();
                }
                else
                {
                    if (rightTopMarkInfo.IsProcessed && leftBottomMarkInfo.IsProcessed)
                    {
                        var rightTopStgaePos = rightTopMarkInfo.MarkStagePos;
                        var leftBottomStgaePos = leftBottomMarkInfo.MarkStagePos;

                        measurePoints.Add(new Point(rightTopStgaePos.X, rightTopStgaePos.Y));
                        measurePoints.Add(new Point(leftBottomStgaePos.X, leftBottomStgaePos.Y));
                        //计算该Die的坐标
                        var dieResult = DieShiftCalculate.CalculateLineInNewCoordinate(basePoints, measurePoints, yAxisReflection);
                        markInfo.Die.IsProcessedDieShift = true;
                        DieShiftResultInfo resultInfo = GetDieShiftResult(dieResult, markInfo, _nowDieShift.MeasureMarkType);
                        TriggerDieResultEvent(resultInfo);
                        ReportUnitResult(markInfo);
                    }
                }
            }
            else if(_nowDieShift.MeasureMarkType == MarkType.FourCorner)
            {

            }
            
        }
        //新版将结果输出成可打印的数据
        private DieShiftResultInfo GetDieShiftResult(TransformResult result,UnitInfo unit,DieInfo die)
        {
            DieShiftResultInfo resultInfo = new DieShiftResultInfo();
            resultInfo.Time = DateTime.Now;
            resultInfo.Row = unit.Row;
            resultInfo.Col = unit.Column;
            resultInfo.DieNo = die.Index;
            resultInfo.Methods = die.DieShiftArgs.FuncName.ToString();
            resultInfo.MeasurePoint1 = die.DieShiftArgs.DieMark1.Name;
            resultInfo.MeasurePoint2 = die.DieShiftArgs.DieMark2.Name;

            resultInfo.ReferencePoint1 = die.DieShiftArgs.Coordinates.Name;
            //resultInfo.ReferencePoint2 = die.DieShiftArgs.DieMark2;
            resultInfo.DeltaXBase = die.DieShiftArgs.XBase;
            resultInfo.DeltaYBase = die.DieShiftArgs.YBase;
            resultInfo.DeltaRBase = die.DieShiftArgs.RBase;
            resultInfo.DeltaDistance = die.DieShiftArgs.DistanceBase;
            resultInfo.DeltaXRange = _nowDieShift.DeltaXRange;
            resultInfo.DeltaYRange = _nowDieShift.DeltaYRange;
            resultInfo.DeltaRRange = _nowDieShift.DeltaRRange;
            resultInfo.DeltaDistanceRange = _nowDieShift.DeltaDistanceRange;
            resultInfo.DeltaX = result.X;
            resultInfo.DeltaY = result.Y;
            resultInfo.DeltaR = result.Angle;
            resultInfo.DeltaDistance = result.Distance;
            resultInfo.XOffset = resultInfo.GetXOffset(false);
            resultInfo.YOffset = resultInfo.GetYOffset(false);
            resultInfo.ROffset = resultInfo.GetROffset(false);
            resultInfo.DistanceOffset = resultInfo.GetDistanceOffset(false);
            resultInfo.Result = resultInfo.GetResult();

            /*markInfo.Die.DieShiftOffsetValue.X = resultInfo.GetXOffset(false);*/
            /*markInfo.Die.DieShiftOffsetValue.Y = resultInfo.GetYOffset(false);*/
            /*markInfo.Die.DieShiftOffsetValue.R = resultInfo.GetROffset(false);*/
            /*markInfo.Die.DieShiftOffsetValue.Distance = resultInfo.GetDistanceOffset(false);*/
            return resultInfo;
        }
        //将结果输出成可打印的数据
        private DieShiftResultInfo GetDieShiftResult(TransformResult result, MarkPositionInfo markInfo,MarkType markType)
        {
            DieShiftResultInfo resultInfo = new DieShiftResultInfo();
            resultInfo.Time = DateTime.Now;
            resultInfo.Row = markInfo.Unit.Row;
            resultInfo.Col = markInfo.Unit.Column;
            resultInfo.DieNo = markInfo.Die.Index;
            resultInfo.Methods = _nowDieShift.MethodName;
            if(markType == MarkType.LeftTopTwoCorner)
            {
                resultInfo.MeasurePoint1 = markInfo.Die.LeftTopPosition.Name;
                resultInfo.MeasurePoint2 = markInfo.Die.RightBottomPosition.Name;
            }
            else if(markType == MarkType.RightTopTwoCorner)
            {
                resultInfo.MeasurePoint1 = markInfo.Die.RightTopPosition.Name;
                resultInfo.MeasurePoint2 = markInfo.Die.LeftBottomPosition.Name;
            }
            resultInfo.ReferencePoint1 = markInfo.Die.ReferenceMark1.Name;
            resultInfo.ReferencePoint2 = markInfo.Die.ReferenceMark2.Name;
            resultInfo.DeltaXBase = markInfo.Die.DieShiftBaseValue.X;
            resultInfo.DeltaYBase = markInfo.Die.DieShiftBaseValue.Y;
            resultInfo.DeltaRBase = markInfo.Die.DieShiftBaseValue.R;
            resultInfo.DeltaDistance = markInfo.Die.DieShiftBaseValue.Distance;
            resultInfo.DeltaXRange = _nowDieShift.DeltaXRange;
            resultInfo.DeltaYRange = _nowDieShift.DeltaYRange;
            resultInfo.DeltaRRange = _nowDieShift.DeltaRRange;
            resultInfo.DeltaDistanceRange = _nowDieShift.DeltaDistanceRange;
            resultInfo.DeltaX = result.X;
            resultInfo.DeltaY = result.Y;
            resultInfo.DeltaR = result.Angle;
            resultInfo.DeltaDistance = result.Distance;
            resultInfo.XOffset = resultInfo.GetXOffset(false);
            resultInfo.YOffset = resultInfo.GetYOffset(false);
            resultInfo.ROffset = resultInfo.GetROffset(false);
            resultInfo.DistanceOffset = resultInfo.GetDistanceOffset(false);
            resultInfo.Result = resultInfo.GetResult();

            markInfo.Die.DieShiftOffsetValue.X = resultInfo.GetXOffset(false);
            markInfo.Die.DieShiftOffsetValue.Y = resultInfo.GetYOffset(false);
            markInfo.Die.DieShiftOffsetValue.R = resultInfo.GetROffset(false);
            markInfo.Die.DieShiftOffsetValue.Distance = resultInfo.GetDistanceOffset(false);
            return resultInfo;
        }
        //得到一个Die的结果获取Unit整体均值偏移量
        private void ReportUnitResult(MarkPositionInfo markInfo)
        {
            var unitInfo = markInfo.Unit;
            double xOffset = 0;
            double yOffset = 0;
            double rOffset = 0;
            double distanceOffset = 0;
            if(unitInfo.DieInfos.Count == 0)
                return;
            foreach(var dieInfo in unitInfo.DieInfos)
            {
                if (!dieInfo.IsProcessedDieShift)
                {
                    //有Die未处理，直接返回
                    return;
                }
                else
                {
                    xOffset = xOffset + dieInfo.DieShiftOffsetValue.X;
                    yOffset = yOffset + dieInfo.DieShiftOffsetValue.Y;
                    rOffset = rOffset + dieInfo.DieShiftOffsetValue.R;
                    distanceOffset = distanceOffset + dieInfo.DieShiftOffsetValue.Distance;
                }
            }

            DieShiftUnitResultInfo dieShiftUnit = new DieShiftUnitResultInfo();
            dieShiftUnit.Row = markInfo.Unit.Row;
            dieShiftUnit.Column = markInfo.Unit.Column;
            dieShiftUnit.XOffset = xOffset / unitInfo.DieInfos.Count;
            dieShiftUnit.YOffset = yOffset / unitInfo.DieInfos.Count;
            dieShiftUnit.ROffset = rOffset / unitInfo.DieInfos.Count;
            dieShiftUnit.DistanceOffset = distanceOffset / unitInfo.DieInfos.Count;
            TriggerUnitResultEvent(dieShiftUnit);

        }
        public delegate void DieShiftDieResultEvent(DieShiftResultInfo resultInfo);
        // 声明事件
        public event DieShiftDieResultEvent DieResultEvent;
        public void TriggerDieResultEvent(DieShiftResultInfo resultInfo)
        {
            // 触发事件
            DieResultEvent?.Invoke(resultInfo);
        }
        public delegate void DieShiftUnitResultEvent(DieShiftUnitResultInfo resultInfo);
        // 声明事件
        public event DieShiftUnitResultEvent UnitResultEvent;
        public void TriggerUnitResultEvent(DieShiftUnitResultInfo resultInfo)
        {
            // 触发事件
            UnitResultEvent?.Invoke(resultInfo);
        }


       
        /// <summary>
        /// 通过采集的图片获取Mark的机械位置
        /// </summary>
        /// <param name="mark">对应的Mark</param>
        /// <param name="image">采集的图像</param>
        /// <param name="stagePos">输出的stage坐标</param>
        /// <returns></returns>
        private bool GetImageMarkStagePos(MarkPosition mark,FrameData image,Position2D stagePos)
        {
            CaliperInfo caliper = mark.CaliperInfo.GetCaliperInfo();
            HObject h_image = new HObject();
            h_image.Dispose();
            h_image = image.ToHImage();
            var caliperPos = HalconService.GetMarkeLocal(h_image, caliper);

            h_image.Dispose();
            LogService.Instance.Info($"caliper result:{caliperPos.x},{caliperPos.y}", "DieShift");
            if (caliperPos.x.Equals(double.NaN) || caliperPos.Equals(double.NaN))
            {
                stagePos = new Position2D(-999, -999);
                return false;
            }
            string cameraKey = mark.CameraKey;
            string lensKey = mark.LensKey;
            var scale = _cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey);
            var CameraSize = new Position2D(_cameraService.GetCamera(cameraKey).Config.Width, _cameraService.GetCamera(cameraKey).Config.Height);

            var imagePos = new Position2D(caliperPos.x, caliperPos.y);
            stagePos = OpenCVAlgService.GetTemplatePosOfStage(imagePos, mark, (int)CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X, scale.Y));
            return true;
        }

        public void CancelRunningTask()
        {
            if(_grabCTS != null)
                _grabCTS.Cancel();
            if(_processCTS != null)
                _processCTS.Cancel();
        }


        /// <summary>
        /// 获取所有的Mark，按照默认走点位排序
        /// </summary>
        /// <param name="measureDies">所有的量测Unit</param>
        /// <returns></returns>
        private ConcurrentDictionary<int,MarkPositionInfo> GetAllMarks(List<UnitInfo> measureDies)
        {
            var res = new ConcurrentDictionary<int, MarkPositionInfo>();
            int index = 0;
            foreach (var unit in measureDies)
            {
                foreach (var die in unit.DieInfos)
                {
                    if(die.LeftTopPosition.IsActive)
                    {
                        var markInfo = new MarkPositionInfo(index, unit, die, die.LeftTopPosition);
                        res.TryAdd(index, markInfo);
                        index++;
                    }

                    if (die.RightTopPosition.IsActive)
                    {
                        var markInfo = new MarkPositionInfo(index, unit, die, die.RightTopPosition);
                        res.TryAdd(index, markInfo);
                        index++;
                    }

                    if (die.LeftBottomPosition.IsActive)
                    {
                        var markInfo = new MarkPositionInfo(index, unit, die, die.LeftBottomPosition);
                        res.TryAdd(index, markInfo);
                        index++;
                    }

                    if (die.RightBottomPosition.IsActive)
                    {
                        var markInfo = new MarkPositionInfo(index, unit, die, die.RightBottomPosition);
                        res.TryAdd(index, markInfo);
                        index++;
                    }
                }
            }
            return res;
        }

        private void StartIOGrab(string cameraKey)
        {
            var camera = _cameraService.GetCamera(cameraKey);
            if (camera == null)
            {
                return;
            }
            camera.StartIOGrab();
            camera.IndexedFrameArrived -= Camera_IndexedFrameArrived;
            camera.IndexedFrameArrived += Camera_IndexedFrameArrived;
        }

        private void Camera_IndexedFrameArrived(object? sender, KeyValuePair<ulong, FrameData> e)
        {
            if(e.Key == null || e.Value == null)
            {
                LogService.Instance.Error($"Camera_IndexedFrameArrived:{e.Key},{e.Value} is NULL!", "DieShiftService");
                CancelRunningTask();
                return;
            }
            var key = e.Key;
            var image = e.Value;
            var markImageInfo  = new MarkImageInfo((int)key, image);

            _dieMarkImages.TryAdd(markImageInfo);
        }

        private void CloseIOGrab(string cameraKey)
        {
            var camera = _cameraService.GetCamera(cameraKey);
            if (camera == null)
            {
                return;
            }
            camera.StopGrabbing();
            camera.IndexedFrameArrived -= Camera_IndexedFrameArrived;

        }
    }
    /// <summary>
    /// 封装mark点及其unit，die信息的类
    /// </summary>
    public class MarkPositionInfo
    { 
        public int Index;
        public UnitInfo Unit { get; set; }
        public DieInfo Die { get; set; }
        public MarkPosition Mark {get;set;}

        public Position2D MarkStagePos = new Position2D(-999, -999);

        public bool IsProcessed = false;
        public MarkPositionInfo(int index, UnitInfo unit, DieInfo die, MarkPosition mark)
        {
            Index = index;
            Unit = unit;
            Die = die;
            Mark = mark;
            Mark.Index = index;
        }
    }

    public class MarkImageInfo
    {
        public int Index;
        public FrameData Image;

        public MarkImageInfo(int index, FrameData image)
        {
            Index = index;
            Image = image;
        }
    }



}
