using CommunityToolkit.Mvvm.ComponentModel;
using Dm.util;
using HalconDotNet;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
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

        private List<UnitInfo> _referenceUnits;
        public List<UnitInfo> ReferenceUnits
        { 
            get => _referenceUnits;
            set
            {
                SetProperty(ref _referenceUnits, value);
            }
        }

        private List<UnitInfo> _measureUnits;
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

        public override void SaveMarkTempelates(string documentPath)
        {

        }

        public override void LoadMarkTempelates(string documentPath)
        {

        }

        public override bool Run()
        {
            IMotionService motionService = NavContainer.NavService.Services.GetService<IMotionService>();
            IHeightMeasureSensorService heightMeasureService = NavContainer.NavService.Services.GetService<IHeightMeasureSensorService>();
            ICameraService cameraService = NavContainer.NavService.Services.GetService<ICameraService>();
            ICaliperService caliperService = NavContainer.NavService.Services.GetService<ICaliperService>();

            //补全基准点拍照得到值
            var references = SetUnitPos(ReferenceUnits,caliperService,heightMeasureService,motionService,cameraService);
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
            ChangeLens(lensKey);
            List<MeasureUnitResult> unitResults = new List<MeasureUnitResult>();
            GrabAndGetRes(refencePos,allDies, cameraService, motionService, caliperService,out unitResults);

            //todo 打印结果
            return true;
        }

        private List<DieResult> SetUnitPos(List<UnitInfo> units, ICaliperService caliperService, IHeightMeasureSensorService heightMeasure, IMotionService motionService,ICameraService cameraService)
        {
            List<DieResult> dieResults = new List<DieResult>();
            List<UnitInfo> unitInfos = new List<UnitInfo>();
            //补全，获取高度差
            double heightOffset = 0;
            foreach (var unit in units)
            {
                var unitInfo = new UnitInfo();
                unitInfo = unit.DeepCopyBySerialization();
                unitInfos.Add(unitInfo);

            }
            foreach(var unitInfo in unitInfos)
            {
                motionService.AxesAbsMove3D(unitInfo.LeftTopPosition);
                var heightResult = heightMeasure.StartOneAcquisition();
                heightMeasure.StopAcquisition();
                unitInfo.LeftTopPosition.Z = heightResult.FirstOrDefault() - heightOffset;

                motionService.AxesAbsMove3D(unitInfo.RightBottomPosition);
                heightResult = heightMeasure.StartOneAcquisition();
                heightMeasure.StopAcquisition();
                unitInfo.RightBottomPosition.Z = heightResult.FirstOrDefault() - heightOffset;
            }
            string cameraKey = string.Empty;
            string lensKey = string.Empty;
            foreach (var unit in unitInfos)
            {
                if(cameraKey == string.Empty || lensKey == string.Empty)
                {
                    cameraKey = unit.LeftTopPosition.CameraKey;
                    lensKey = unit.LeftTopPosition.LensKey;
                    ChangeLens(lensKey);

                }
              
                var scale = cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey);
                var CameraSize = new Position2D(cameraService.GetCamera(cameraKey).Config.Width, cameraService.GetCamera(cameraKey).Config.Height);

                motionService.AxesAbsMove3D(unit.LeftTopPosition);
                var leftImage = cameraService.GetImageByCameraKey(unit.LeftTopPosition.CameraKey);
                motionService.AxesAbsMove3D(unit.RightBottomPosition);
                var rightImage = cameraService.GetImageByCameraKey(unit.RightBottomPosition.CameraKey);
                //需要补全图像保存位置
                string imageSaveDir = "";
                string leftImageName = "";
                string rightImageName = "";
                string leftImageSavePath = Path.Combine(imageSaveDir, leftImageName);
                string rightImageSavePath = Path.Combine(imageSaveDir, rightImageName);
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
                    var rightRes = caliperService.GetMarkeLocal(rightImageH, letfTopCaliperInfo);
                    var leftPos = new Position2D(leftRes.y, leftRes.x);
                    var rightPos = new Position2D(rightRes.y, rightRes.x);
                    //ROW COL
                    dieResult.LeftTopPos = OpenCVAlgService.GetTemplatePosOfStage(unit.LeftTopPosition, leftPos,(int) CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X,scale.Y));

                    dieResult.RightBottomPos = OpenCVAlgService.GetTemplatePosOfStage(unit.RightBottomPosition, rightPos, (int)CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X, scale.Y));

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
            foreach(var unit in measureUnits)
            {
                List<DieInfo> unitDies = new List<DieInfo>();
                foreach(var die in MeasureDies)
                {
                    var newDie = new DieInfo();
                    newDie = die.DeepCopyBySerialization();
                    //先把Unit中心坐标转换为目标相机镜头坐标系
                    string waferMapCameraKey = die.LeftTopPosition.CameraKey;
                    string waferMapLenskey = die.LeftTopPosition.LensKey;

                    string dieCameraKey = newDie.LeftTopPosition.CameraKey;
                    string dieLenskey = newDie.LeftTopPosition.LensKey;

                    var cameraOffset = cameraService.GetCameraLensOffset(waferMapCameraKey, waferMapLenskey, dieCameraKey, dieLenskey);
                    cameraOffset = MeasureRecipe.GetLensOffset10X();

                    double uX = unit.StagePosition.X - cameraOffset.X;
                    double uY = unit.StagePosition.Y - cameraOffset.Y;

                    newDie.LeftTopPosition.X = uX - newDie.LeftTopPosition.X; 
                    newDie.LeftTopPosition.Y = uY - newDie.LeftTopPosition.Y;
                    newDie.RightBottomPosition.X = uX - newDie.RightBottomPosition.X;
                    newDie.RightBottomPosition.Y = uY - newDie.RightBottomPosition.Y;
                    unitDies.Add(newDie);
                }
                dieInfos.Add(unitDies);
            }
            return dieInfos;
        }


        private bool SetDiesCameraHeight(List<List<DieInfo>> measureDies,IHeightMeasureSensorService heightMeasure,IMotionService motionService)
        {
            foreach(var unit in measureDies)
            {
                foreach(var die in unit)
                {
                    Position3D posLeftTop = new Position3D();
                    Position3D posRightButtom = new Position3D();
                    //需要标定后获取真坐标
                    var heightMeasureOffset = GetHeightMeasureOffset(die.LeftTopPosition.CameraKey, die.LeftTopPosition.LensKey);
                    //需要标定后获取真坐标
                    double heightMeasureZPos = 0;
                    posLeftTop.X = die.LeftTopPosition.X - heightMeasureOffset.X;
                    posLeftTop.Y = die.LeftTopPosition.Y - heightMeasureOffset.Y;
                    posLeftTop.Z = heightMeasureZPos;
                    motionService.AxesAbsMove3D(posLeftTop);
                    var leftHeight = heightMeasure.StartOneAcquisition();
                    die.LeftTopPosition.Z = leftHeight.FirstOrDefault() - heightMeasureOffset.Z;


                    posRightButtom.X = die.RightBottomPosition.X - heightMeasureOffset.X;
                    posRightButtom.Y = die.RightBottomPosition.Y - heightMeasureOffset.Y;
                    posRightButtom.Z = heightMeasureZPos;
                    motionService.AxesAbsMove3D(posRightButtom);
                    var rightHeight = heightMeasure.StartOneAcquisition();
                    die.RightBottomPosition.Z = rightHeight.FirstOrDefault() - heightMeasureOffset.Z;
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
                        ChangeLens(lensKey);
                        scale = new Position2D(cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey).X, cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey).Y); 
                        CameraSize = new Position2D(cameraService.GetCamera(cameraKey).Config.Width, cameraService.GetCamera(cameraKey).Config.Height);


                    }
                    motionService.AxesAbsMove3D(die.LeftTopPosition);
                    var leftImage = cameraService.GetImageByCameraKey(die.LeftTopPosition.CameraKey);
                    motionService.AxesAbsMove3D(die.RightBottomPosition);
                    var rightImage = cameraService.GetImageByCameraKey(die.RightBottomPosition.CameraKey);
                    //需要补全图像保存位置
                    string imageSaveDir = "";
                    string leftImageName = "";
                    string rightImageName = "";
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

       
        private bool ChangeLens(string lensKey)
        {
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
