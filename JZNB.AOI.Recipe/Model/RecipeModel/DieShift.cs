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

     

        public string MeasureDiesSaveName { get; set; } = "MeasureDies";
        public string ReferenceUnitsSaveName { get; set; } = "ReferenceUnits";
        public DieShift()
        {
            Name = "DieShift";
            DisplayName = "Die Shift";
        }


        private DateTime newJobTime;
        private string timeStr = "";
        

        public override bool Run(MeasureRecipe recipe)
        {
           
            newJobTime = DateTime.Now;
            timeStr = newJobTime.ToString("yy_MM_dd_HH_mm_ss");
            IMotionService motionService = NavContainer.NavService.Services.GetService<IMotionService>();
            IHeightMeasureSensorService heightMeasureService = NavContainer.NavService.Services.GetService<IHeightMeasureSensorService>();
            ICameraService cameraService = NavContainer.NavService.Services.GetService<ICameraService>();
            ICaliperService caliperService = NavContainer.NavService.Services.GetService<ICaliperService>();

            //补全基准点拍照得到值

            //深拷贝并且补全偏移量校准offset
            var referenceUnit = GetOffsetUnits(recipe, ReferenceUnits);
            //测高并且拍照识别获取基准点结果
            var references = SetUnitPos(referenceUnit, caliperService,heightMeasureService,motionService,cameraService);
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

            //深拷贝选测Unit，补上偏移量校正的offset
            var measureUnit = GetOffsetUnits(recipe, MeasureUnits);

            //获取所有选测Die信息,并且赋值diemark点的stage坐标
            var res = GetAllDiesAndSetXY(measureUnit, cameraService);

            //测高并且补全选测Die的拍照高度
            SetDiesCameraHeight(measureUnit, heightMeasureService, motionService);

      
            List<MeasureUnitResult> unitResults = new List<MeasureUnitResult>();
            GrabAndGetRes(refencePos, measureUnit, cameraService, motionService, caliperService, unitResults);

            //todo 打印结果
            foreach(var unit in  unitResults)
            {

            }
            return true;
        }
        //设置偏移量
        private List<UnitInfo> GetOffsetUnits(MeasureRecipe recipe, List<UnitInfo> units)
        {
            List<UnitInfo> newUnits = new List<UnitInfo>();
            Position2D offset = recipe.WaferOffsetAlignmentByMark.LastOffset;
            foreach (var unit in units) 
            {
                UnitInfo newUnit = unit.DeepCopyBySerialization();
                newUnit.StagePosition.X = unit.StagePosition.X - offset.X;
                newUnit.StagePosition.Y = unit.StagePosition.Y - offset.Y;
                newUnits.Add(newUnit);
            }

            return newUnits;
        }

        private List<DieResult> SetUnitPos(List<UnitInfo> units, ICaliperService caliperService, IHeightMeasureSensorService heightMeasure, IMotionService motionService,ICameraService cameraService)
        {
            var dieResults = new List<DieResult>();
           // List<UnitInfo> unitInfos = new List<UnitInfo>();
            //补全，获取高度差
            var heightMeasureOffset = MeasureRecipe.GetOffsetBetweenWhite10XHeightMeasure();
            double heighBaseValue = MeasureRecipe.HeightBaseValue;
            double heighMeasureZPos = MeasureRecipe.HeightMeasureZPos;

            foreach(var unit in units)
            {
                HeightMeasureAndSetZ(unit.LeftTopPosition,motionService,heightMeasure);
                HeightMeasureAndSetZ(unit.LeftBottomPosition,motionService,heightMeasure);
                HeightMeasureAndSetZ(unit.RightBottomPosition,motionService,heightMeasure);
                HeightMeasureAndSetZ(unit.RightTopPosition,motionService,heightMeasure);
                // unitInfo.RightBottomPosition.Z = heightResult.FirstOrDefault() - heightOffset.;
            }
            string cameraKey = string.Empty;
            string lensKey = string.Empty;
          
            foreach (var unit in units)
            {
                var dieCenter = new Point();
                //设置对应镜头
                if (cameraKey == string.Empty || lensKey == string.Empty)
                {
                    cameraKey = unit.LeftTopPosition.CameraKey;
                    lensKey = unit.LeftTopPosition.LensKey;
                    ChangeLens(cameraKey,lensKey,cameraService);
                }
              
                //需要补全图像保存位置
                string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job","DieShift", timeStr, "Reference");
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
                    MoveAndGrab(unit.LeftTopPosition, savePath,caliperService,motionService,cameraService, leftTop);
                    MoveAndGrab(unit.RightBottomPosition, savePath,caliperService,motionService,cameraService, rightBottom);
                    dieResult.LeftTopPos = leftTop;
                    dieResult.RightBottomPos = rightBottom;

                }
                else if(ReferenceMarkType == MarkType.RightTopTwoCorner)
                {
                    var rightTop = new Position2D();
                    var leftBottom = new Position2D();
                    MoveAndGrab(unit.RightTopPosition, savePath, caliperService, motionService, cameraService, rightTop);
                    MoveAndGrab(unit.LeftBottomPosition, savePath, caliperService, motionService, cameraService, leftBottom);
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
            var heightMeasureOffset = MeasureRecipe.GetOffsetBetweenWhite10XHeightMeasure();
            double heighBaseValue = MeasureRecipe.HeightBaseValue;
            double heighMeasureZPos = MeasureRecipe.HeightMeasureZPos;
            if (mark.IsActive)
            {
                var heightPos = new Position3D(mark.X - heightMeasureOffset.X, mark.Y - heightMeasureOffset.Y, heighMeasureZPos);
                motionService.AxesAbsMove3D(heightPos);
                var heightResult = heightMeasure.StartOneAcquisition();
                if (heightResult == null)
                {
                    return false;
                }
                if(heightResult.Count<2)
                {
                    return false;
                }
                heightMeasure.StopAcquisition();
                double heightValue = heightResult.FirstOrDefault();
                
                mark.Z = heighMeasureZPos + (heighBaseValue - heightValue) / 1000 + heightMeasureOffset.Z;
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
        public bool MoveAndGrab(MarkPosition mark,string savePath,ICaliperService caliperService, IMotionService motionService,ICameraService cameraService,Position2D stagePos)
        {
            string saveNamePos = $"_stageX_{mark.X.ToString("0.0000")}_stageY_{mark.Y.ToString("0.0000")}_stageZ_{mark.Z.ToString("0.0000")}.bmp";
            savePath = savePath +"//"+ saveNamePos;
            string cameraKey = mark.CameraKey;
            string lensKey = mark.LensKey;
            var scale = cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey);
            var CameraSize = new Position2D(cameraService.GetCamera(cameraKey).Config.Width, cameraService.GetCamera(cameraKey).Config.Height);
            motionService.AxesAbsMove3D(mark);
            var image = cameraService.GetImageByCameraKey(cameraKey);
            image.ToBitmap().Save(savePath, ImageFormat.Bmp);
            CaliperInfo caliper = mark.CaliperInfo.GetCaliperInfo();
            HObject h_image;
            HOperatorSet.ReadImage(out h_image, savePath);
            var caliperPos = caliperService.GetMarkeLocal(h_image, caliper);
            h_image.Dispose();
            var imagePos = new Position2D(caliperPos.x, caliperPos.y);
            stagePos = OpenCVAlgService.GetTemplatePosOfStage(imagePos, mark, (int)CameraSize.X, (int)CameraSize.Y, new Position2D(scale.X, scale.Y));
            return true;
        }

        //获取所有Die,并且把Die的mark点坐标替换为目标相机镜头坐标系
        private bool GetAllDiesAndSetXY(List<UnitInfo> measureUnits,ICameraService cameraService) 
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
                    //先把Unit中心坐标转换为目标相机镜头坐标系
                    string waferMapCameraKey = die.LeftTopPosition.CameraKey;
                    string waferMapLenskey = die.LeftTopPosition.LensKey;

                    string dieCameraKey = die.LeftTopPosition.CameraKey;
                    string dieLenskey = die.LeftTopPosition.LensKey;

                    //获取unit相机镜头和实际测量die的相机镜头偏移量
                    var cameraOffset = cameraService.GetCameraLensOffset(waferMapCameraKey, waferMapLenskey, dieCameraKey, dieLenskey);
                    //临时操作，以后只获取数据库信息
                    cameraOffset = MeasureRecipe.GetLensOffset10X();

                    //补全unit相机镜头和实际测量die的相机镜头偏移量
                    double uX = unit.StagePosition.X - cameraOffset.X;
                    double uY = unit.StagePosition.Y - cameraOffset.Y;
                    var unitStagePos = new Position2D(uX, uY);

                    //写入选测die的stage坐标
                    SetDieMarkPos(die.LeftTopPosition, unitStagePos);
                    SetDieMarkPos(die.RightBottomPosition, unitStagePos);
                    SetDieMarkPos(die.LeftBottomPosition, unitStagePos);
                    SetDieMarkPos(die.RightTopPosition, unitStagePos);
                    unitDies.Add(die);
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
                foreach(var die in unit.DieInfos)
                {
                    HeightMeasureAndSetZ(die.LeftTopPosition, motionService, heightMeasure);
                    HeightMeasureAndSetZ(die.RightBottomPosition, motionService, heightMeasure);
                    HeightMeasureAndSetZ(die.LeftBottomPosition, motionService, heightMeasure);
                    HeightMeasureAndSetZ(die.RightTopPosition, motionService, heightMeasure);
                    /*Position3D posLeftTop = new Position3D();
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
                    die.RightBottomPosition.Z = heightMeasureZPos + (heighBaseValue - rightHeight.FirstOrDefault()) / 1000 + heightMeasureOffset.Z;*/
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
        private bool GrabAndGetRes(List<Position2D> referenceDies,List<UnitInfo> measureDies,ICameraService cameraService,IMotionService motionService, ICaliperService caliperService,  List<MeasureUnitResult> res)
        {
            res = new List<MeasureUnitResult>();

            //获取参考点以建立坐标系
            var basePoss = new List<Point>();
            foreach (var pos in referenceDies)
            {
                basePoss.Add(new Point(pos.X, pos.Y));
            }
            if(basePoss.Count != 2)
            {
                return false;
            }

            //设定拍照存图路径
            string imageSaveDir = Path.Combine("D:\\AB1Config\\RunningTimes\\Job", "DieShift", timeStr, "Measure");
            if(!Directory.Exists(imageSaveDir))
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

                    var leftTopStgaePos = new Position2D();
                    bool leftTopRes = MoveAndGrab(die.LeftTopPosition, imageSavePath,caliperService,motionService,cameraService, leftTopStgaePos);

                    var leftBottomStgaePos = new Position2D();
                    bool leftBottomRes = MoveAndGrab(die.LeftBottomPosition, imageSavePath, caliperService, motionService, cameraService, leftBottomStgaePos);

                    var rightTopStgaePos = new Position2D();
                    bool rightTopRes = MoveAndGrab(die.RightTopPosition, imageSavePath, caliperService, motionService, cameraService, rightTopStgaePos);

                    var rightBottomStgaePos = new Position2D();
                    bool rightBottomRes = MoveAndGrab(die.LeftTopPosition, imageSavePath, caliperService, motionService, cameraService, rightBottomStgaePos);
                    
                    List<Point> measurePoints = new List<Point>();
                    TransformResult dieShiftResult = new TransformResult();
                    if (MeasureMarkType == MarkType.LeftTopTwoCorner)
                    {
                        measurePoints.Add(new Point(leftTopStgaePos.X, leftTopStgaePos.Y));
                        measurePoints.Add(new Point(rightBottomStgaePos.X, rightBottomStgaePos.Y));
                        dieShiftResult = HalconService.CalculateLineInNewCoordinate(basePoss, measurePoints);
                    }
                    else if(MeasureMarkType == MarkType.RightTopTwoCorner)
                    {
                        measurePoints.Add(new Point(rightTopStgaePos.X, rightTopStgaePos.Y));
                        measurePoints.Add(new Point(leftBottomStgaePos.X, leftBottomStgaePos.Y));
                        dieShiftResult = HalconService.CalculateLineInNewCoordinate(basePoss, measurePoints);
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
                    else
                    {
                        //暂无
                    }
                    dieResult.Result = dieShiftResult;
                    measureDieResults.Add(dieResult);
                }
                var unitResults = new MeasureUnitResult(unit.Id, unit.Row, unit.Column, measureDieResults);
                res.Add(unitResults);
            }
            return true;
        }

        //切换对应镜头方法，需实现
        private bool ChangeLens(string cameraKey,string lensKey,ICameraService cameraService)
        {
            /*var  camera = cameraService.GetCamera(cameraKey);
            LensConfig lensConfig = new LensConfig();
            camera?.MFTurret?.MoveDesignateLens(lensConfig!.Magnification);*/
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
