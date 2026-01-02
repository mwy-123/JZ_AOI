using CommunityToolkit.Mvvm.ComponentModel;
using Dm.util;
using HalconDotNet;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Service.CaliperService;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;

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


        private MarkType _markType;
        public MarkType MarkType
        {
            get => _markType;
            set
            {
                if (value != _markType)
                {
                    _markType = value;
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

        private CaliperType _referenceMarkType;
        /// <summary>
        /// Unit的卡尺类型
        /// </summary>
        public CaliperType ReferenceMarkType
        {
            get => _referenceMarkType;
            set
            {
                SetProperty(ref _referenceMarkType, value);
            }
        }

        private CaliperType _measureMarkType;
        /// <summary>
        /// Die的卡尺类型
        /// </summary>
        public CaliperType MeasureMarkType
        {
            get => _measureMarkType;
            set
            {
                SetProperty(ref _measureMarkType, value);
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

     

        public string MeasureDiesSaveName { get; set; } = "MeasureDies";
        public string ReferenceUnitsSaveName { get; set; } = "ReferenceUnits";
        public DieShift()
        {
            Name = "DieShift";
            DisplayName = "Die Shift";
        }

 
        private DateTime newJobTime;
        private string timeStr = "";

        private void SetAllUnitOffset(Position2D offset)
        {
            foreach(UnitInfo unit in ReferenceUnits)
            {
                unit.StagePosition.X = unit.StagePosition.X - offset.X;
                unit.StagePosition.Y = unit.StagePosition.Y - offset.Y;
            }
            foreach (UnitInfo unit in MeasureUnits)
            {
                unit.StagePosition.X = unit.StagePosition.X - offset.X;
                unit.StagePosition.Y = unit.StagePosition.Y - offset.Y;
            }
        }
        public override bool Run(MeasureRecipe recipe)
        {
            SetAllUnitOffset(recipe.WaferOffsetAlignmentByMark.NowWaferOffset);
            newJobTime = DateTime.Now;
            timeStr = newJobTime.ToString("yy_MM_dd_HH_mm_ss");
            IMotionService motionService = NavContainer.NavService.Services.GetService<IMotionService>();
            IHeightMeasureSensorService heightMeasureService = NavContainer.NavService.Services.GetService<IHeightMeasureSensorService>();
            ICameraService cameraService = NavContainer.NavService.Services.GetService<ICameraService>();
            ICaliperService caliperService = NavContainer.NavService.Services.GetService<ICaliperService>();

            //补全基准点拍照得到值
            var references = SetUnitPos(ReferenceUnits,recipe.WaferOffsetAlignmentByMark.NowWaferOffset,caliperService,heightMeasureService,motionService,cameraService);
            if(references ==null)
            {
                return false;
            }
            List<Position2D> refencePos = new List<Position2D>();
            foreach (var reference in references)
            {
                var pos = new Position2D();

                pos = reference.GetCenterPos();
                refencePos.Add(pos);
            }


            string cameraKey = string.Empty;
            string lensKey = string.Empty;
            var allDies = GetAllDiesAndSetXY(MeasureUnits, cameraService);
            SetDiesCameraHeight(allDies, heightMeasureService, motionService);

            //预设镜头光源
            lensKey = allDies.FirstOrDefault().FirstOrDefault().LeftTopPosition.LensKey;
            ChangeLens(cameraKey,lensKey,cameraService);
            List<MeasureUnitResult> unitResults = new List<MeasureUnitResult>();
            GrabAndGetRes(refencePos,allDies, cameraService, motionService, caliperService,out unitResults);

            //todo 打印结果
            foreach(var unit in  unitResults)
            {

            }
            return true;
        }

        private List<DieResult> SetUnitPos(List<UnitInfo> units,Position2D offset, ICaliperService caliperService, IHeightMeasureSensorService heightMeasure, IMotionService motionService,ICameraService cameraService)
        {
            List<DieResult> dieResults = new List<DieResult>();
            List<UnitInfo> unitInfos = new List<UnitInfo>();
            //补全，获取高度差
            var heightMeasureOffset = MeasureRecipe.GetOffsetBetweenWhite10XHeightMeasure();
            double heighBaseValue = MeasureRecipe.HeightBaseValue;
            double heighMeasureZPos = MeasureRecipe.HeightMeasureZPos;

            foreach (var unit in units)
            {
                var unitInfo = new UnitInfo();
                unitInfo = unit.DeepCopyBySerialization();
                unitInfos.Add(unitInfo);

            }
            foreach (UnitInfo unit in unitInfos)
            {
                unit.StagePosition.X = unit.StagePosition.X - offset.X;
                unit.StagePosition.Y = unit.StagePosition.Y - offset.Y;
            }
            foreach (var unitInfo in unitInfos)
            {
                var heightPos = new Position3D(unitInfo.LeftTopPosition.X- heightMeasureOffset.X, unitInfo.LeftTopPosition.Y - heightMeasureOffset.Y, heighMeasureZPos);
                motionService.AxesAbsMove3D(heightPos);
                var heightResult = heightMeasure.StartOneAcquisition();
                if(heightResult == null)
                {
                    return null;
                }
                heightMeasure.StopAcquisition();
                double heightValue = heightResult.FirstOrDefault();
                unitInfo.LeftTopPosition.Z = heighMeasureZPos + (heighBaseValue-heightValue )/1000 + heightMeasureOffset.Z;

                heightPos = new Position3D(unitInfo.RightBottomPosition.X - heightMeasureOffset.X, unitInfo.RightBottomPosition.Y - heightMeasureOffset.Y, heighMeasureZPos);
                motionService.AxesAbsMove3D(heightPos);
                heightResult = heightMeasure.StartOneAcquisition();
                if (heightResult == null)
                {
                    return null;
                }
                heightMeasure.StopAcquisition();
                heightValue = heightResult.FirstOrDefault();
                unitInfo.RightBottomPosition.Z = heighMeasureZPos + (heighBaseValue- heightValue) / 1000 + heightMeasureOffset.Z;
                // unitInfo.RightBottomPosition.Z = heightResult.FirstOrDefault() - heightOffset.;
            }
            string cameraKey = string.Empty;
            string lensKey = string.Empty;
          
            foreach (var unit in unitInfos)
            {
                var dieCenter = new Point();
                if (cameraKey == string.Empty || lensKey == string.Empty)
                {
                    cameraKey = unit.LeftTopPosition.CameraKey;
                    lensKey = unit.LeftTopPosition.LensKey;
                    ChangeLens(cameraKey,lensKey,cameraService);

                }
              
                var scale = cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey);
                var CameraSize = new Position2D(cameraService.GetCamera(cameraKey).Config.Width, cameraService.GetCamera(cameraKey).Config.Height);

                motionService.AxesAbsMove3D(unit.LeftTopPosition);
                var leftImage = cameraService.GetImageByCameraKey(unit.LeftTopPosition.CameraKey);
                motionService.AxesAbsMove3D(unit.RightBottomPosition);
                var rightImage = cameraService.GetImageByCameraKey(unit.RightBottomPosition.CameraKey);
                //需要补全图像保存位置
                string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job","DieShift", timeStr, "Reference"); 
                int dieId = 0;
                if(unit.DieInfos.Count ==0)
                {
                    dieId = 0;
                }
                else
                {
                    dieId = 0;
                }
                
                string leftImageName = $"unitRow_{unit.Row}_unitCol_{unit.Column}_dieID_{dieId}_stageX_{unit.LeftTopPosition.X.ToString("0.0000")}_stageY_{unit.LeftTopPosition.Y.ToString("0.0000")}_stageY_{unit.LeftTopPosition.Z.ToString("0.0000")}.bmp";
                string rightImageName = $"unitRow_{unit.Row}_unitCol_{unit.Column}_dieID_{dieId}_stageX_{unit.RightBottomPosition.X.ToString("0.0000")}_stageY_{unit.RightBottomPosition.Y.ToString("0.0000")}_stageY_{unit.RightBottomPosition.Z.ToString("0.0000")}.bmp";
                string leftImageSavePath = Path.Combine(imageSaveDir, leftImageName);
                string rightImageSavePath = Path.Combine(imageSaveDir, rightImageName);
                if(!Directory.Exists(imageSaveDir)) 
                {
                    Directory.CreateDirectory(imageSaveDir);
                }
                leftImage.ToBitmap().Save(leftImageSavePath, ImageFormat.Bmp);
                rightImage.ToBitmap().Save(rightImageSavePath, ImageFormat.Bmp);

                CaliperInfo letfTopCaliperInfo = null, rightBottomCaliperInfo = null;
                HObject rightImageH, leftImageH;
                HOperatorSet.GenEmptyObj(out rightImageH);
                HOperatorSet.GenEmptyObj(out leftImageH);

                DieResult dieResult = new DieResult();
                try
                {
                    HOperatorSet.ReadImage(out leftImageH, leftImageSavePath);
                    HOperatorSet.ReadImage(out rightImageH, rightImageSavePath);

                    letfTopCaliperInfo = unit.LeftTopPosition.CaliperInfo.GetCaliperInfo();
                    rightBottomCaliperInfo = unit.RightBottomPosition.CaliperInfo.GetCaliperInfo();

                    var leftRes = caliperService.GetMarkeLocal(leftImageH, letfTopCaliperInfo);
                    var rightRes = caliperService.GetMarkeLocal(rightImageH, rightBottomCaliperInfo);
                    var leftPos = new Position2D(leftRes.x, leftRes.y);
                    var rightPos = new Position2D(rightRes.x, rightRes.y);
                    //ROW COL
                    dieResult.LeftTopPos = OpenCVAlgService.GetTemplatePosOfStage( leftPos, unit.LeftTopPosition, (int)CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X,scale.Y));

                    dieResult.RightBottomPos = OpenCVAlgService.GetTemplatePosOfStage( rightPos, unit.RightBottomPosition, (int)CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X, scale.Y));
                   

                }
                catch (Exception ex)
                {

                }
                dieResults.Add(dieResult);
            }



            return dieResults;
        }


        //获取所有Die,并且把Die的mark点坐标替换为目标相机镜头坐标系
        private List<List<DieInfo>> GetAllDiesAndSetXY(List<UnitInfo> measureUnits,ICameraService cameraService) 
        {
            List<List<DieInfo>> dieInfos = new List<List<DieInfo>>();
            List<DieInfo> dies = new List<DieInfo>();
            foreach (var d in MeasureDies)
            {
                var newDie = new DieInfo();
                newDie = d.DeepCopyBySerialization();
                dies.Add(newDie);
            }

            foreach (var unit in measureUnits)
            {
                List<DieInfo> unitDies = new List<DieInfo>();
        
                foreach(var die in dies)
                {
                    
                    //先把Unit中心坐标转换为目标相机镜头坐标系
                    string waferMapCameraKey = die.LeftTopPosition.CameraKey;
                    string waferMapLenskey = die.LeftTopPosition.LensKey;

                    string dieCameraKey = die.LeftTopPosition.CameraKey;
                    string dieLenskey = die.LeftTopPosition.LensKey;

                    var cameraOffset = cameraService.GetCameraLensOffset(waferMapCameraKey, waferMapLenskey, dieCameraKey, dieLenskey);
                    cameraOffset = MeasureRecipe.GetLensOffset10X();

                    double uX = unit.StagePosition.X - cameraOffset.X;
                    double uY = unit.StagePosition.Y - cameraOffset.Y;

                    die.LeftTopPosition.X = uX - die.LeftTopPosition.X;
                    die.LeftTopPosition.Y = uY - die.LeftTopPosition.Y;
                    die.RightBottomPosition.X = uX - die.RightBottomPosition.X;
                    die.RightBottomPosition.Y = uY - die.RightBottomPosition.Y;
                    unitDies.Add(die);
                }
                dieInfos.Add(unitDies);
            }
            return dieInfos;
        }


        //测高获取拍照Z轴坐标
        private bool SetDiesCameraHeight(List<List<DieInfo>> measureDies,IHeightMeasureSensorService heightMeasure,IMotionService motionService)
        {
            //补全，获取高度差
            var heightMeasureOffset = MeasureRecipe.GetOffsetBetweenWhite10XHeightMeasure();
            double heighBaseValue = MeasureRecipe.HeightBaseValue;
            double heightMeasureZPos = MeasureRecipe.HeightMeasureZPos;
            foreach (var unit in measureDies)
            {
                foreach(var die in unit)
                {
                    Position3D posLeftTop = new Position3D();
                    Position3D posRightButtom = new Position3D();
                    
                    posLeftTop.X = die.LeftTopPosition.X - heightMeasureOffset.X;
                    posLeftTop.Y = die.LeftTopPosition.Y - heightMeasureOffset.Y;
                    posLeftTop.Z = heightMeasureZPos;
                    motionService.AxesAbsMove3D(posLeftTop);
                    var leftHeight = heightMeasure.StartOneAcquisition();
                    die.LeftTopPosition.Z = heightMeasureZPos + (heighBaseValue - leftHeight.FirstOrDefault()) / 1000+ heightMeasureOffset.Z  ;

                    posRightButtom.X = die.RightBottomPosition.X - heightMeasureOffset.X;
                    posRightButtom.Y = die.RightBottomPosition.Y - heightMeasureOffset.Y;
                    posRightButtom.Z = heightMeasureZPos;
                    motionService.AxesAbsMove3D(posRightButtom);
                    var rightHeight = heightMeasure.StartOneAcquisition();
                    die.RightBottomPosition.Z = heightMeasureZPos + (heighBaseValue - rightHeight.FirstOrDefault()) / 1000 + heightMeasureOffset.Z;
                }
            }

           
            return true;
        }

        private bool GrabAndGetRes(List<Position2D> referenceDies,List<List<DieInfo>> measureDies,ICameraService cameraService,IMotionService motionService, ICaliperService caliperService, out List<MeasureUnitResult> res)
        {
            res = new List<MeasureUnitResult>();
            var basePoss = new List<Point>();
            foreach (var pos in referenceDies)
            {
                basePoss.Add(new Point(pos.X, pos.Y));
            }
            if(basePoss.Count != 2)
            {

                return false;
            }
            string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", "DieShift", timeStr, "Measure");
            if(!Directory.Exists(imageSaveDir))
            {
                Directory.CreateDirectory(imageSaveDir);
            }
            string cameraKey = string.Empty;
            string lensKey = string.Empty;
            var CameraSize = new Position2D();
            var scale = new Position2D();
            int unitId = 0;
            foreach (var unit in measureDies)
            {
                List<MeasureDieResult> measureDieResults = new List<MeasureDieResult>();
                foreach (var die in unit)
                {
                    if (cameraKey == string.Empty || lensKey == string.Empty)
                    {
                        cameraKey = die.LeftTopPosition.CameraKey;
                        lensKey = die.LeftTopPosition.LensKey;
                        ChangeLens(cameraKey,lensKey, cameraService);
                        scale = new Position2D(cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey).X, cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey).Y); 
                        CameraSize = new Position2D(cameraService.GetCamera(cameraKey).Config.Width, cameraService.GetCamera(cameraKey).Config.Height);
                    }
                    motionService.AxesAbsMove3D(die.LeftTopPosition);
                    var leftImage = cameraService.GetImageByCameraKey(die.LeftTopPosition.CameraKey);
                    motionService.AxesAbsMove3D(die.RightBottomPosition);
                    var rightImage = cameraService.GetImageByCameraKey(die.RightBottomPosition.CameraKey);
                    var u = MeasureUnits[unitId];
                    //需要补全图像保存位置
                    string leftImageName = $"unitRow_{u.Row}_unitCol_{u.Column}_dieID_{0}_stageX_{die.LeftTopPosition.X.ToString("0.0000")}_stageY_{die.LeftTopPosition.Y.ToString("0.0000")}_stageY_{die.LeftTopPosition.Z.ToString("0.0000")}.bmp";
                    string rightImageName = $"unitRow_{u.Row}_unitCol_{u.Column}_dieID_{0}_stageX_{die.RightBottomPosition.X.ToString("0.0000")}_stageY_{die.RightBottomPosition.Y.ToString("0.0000")}_stageY_{die.RightBottomPosition.Z.ToString("0.0000")}.bmp";
                    string leftImageSavePath = Path.Combine(imageSaveDir, leftImageName);
                    string rightImageSavePath = Path.Combine(imageSaveDir, rightImageName);
                    
                    leftImage.ToBitmap().Save(leftImageSavePath, ImageFormat.Bmp);
                    rightImage.ToBitmap().Save(rightImageSavePath, ImageFormat.Bmp);

                    CaliperInfo letfTopCaliperInfo = null,rightBottomCaliperInfo = null;
                    HObject rightImageH,leftImageH;
                    HOperatorSet.GenEmptyObj(out rightImageH);
                    HOperatorSet.GenEmptyObj(out leftImageH);

                    DieResult dieResult = new DieResult();
                    try
                    {
                        HOperatorSet.ReadImage(out leftImageH, leftImageSavePath); 
                        HOperatorSet.ReadImage(out rightImageH, rightImageSavePath);

                        letfTopCaliperInfo = die.LeftTopPosition.CaliperInfo.GetCaliperInfo();
                        rightBottomCaliperInfo = die.RightBottomPosition.CaliperInfo.GetCaliperInfo();

                        var leftRes = caliperService.GetMarkeLocal(leftImageH, letfTopCaliperInfo);
                        var leftPos = new Position2D(leftRes.y, leftRes.x);

                        var rightRes = caliperService.GetMarkeLocal(rightImageH, letfTopCaliperInfo);
                        var rightPos = new Position2D(rightRes.y, rightRes.x);

                        //ROW COL
                        dieResult.LeftTopPos = OpenCVAlgService.GetTemplatePosOfStage(leftPos, die.LeftTopPosition, (int)CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X, scale.Y));
                        dieResult.RightBottomPos = OpenCVAlgService.GetTemplatePosOfStage(rightPos,die.RightBottomPosition, (int)CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X, scale.Y));

                        List<Point> points = new List<Point>();
                        points.Add(new Point(dieResult.LeftTopPos.X, dieResult.LeftTopPos.Y));
                        points.Add(new Point(dieResult.RightBottomPos.X, dieResult.RightBottomPos.Y));



                        var dieRes= HalconService.CalculateLineInNewCoordinate(basePoss, points);
                        measureDieResults.Add(new MeasureDieResult( die.Index,dieRes));
                    }
                    catch (Exception ex)
                    {
                        
                    }
                 
                }

                var id = MeasureUnits[unitId].Id;
                int row = MeasureUnits[unitId].Row;
                int col = MeasureUnits[unitId].Column;
                var unitResults = new MeasureUnitResult(id, row, col, measureDieResults);
                res.Add(unitResults);
                unitId++;
            }

            return true;
        }
        private Position3D GetHeightMeasureOffset(string cameraKey,string lensKey)
        {
            var offset = new Position3D();

            return offset;

        }

       
        private bool ChangeLens(string cameraKey,string lensKey,ICameraService cameraService)
        {
            /*var  camera = cameraService.GetCamera(cameraKey);
            LensConfig lensConfig = new LensConfig();
            camera?.MFTurret?.MoveDesignateLens(lensConfig!.Magnification);*/
            return true;
        }
        /*public void SaveMarkTempelates(string dirPath)
        {
            foreach (var die in _measureDies)
            {
                string name = die.LeftTopPosition.TemplatePath;
                var templateName = die.LeftTopPosition?.GetType().GetCustomAttribute<TemplateNameAttribute>().TemplateName+".bmp";
                var path = Path.Combine(dirPath, templateName);

                die.LeftTopPosition.SaveTemplate(path);
            }

            foreach (var unit in _referenceUnits)
            {
                string name = unit.LeftTopPosition.TemplatePath;
                var templateName = unit.LeftTopPosition?.GetType().GetCustomAttribute<TemplateNameAttribute>().TemplateName + ".bmp";
                var path = Path.Combine(dirPath, templateName);

                unit.LeftTopPosition.SaveTemplate(path);
            }
        }

        public void LoadMarkTempelates(string dirPath)
        {
            foreach (var die in _measureDies)
            {
                die.LeftTopPosition.Template = die.LeftTopPosition.GetTemplate();
            }

            foreach (var unit in _referenceUnits)
            {
                unit.LeftTopPosition.Template = unit.LeftTopPosition.GetTemplate();
            }
        }*/
    }
    public class DieResult
    {
        //x y
        public Position2D LeftTopPos { get; set;}
        public Position2D RightBottomPos { get; set; }
        public Position2D GetCenterPos ()
        {
            return new Position2D((LeftTopPos.X + RightBottomPos.X) / 2, (LeftTopPos.Y + RightBottomPos.Y) / 2);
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
    }
}
