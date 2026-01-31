using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using HalconDotNet;
using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Recipe;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using OpenCvSharp;
using SqlSugar;
using System.Collections.ObjectModel;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Media;
using MessageBox = System.Windows.MessageBox;



namespace JZNB.AOI.Recipe.DieShiftModule.ViewModel
{
    public partial class DieShiftEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private DieShift _dieShift;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        #region Select mark
        [ObservableProperty]
        private ImageSource _unitImageSource;

        private CoordinatesType _coordinatesType;

        public CoordinatesType CoordinatesType
        {
            get => _coordinatesType;
            set
            {
                if(_coordinatesType != value)
                {
                    SetProperty(ref _coordinatesType, value);
                    if(_coordinatesType != CoordinatesType.UnitCoordinates)
                    {
                        ReferenceDiesVisibility = Visibility.Collapsed;
                        _referencePointEnable = true;
                    }
                    else
                    {
                        ReferenceDiesVisibility = Visibility.Visible;
                        _referencePointEnable = false;
                    }
                }
            }
        }

        [ObservableProperty]
        private bool _referencePointEnable;

        [ObservableProperty]
        private ObservableCollection<string> _cameraKeys = new ObservableCollection<string>();

        private string _selectedCameraKey;
        public string SelectedCameraKey
        {
            get => _selectedCameraKey;
            set
            {
                if(value != _selectedCameraKey)
                {
                    SetProperty(ref _selectedCameraKey, value);
                    if(value != null)
                    {
                        LensKeys.Clear();
                        var lens = CameraService.GetCamera(_selectedCameraKey).MFTurret.TurretConfig.LensList;
                        foreach (var len in lens)
                        {
                            LensKeys.Add(len.Name);
                        }
                    }
                }
            }
        }

        [ObservableProperty]
        private ObservableCollection<string> _lensKeys = new ObservableCollection<string>();

        [ObservableProperty]
        private string _selectedLensKey;

        [ObservableProperty]
        private ObservableCollection<MarkPosition> _unitAllMarks = new ObservableCollection<MarkPosition>();

        private MarkPosition _selectedMark;
        public MarkPosition SelectedMark
        {
            get => _selectedMark;
            set
            {
                if(value != _selectedMark)
                {
                    SetProperty(ref _selectedMark, value);
                    var rect = Rectangles.Where(x=>x.Name == _selectedMark.Name).FirstOrDefault();
                    if(rect != null && rect!= SelectedMarkRect)
                    {
                        SelectedMarkRect = rect;
                    }
                    if(_selectedMark.CaliperNumber == CaliperNumber.One)
                    {
                        SetCaliper2Enable = false;
                    }
                    else
                    {
                        SetCaliper2Enable = true;
                    }
                }
            }
        }

        [ObservableProperty]
        private ObservableCollection<ImageRectangle> _rectangles = new ObservableCollection<ImageRectangle>();

        [ObservableProperty]
        private ObservableCollection<ReferencePoint> _referencePoints = new ObservableCollection<ReferencePoint>();



        [ObservableProperty]
        private bool _setCaliper2Enable;

        [RelayCommand]
        private void CaliperNumberChanged()
        {
            if(SelectedMark.CaliperNumber == CaliperNumber.One)
            {
                SetCaliper2Enable = false;
            }
            else
            {
                SetCaliper2Enable = true;
            }

        }


        private bool isShowModelFindArg = false;
        public bool IsShowModelFindArg
        {
            get => isShowModelFindArg;
            set
            {
                SetProperty(ref isShowModelFindArg, value);
                ModelFindArgVisibility = value ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private Visibility modelFindArgVisibility = Visibility.Collapsed;
        public Visibility ModelFindArgVisibility
        {
            get => modelFindArgVisibility;
            set
            {
                SetProperty(ref modelFindArgVisibility, value);
            }
        }

        private object selectedMarkFindArg;
        public object SelectedMarkFindArg
        {
            get => selectedMarkFindArg;
            set
            {
                SetProperty(ref selectedMarkFindArg, value);
            }
        }


        [ObservableProperty]
        private ReferencePoint _selectedReferencePoint;

        private ImageRectangle _selectedMarkRect;
        public ImageRectangle SelectedMarkRect
        {
            get => _selectedMarkRect;
            set
            {
                if(value != _selectedMarkRect)
                {
                    SetProperty(ref _selectedMarkRect, value);
                    var mark = UnitAllMarks.Where(x=>x.Name == value.Name).FirstOrDefault();
                    if(mark != null && mark != SelectedMark) 
                    {
                        SelectedMark = mark;
                    }
                }
            }
        }
        [RelayCommand]
        private void LoadUnitImage()
        {
            string unitImagePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _currentRecipe.WaferUnitInfo.RecipeMoudelDirectory, _currentRecipe.WaferUnitInfo.UnitImageSaveName);
            if (!File.Exists(unitImagePath))
            {
                LogService.Error($"文件不存在: {unitImagePath}", "DieShiftEdit");
                return;
            }
            var bitmap = new System.Windows.Media.Imaging.BitmapImage(new Uri(unitImagePath));
            UnitImageSource = bitmap;
        }

        [RelayCommand]
        private void SetAllMarkPos()
        {
            HTuple mat = new HTuple();
            string matPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _currentRecipe.WaferUnitInfo.RecipeMoudelDirectory, _currentRecipe.WaferUnitInfo.UnitMatSaveName);
            if (!File.Exists(matPath))
            {
                LogService.Error($"文件不存在: {matPath}", "DieShiftEdit");
            }
            //读取矩阵
            bool res = HalconService.ReadTupele(matPath, out mat);
            if (!res)
            {
                LogService.Error($"Mat读取失败: {matPath}", "DieShiftEdit");
            }

            mat.Dispose();
            // 获取Unit位置
            var cr = _currentRecipe.WaferUnitInfo.TemplateUnitRowColumn;
            var templateUnit = _currentRecipe.WaferMapInfo.GetUnitByRowCol(cr);
            if(templateUnit == null)
            {
                LogService.Error($"模板Unit没有查询到: {cr}", "DieShiftEdit");
                return;
            }
            var unitCentre = templateUnit.StagePosition;
            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            unitCentre.X = unitCentre.X - waferOffset.X;
            unitCentre.Y = unitCentre.Y - waferOffset.Y;
           
            foreach (var rect in Rectangles)
            {
                var rectPos = new Position2D(rect.Center.X, rect.Center.X);
                var markStagePos = new Position2D();
                if (HalconService.TileImgTrans(mat, rectPos.Y, rectPos.X, out double y, out double x))
                {
                    markStagePos.X = x;
                    markStagePos.Y = y;
                    var mark = UnitAllMarks.Where(x => x.Name == rect.Name).FirstOrDefault();
                    if (mark != null)
                    {
                        var lensOffset = new Position3D();

                        //获取相机镜头偏移量
                        lensOffset = SynthesisService.GetOffsetByKey(mark.CameraKey, mark.LensKey, _currentRecipe.WaferUnitInfo.UnitImageCameraKey, _currentRecipe.WaferUnitInfo.UnitImageLensKey);
                        markStagePos.X =  markStagePos.X - lensOffset.X;
                        markStagePos.Y = markStagePos.X - lensOffset.X;

                        var waferLensOffset = SynthesisService.GetOffsetByKey(mark.CameraKey, mark.LensKey, _currentRecipe.WaferMapInfo.WaferMapCameraKey, _currentRecipe.WaferMapInfo.WaferMapLensKey); ;
                        var unitPosCopy = new Position2D();
                        unitPosCopy.X = unitCentre.X - waferLensOffset.X;
                        unitPosCopy.Y = unitCentre.Y - waferLensOffset.Y;

                        //取相对位置 Unit中心 减去当前Mark位置
                        mark.X = unitCentre.X - markStagePos.X;
                        mark.Y = unitCentre.Y - markStagePos.Y;
                        mark.Z = _currentRecipe.WaferUnitInfo.GrabUnitZPosition + lensOffset.Z;
                    }
                }
                else
                {
                    LogService.Error($"Mat位置转换失败: {matPath}", "DieShiftEdit");
                    continue;
                }
            }
        }

        private Position2D GetUnitCenter()
        {
            Position2D center = new Position2D();
            //获取对应仿射变换矩阵



            return center;
        }

        [RelayCommand]
        private void AddMark()
        {
            //获取拼图的缩放比例
            double imageScale = _currentRecipe.WaferUnitInfo.TilUnitImageScale;
            //获取拼图的像素当量
            var imageLensScale = CameraService.GetPixelEquivalentByCameraAndLens(_currentRecipe.WaferUnitInfo.UnitImageCameraKey, _currentRecipe.WaferUnitInfo.UnitImageLensKey);

            var cameraSize = new Position2D(CameraService.GetCamera(SelectedCameraKey).Config.Width, CameraService.GetCamera(SelectedCameraKey).Config.Height);
            var cameraScale = CameraService.GetPixelEquivalentByCameraAndLens(SelectedCameraKey, SelectedLensKey);

            //获取等相机比例下视野像素大小
            var rectSize = new Position2D(cameraSize.X * imageScale, cameraSize.Y * imageScale);
            //换算镜头比例
            var lensScale = new Position2D(cameraScale.X / imageLensScale.X, cameraScale.Y / imageLensScale.Y);
            rectSize.X = rectSize.X * lensScale.X;
            rectSize.Y = rectSize.Y * lensScale.Y;
            // 确保在图像范围内
            double x = rectSize.X;
            double y = rectSize.Y;
            var rect = new ImageRectangle(
                x: x,
                y: y,
                width: rectSize.X,
                height: rectSize.Y,
                name: $"Mark{UnitAllMarks.Count + 1}"
            );
            Rectangles.Add(rect);
            var mark = new MarkPosition()
            {
                Name = rect.Name,
                CameraKey = SelectedCameraKey,
                LensKey = SelectedLensKey
            };
            UnitAllMarks.Add(mark);

        }

        [RelayCommand]
        private void DeleteMark()
        {
            if (MessageBox.Show("确定要删除吗？", "提示", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (Rectangles.Count > 0)
                {
                    Rectangles.RemoveAt(Rectangles.Count - 1);
                    UnitAllMarks.RemoveAt(UnitAllMarks.Count - 1);
                }
            }
        }

        [RelayCommand]
        private void GrabMarkImage()
        {
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
      
            // 获取Unit位置
            var cr = _currentRecipe.WaferUnitInfo.TemplateUnitRowColumn;
            var templateUnit = _currentRecipe.WaferMapInfo.GetUnitByRowCol(cr);
            if (templateUnit == null)
            {
                LogService.Error($"模板Unit没有查询到: {cr}", "DieShiftEdit");
                return;
            }
            var unitCentre = templateUnit.StagePosition;
            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            unitCentre.X = unitCentre.X - waferOffset.X;
            unitCentre.Y = unitCentre.Y - waferOffset.Y;

            //加上镜头偏移
            var waferLensOffset = SynthesisService.GetOffsetByKey(SelectedMark.CameraKey, SelectedMark.LensKey, _currentRecipe.WaferMapInfo.WaferMapCameraKey, _currentRecipe.WaferMapInfo.WaferMapLensKey); ;
            var unitPosCopy = new Position2D();
            unitPosCopy.X = unitCentre.X - waferLensOffset.X;
            unitPosCopy.Y = unitCentre.Y - waferLensOffset.Y;


            var movePos = new Position3D();
            movePos.X = unitPosCopy.X - SelectedMark.X;
            movePos.Y = unitPosCopy.Y - SelectedMark.Y;
            movePos.Z = SelectedMark.Z;
            if(!SynthesisService.ChangeLens(SelectedMark.CameraKey, SelectedMark.LensKey))
            {
                LogService.Error($"切换镜头失败: {SelectedMark.CameraKey} {SelectedMark.LensKey}", "DieShiftEdit");
                return;
            }
            CurrentFrameData = SynthesisService.Move3DAnGrabOne(movePos, SelectedMark.CameraKey);
            if(CurrentFrameData == null)
            {
                LogService.Error($"移动轴抓取图像失败: {movePos}", "DieShiftEdit");
            }

        }

        [ObservableProperty]
        private EdgeSelect _edgeSelect;

        [ObservableProperty]
        private EdgeTransition _edgeTransition;



        List<RoiItem> SelectedMarkROI = new List<RoiItem>();

        Dictionary<string, List<RoiItem>> _allMarksROI = new Dictionary<string, List<RoiItem>>();
        private void AddMarkROIToDic(string markName, RoiItem roi)
        {
            if(!_allMarksROI.ContainsKey(markName))
            {
                _allMarksROI.Add(markName, new List<RoiItem>());
            }
            _allMarksROI[markName].Add(roi);
        }

        private RoiItem GetROIByName(string roiName)
        { 
            RoiItem roi = null;
            foreach(var item in ROILayers.ListROIs)
            {
                if (item.RoiName == roiName)
                {
                    roi = item;
                    break;
                }
            }
            return roi;
        }
        [RelayCommand]
        private void CreateModelROI()
        {
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
            if (CurrentFrameData == null)
            {
                MessageBox.Show("请先采集一张图片", "Tips:");
            }
            string roiName = $"{SelectedMark.Name}-ModelROI";
            foreach (var item in ROILayers.ListROIs)
            {
                if (item.RoiName == roiName)
                {
                    MessageBox.Show("该ROI已存在", "Tips:");
                    return;
                }
            }
            var roi = DrawRotatedRectangle(roiName);
            AddMarkROIToDic(SelectedMark.Name, roi);
        }

        [RelayCommand]
        private void SetCaliper1()
        {
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
            if (CurrentFrameData == null)
            {
                MessageBox.Show("请先采集一张图片", "Tips:");
            }
       
            string line1RoiName = $"{SelectedMark.Name}-Line{1}ROI";
            string line2RoiName = $"{SelectedMark.Name}-Line{2}ROI";
            foreach (var item in ROILayers.ListROIs)
            {
                if (item.RoiName == line1RoiName || item.RoiName == line2RoiName)
                {
                    MessageBox.Show("该ROI已存在", "Tips:");
                    return;
                }
            }
            var lineRoi1 = DrawRotatedRectangle(line1RoiName);
            var lineRoi2 = DrawRotatedRectangle(line2RoiName);
            AddMarkROIToDic(SelectedMark.Name, lineRoi1);
            AddMarkROIToDic(SelectedMark.Name, lineRoi2);
        }

        [RelayCommand]
        private void SetCaliper2()
        {
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
            if (CurrentFrameData == null)
            {
                MessageBox.Show("请先采集一张图片", "Tips:");
            }
            string line1RoiName = $"{SelectedMark.Name}-Line{3}ROI";
            string line2RoiName = $"{SelectedMark.Name}-Line{4}ROI";
            foreach (var item in ROILayers.ListROIs)
            {
                if (item.RoiName == line1RoiName || item.RoiName == line2RoiName)
                {
                    MessageBox.Show("该ROI已存在", "Tips:");
                    return;
                }
            }
            var lineRoi3 = DrawRotatedRectangle(line1RoiName);
            var lineRoi4 = DrawRotatedRectangle(line2RoiName);
            AddMarkROIToDic(SelectedMark.Name, lineRoi3);
            AddMarkROIToDic(SelectedMark.Name, lineRoi4);
        }


        [RelayCommand]
        private void SetModelAndCaliper()
        {
            var caliper = SelectedMark.CaliperInfo;

            string modelRoiName = $"{SelectedMark.Name}-ModelROI";
            string line1RoiName = $"{SelectedMark.Name}-Line{1}ROI";
            string line2RoiName = $"{SelectedMark.Name}-Line{2}ROI";
            string line3RoiName = $"{SelectedMark.Name}-Line{3}ROI";
            string line4RoiName = $"{SelectedMark.Name}-Line{4}ROI";

            //保存模板
            string modelExt = SelectedMark.IsUseShapeModel ? ".shm" : ".ncm";
            string tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _dieShift.Name, SelectedMark.Name + modelExt);
            string imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieShift.Name, SelectedMark.Name + ".bmp"); ;

            var dir = Directory.GetDirectories(tempelateSavePath);
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeAttachmentPath, _dieShift.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeAttachmentPath, _dieShift.Name));
            }
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieShift.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieShift.Name));
            }
            CurrentFrameData.ToBitmap().Save(imgPath, ImageFormat.Bmp);
            var modelRoi = GetROIByName(modelRoiName);
            var line1Roi = GetROIByName(modelRoiName);
            var line2Roi = GetROIByName(modelRoiName);
            var line3Roi = GetROIByName(modelRoiName);
            var line4Roi = GetROIByName(modelRoiName);

            if (modelRoi == null)
            {
                LogService.Error($"{modelRoiName}不存在", "DieShiftEdit");
                return;
            }
            if (SelectedMark.IsUseShapeModel)
            {
                HalconService.CreateShapeModel(imgPath, tempelateSavePath, modelRoi.Region);
                SelectedMark.FindShapeModelArg.ModelPath = tempelateSavePath;
                SelectedMark.IsUseShapeModel = true;
            }
            else
            {
                HalconService.CreateNccModel(imgPath, tempelateSavePath, modelRoi.Region);
                SelectedMark.FindShapeModelArg.ModelPath = tempelateSavePath;
                SelectedMark.IsUseShapeModel = false;
            }
            SelectedMeasureDieMarks.CaliperInfo.ToolType = MeasureCaliperType;
            SelectedMeasureDieMarks.CaliperInfo.ShapeModeHandlePath = tempelateSavePath;
            SelectedMeasureDieMarks.CaliperInfo.ShapeModeRoi = modelRoi;
            if (line1Roi == null || line2Roi == null)
            {
                LogService.Error($"{line1Roi}/{line2Roi}不存在", "DieShiftEdit");
                return;
            }
            RakeParam rake1 = new RakeParam();
            RakeParam rake2 = new RakeParam();
            rake1.RoiItem = line1Roi;
            rake1.RakeInfo.Elements = MeasureRakeElements;
            rake1.RakeInfo.Threshold = MeasureThreshold;
            rake1.RakeInfo.Select = MeasureEdgeSelect;
            rake1.RakeInfo.Transition = MeasureEdgeTransition;
            rake2.RoiItem = line2Roi;
            rake2.RakeInfo.Elements = MeasureRakeElements;
            rake2.RakeInfo.Threshold = MeasureThreshold;
            rake2.RakeInfo.Select = MeasureEdgeSelect;
            rake2.RakeInfo.Transition = MeasureEdgeTransition;

            SelectedMeasureDieMarks.CaliperInfo.RakeParams.Clear();
            SelectedMeasureDieMarks.CaliperInfo.RakeParams.Add(rake1); 
            SelectedMeasureDieMarks.CaliperInfo.RakeParams.Add(rake2);

            if (SelectedMark.CaliperNumber == CaliperNumber.Two)
            {
                if (line1Roi == null || line2Roi == null)
                {
                    LogService.Error($"{line1Roi}/{line2Roi}不存在", "DieShiftEdit");
                    return;
                }
                RakeParam rake3 = new RakeParam();
                RakeParam rake4 = new RakeParam();
                rake3.RoiItem = line3Roi;
                rake3.RakeInfo.Elements = MeasureRakeElements;
                rake3.RakeInfo.Threshold = MeasureThreshold;
                rake3.RakeInfo.Select = MeasureEdgeSelect;
                rake3.RakeInfo.Transition = MeasureEdgeTransition;
                rake4.RoiItem = line4Roi;
                rake4.RakeInfo.Elements = MeasureRakeElements;
                rake4.RakeInfo.Threshold = MeasureThreshold;
                rake4.RakeInfo.Select = MeasureEdgeSelect;
                rake4.RakeInfo.Transition = MeasureEdgeTransition;

                SelectedMeasureDieMarks.CaliperInfo.RakeParams.Add(rake3);
                SelectedMeasureDieMarks.CaliperInfo.RakeParams.Add(rake4);
            }
        }

        [RelayCommand]
        private void TestFindCaliper()
        {

            var topCaliper = SelectedMark.CaliperInfo.GetCaliperInfo();
            if (topCaliper == null)
            {
                return;
            }
            if(CurrentFrameData == null)
            {
                CurrentFrameData = SelectedCamera.GrabOne(3000);
            }
            var top = HalconService.GetMarkeLocal(CurrentFrameData, topCaliper);
        }


        [ObservableProperty]
        private ObservableCollection<DieInfo> _measureDies = new ObservableCollection<DieInfo>();

        [ObservableProperty]
        private DieInfo _selectedMeasureDie;

        [ObservableProperty]
        private ObservableCollection<DieInfo> _referenceDies = new ObservableCollection<DieInfo>();

        [ObservableProperty]
        private DieInfo _relectedReferenceDie;

        [ObservableProperty]
        private Visibility _referenceDiesVisibility;

        [ObservableProperty]
        private ObservableCollection<CoordinatesInfo> _coordinates = new ObservableCollection<CoordinatesInfo>();

        private CoordinatesInfo _selectedCoordinates;
        public CoordinatesInfo SelectedCoordinates
        {
            get => _selectedCoordinates;
            set
            {
                if(value != _selectedCoordinates)
                {
                    SetProperty(ref _selectedCoordinates, value);
                    LoadCoordinates();
                }
            }
        }

        private void LoadCoordinates()
        {

        }


        [RelayCommand]
        private void AddCoordinates()
        {
            string name = "Coordinates";
            for (int i = 0; i <1000; i++)
            {
                name = "Coordinates" + i+1;
                bool isExist = false;
                foreach (var coord in Coordinates)
                {
                    if (coord.Name == name)
                    {

                        isExist = true;
                    }
                }
                if(!isExist)
                {
                    break;
                }
            }
            
            CoordinatesInfo coordinates = new CoordinatesInfo(name);
            Coordinates.Add(coordinates);
        }

        [RelayCommand]
        private void DeleteCoordinates()
        {
            if(SelectedCoordinates == null)
            {
                MessageBox.Show("请先选择一个坐标系！");
                return;
            }
            if (MessageBox.Show($"确定要删除吗{SelectedCoordinates.Name}？", "Tips", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (Coordinates.Count > 0)
                {
                    Coordinates.Remove(SelectedCoordinates);
                }
            }

        }
        #endregion

        #region 公共参数

        [ObservableProperty]
        private bool _isHeightMeasure = true;
        //晶圆图参数
        [ObservableProperty]
        private ObservableCollection<UnitInfo> _unitInfos = new ObservableCollection<UnitInfo>();

        [ObservableProperty]
        private UnitInfo _selectedUnit;

        [ObservableProperty]
        private bool _isEnable;

        [ObservableProperty]
        private bool _isYAxisReflection = false;

        #endregion

        #region 参考点参数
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
        [ObservableProperty]
        private CaliperType _referenceCaliperType;
        
        private EdgeSelect _referenceEdgeSelect;
        public EdgeSelect ReferenceEdgeSelect
        {
            get => _referenceEdgeSelect;
            set
            {
                if (value != _referenceEdgeSelect)
                {
                    SetProperty(ref _referenceEdgeSelect, value);
                }
            }
        }
        private EdgeTransition _referenceEdgeTransition;

        public EdgeTransition ReferenceEdgeTransition
        {
            get => _referenceEdgeTransition;
            set
            {
                if (value != _referenceEdgeTransition)
                {
                    SetProperty(ref _referenceEdgeTransition, value);
                }
            }
        }

        [ObservableProperty]
        private int _referenceRakeElements;

        [ObservableProperty]
        private double _referenceThreshold;
        [ObservableProperty]
        private ObservableCollection<UnitInfo> _referenceUnits = new ObservableCollection<UnitInfo>();

        private UnitInfo _selectedReferenceUnit;

        public UnitInfo SelectedReferenceUnit
        {
            get => _selectedReferenceUnit;
            set
            {
                if(value != _selectedReferenceUnit)
                {
                    _selectedReferenceUnit = value;
                    OnPropertyChanged();
                    if(_selectedReferenceUnit != null)
                    {
                        SetReferenceDieMarks(_selectedReferenceUnit);
                    }
                }
            }
        }
        private void SetReferenceDieMarks(UnitInfo unit)
        {
            ReferenceUnitMarks.Clear();
            if (unit != null)
            {
                if (ReferenceCaliperType == CaliperType.Linear)
                {
                    _selectedReferenceUnit.LeftTopPosition.IsActive = false;
                    _selectedReferenceUnit.RightBottomPosition.IsActive = false;
                    _selectedReferenceUnit.RightTopPosition.IsActive = false;
                    _selectedReferenceUnit.LeftBottomPosition.IsActive = false;
                    if (ReferenceMarkType == MarkType.LeftTopTwoCorner)
                    {
                        _selectedReferenceUnit.LeftTopPosition.IsActive = true;
                        _selectedReferenceUnit.RightBottomPosition.IsActive = true;
                        ReferenceUnitMarks.Add(_selectedReferenceUnit.LeftTopPosition);
                        ReferenceUnitMarks.Add(_selectedReferenceUnit.RightBottomPosition);
                    }
                    else if(ReferenceMarkType == MarkType.RightTopTwoCorner)
                    {
                        _selectedReferenceUnit.RightTopPosition.IsActive = true;
                        _selectedReferenceUnit.LeftBottomPosition.IsActive = true;
                        ReferenceUnitMarks.Add(_selectedReferenceUnit.RightTopPosition);
                        ReferenceUnitMarks.Add(_selectedReferenceUnit.LeftBottomPosition);
                    }
                    else if (ReferenceMarkType == MarkType.FourCorner)
                    {
                        _selectedReferenceUnit.LeftTopPosition.IsActive = true;
                        _selectedReferenceUnit.RightBottomPosition.IsActive = true;
                        _selectedReferenceUnit.RightTopPosition.IsActive = true;
                        _selectedReferenceUnit.LeftBottomPosition.IsActive = true;
                        ReferenceUnitMarks.Add(_selectedReferenceUnit.LeftTopPosition);
                        ReferenceUnitMarks.Add(_selectedReferenceUnit.RightTopPosition);
                        ReferenceUnitMarks.Add(_selectedReferenceUnit.LeftBottomPosition);
                        ReferenceUnitMarks.Add(_selectedReferenceUnit.RightBottomPosition);
                    }
                    else
                    {

                    }

                }
                else
                {
                    //自定义mark尚未配置
                }
            }
            else
            {
                //空unit 清除
            }

        }
        [ObservableProperty]
        private ObservableCollection<MarkPosition> _referenceUnitMarks = new ObservableCollection<MarkPosition>();
        [ObservableProperty]
        private MarkPosition _selectedReferenceUnitMarks;

        #endregion

        #region 测量参数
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
        private bool _isReuseVisionParameter;
        public bool IsReuseVisionParameter
        {
            get => _isReuseVisionParameter;
            set
            {
                if (value != _isReuseVisionParameter)
                {
                    _isReuseVisionParameter = value;
                    OnPropertyChanged();
                    MeasureVisionEnable = !value;
                    SetMeasureVisionParameter(value);
                }
            }
        }
        private void SetMeasureVisionParameter(bool isReuse)
        {
            if(isReuse)
            {
                _measureRakeElements = ReferenceRakeElements;
                _measureThreshold = ReferenceThreshold;
                _measureCaliperType = ReferenceCaliperType;
                _measureEdgeSelect = ReferenceEdgeSelect;
            }
            else
            {

            }
            
        }
        [ObservableProperty]
        private bool _measureVisionEnable = true;

        [ObservableProperty]
        private int _measureRakeElements;



        [ObservableProperty]
        private double _measureThreshold;

        [ObservableProperty]
        private EdgeSelect _measureEdgeSelect;

        [ObservableProperty]
        private EdgeTransition _measureEdgeTransition;

        [ObservableProperty]
        private CaliperType _measureCaliperType;

        [ObservableProperty]
        private bool _isOneDie;

/*
        private ObservableCollection<DieInfo> _measureDies = new ObservableCollection<DieInfo>();
        public ObservableCollection<DieInfo> MeasureDies
        {
            get => _measureDies;
            set
            {
                SetProperty(ref  _measureDies, value);
            }
        }
        private DieInfo _selectedMeasureDie;*/
            /* public DieInfo SelectedMeasureDie
             {
                 get => _selectedMeasureDie;
                 set
                 {
                     if (value != _selectedMeasureDie)
                     {
                         _selectedMeasureDie = value;
                         OnPropertyChanged();
                         if (value != null)
                         {
                             SetMeasureDieMarks(_selectedMeasureDie);
                         }
                         else
                         {
                             MeasureDieMarks.Clear();
                         }
                     }
                 }
             }*/
        private void SetMeasureDieMarks(DieInfo die)
        {
            MeasureDieMarks.Clear();
            if (die != null)
            {
                if(MeasureCaliperType == CaliperType.Linear)
                {
                    die.LeftTopPosition.IsActive = false;
                    die.RightBottomPosition.IsActive = false;
                    die.RightTopPosition.IsActive = false;
                    die.LeftBottomPosition.IsActive = false;

                    if (MeasureMarkType == MarkType.LeftTopTwoCorner)
                    {
                        die.LeftTopPosition.IsActive = true;
                        die.RightBottomPosition.IsActive = true;
                        MeasureDieMarks.Add(die.LeftTopPosition);
                        MeasureDieMarks.Add(die.RightBottomPosition);
                    }
                    else if (MeasureMarkType == MarkType.RightTopTwoCorner)
                    {
                        die.RightTopPosition.IsActive = true;
                        die.LeftBottomPosition.IsActive = true;
                        MeasureDieMarks.Add(die.RightTopPosition);
                        MeasureDieMarks.Add(die.LeftBottomPosition);
                    }
                    else if (MeasureMarkType == MarkType.FourCorner)
                    {
                        die.LeftTopPosition.IsActive = true;
                        die.RightBottomPosition.IsActive = true;
                        die.RightTopPosition.IsActive = true;
                        die.LeftBottomPosition.IsActive = true;
                        MeasureDieMarks.Add(die.LeftTopPosition);
                        MeasureDieMarks.Add(die.RightTopPosition);
                        MeasureDieMarks.Add(die.LeftBottomPosition);
                        MeasureDieMarks.Add(die.RightBottomPosition);
                    }
                }
                else
                {
                    //自定义mark尚未配置

                }
            }
            
        }

        [ObservableProperty]
        private ObservableCollection<MarkPosition> _measureDieMarks = new ObservableCollection<MarkPosition>();

        [ObservableProperty]
        private MarkPosition _selectedMeasureDieMarks;
        #endregion

        #region 选测Unit

        [ObservableProperty]
        private ObservableCollection<UnitInfo> _measureUnits = new ObservableCollection<UnitInfo>();
        [ObservableProperty]
        private UnitInfo _selectedMeasureUnit;
        #endregion

        // private MotionService _motionService;
        public DieShiftEditViewModel()
        {
            Title = "Die shift edit";
        }

        #region 参考点方法
        [RelayCommand]
        private void SetReferenceHeightMeasurePos()
        {
            if (SelectedReferenceUnitMarks == null)
            {
                MessageBox.Show("请先选择Mark点!", "Tips", MessageBoxButton.OK);
                return;
            }


            if (MessageBox.Show("确认是否已经设置了拍照位置?","Tips:",MessageBoxButton.OKCancel) == MessageBoxResult.OK) 
            {

                var nowPos = new Position2D();

                nowPos.X = MotionService.AxisX.GetPosition();
                nowPos.Y = MotionService.AxisY.GetPosition();
     
                var heightMeasureOffset = new Position2D();

                SelectedReferenceUnitMarks.HeightMeasurePos.X = SelectedReferenceUnitMarks.X - nowPos.X;
                SelectedReferenceUnitMarks.HeightMeasurePos.Y = SelectedReferenceUnitMarks.Y - nowPos.Y;
            }


        }
        [RelayCommand]
        private void MoveSelectedUnit()
        {

            if (SelectedUnit == null)
            {
                return;
            }
     
            var pos = new Position();
            pos.X = SelectedUnit.StagePosition.X;
            pos.Y = SelectedUnit.StagePosition.Y;
            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            pos.X = pos.X - waferOffset.X;
            pos.Y = pos.Y - waferOffset.Y;
            var offset = new Position3D();

            offset = SynthesisService.GetOffsetByKey(SelectedCamera.GetKey(), SelectLens.Name,_currentRecipe.WaferMapInfo.WaferMapCameraKey, _currentRecipe.WaferMapInfo.WaferMapLensKey);
            pos.X = pos.X - offset.X;
            pos.Y = pos.Y - offset.Y;
            pos.Z = AxisZ.GetPosition();
           

            var pos3D = new Position3D();
            pos3D.X = pos.X;
            pos3D.Y = pos.Y;
            pos3D.Z = pos.Z;
            MotionService.AxesAbsMove3D(pos3D);
        }

        [RelayCommand]
        private void AddRefenceDie()
        {
            foreach(var unit in ReferenceUnits)
            {
                if(unit == null)
                {
                    ReferenceUnits.Remove(unit);
                    return;
                }
            }
            if(SelectedUnit == null)
            {
                if(MessageBox.Show("请先选择Unit!","Tips",MessageBoxButton.OKCancel) == MessageBoxResult.Cancel)
                {
                    List<UnitInfo> us = new List<UnitInfo>();
                    foreach (var unit in UnitInfos)
                    {
                        if (unit.Row == 8)
                        {
                            us.Add(unit);
                            if (unit.Column == 7 )
                            {
                                ReferenceUnits.Add(unit);
                            } 

                        }

                    }

                }
         
            }
            else
            {
                ReferenceUnits.Add(SelectedUnit);
            }



        }
            
        [RelayCommand]
        private void MoveUnit()
        {
 
            if (SelectedReferenceUnit == null)
            {
                return;
            }
            var pos = new Position();
            pos.X = SelectedReferenceUnit.StagePosition.X;  
            pos.Y = SelectedReferenceUnit.StagePosition.Y;
            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            pos.X = pos.X - waferOffset.X;
            pos.Y = pos.Y - waferOffset.Y;
            var offset = new Position3D();
            offset = SynthesisService.GetOffsetByKey(SelectedCamera.GetKey(), SelectLens.Name, _currentRecipe.WaferMapInfo.WaferMapCameraKey, _currentRecipe.WaferMapInfo.WaferMapLensKey);
         
            pos.X = pos.X - offset.X;
            pos.Y = pos.Y - offset.Y;
      
            var pos3D = new Position3D();
            pos3D.X = pos.X;
            pos3D.Y = pos.Y;
            pos3D.Z = AxisZ.GetPosition();;
            MotionService.AxesAbsMove3D(pos3D);
        }
        [RelayCommand]
        private void MoveReferenceDie()
        {
            if (SelectedReferenceUnit == null)
            {
                return;
            }
            var pos = new Position();
            pos.X = SelectedReferenceUnit.StagePosition.X;
            pos.Y = SelectedReferenceUnit.StagePosition.Y;

            
            //_motionService.AxesAbsMove2D(pos);

            if(SelectedReferenceUnitMarks != null)
            {
                
                if (SelectedCamera.MFTurret.TurretConfig.CurrentLens.Name != SelectedReferenceUnitMarks.LensKey)
                {
                    double offsetX = SelectLens.OffsetX;
                    double offsetY = SelectLens.OffsetY;
                    double offsetZ = SelectLens.OffsetZ;
                }
              
                pos.X = SelectedReferenceUnitMarks.X;
                pos.Y = SelectedReferenceUnitMarks.Y;
                pos.Z = SelectedReferenceUnitMarks.Z;
                MotionService.AxesAbsMove3D(pos);
            }
        }
        [RelayCommand]
        private void MoveMeasureUnit()
        {
            if (SelectedUnit == null)
            {
                return;
            }
            var pos = new Position();
            var offset = SynthesisService.GetOffsetByKey(SelectedCamera.GetKey(), SelectLens.Name, _currentRecipe.WaferMapInfo.WaferMapCameraKey, _currentRecipe.WaferMapInfo.WaferMapLensKey);
            offset = new Position3D();
            pos.X = SelectedUnit.StagePosition.X - offset.X;
            pos.Y = SelectedUnit.StagePosition.Y - offset.Y;
            pos.Z = AxisZ.GetPosition();
            MotionService.AxesAbsMove3D(pos);
        }

        [RelayCommand]
        private void DeleteRefenceDie()
        {
            if (SelectedReferenceUnit == null) {  return; }
            ReferenceUnits.Remove(SelectedReferenceUnit);
        }
        //添加Mark点必须要先创建模板才能添加
        [RelayCommand]
        private void AddDieMark()
        {
            var messageResult = MessageBox.Show("确认mark点前请先创建mark点模板", "Tips:", MessageBoxButton.OKCancel);
            if (messageResult != MessageBoxResult.OK)
            {
                return;
            }

        }

        [RelayCommand]
        private void SetUnitMark()
        {
            if(SelectedReferenceUnitMarks == null)
            {
                MessageBox.Show("请先选择Mark点!","Tips",MessageBoxButton.OK);
                return;
            }
            SelectedReferenceUnitMarks.CameraKey = SelectedCamera.GetKey();
            SelectedReferenceUnitMarks.LensKey = SelectLens.Name;
            //SelectedReferenceUnitMarks.VisionArg.Threshold = ReferenceThreshold;
            //SelectedReferenceUnitMarks.LightValue = ;

            SelectedReferenceUnitMarks.X = MotionService.AxisX.GetPosition();
            SelectedReferenceUnitMarks.Y = MotionService.AxisY.GetPosition();
            SelectedReferenceUnitMarks.Z = MotionService.AxisZ.GetPosition();
            SelectedReferenceUnitMarks.Theta= MotionService.AxisR.GetPosition();

            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            SelectedReferenceUnitMarks.X = SelectedReferenceUnitMarks.X + waferOffset.X;
            SelectedReferenceUnitMarks.Y = SelectedReferenceUnitMarks.Y + waferOffset.Y;
        }
        private Guid unitMarkModel;
        private Guid unitMarkLine1;
        private Guid unitMarkLine2;

        [RelayCommand]
        private void SetUnitMarkModel()
        {
            if (SelectedReferenceUnitMarks == null)
            {
                MessageBox.Show("请先选择Mark点!", "Tips", MessageBoxButton.OK);
                return;
            }
            if (SelectLens == null || SelectedCamera == null)
            {
                MessageBox.Show("请先选择镜头和镜头!", "Tips", MessageBoxButton.OK);
                return;
            }
            CameraService.StopGrabbingAll();
            if (SelectedCamera == null)
            {
                return;
            }
            currentFrameData = CameraService.GetImageByCameraKey(SelectedCamera.GetKey());
            if (currentFrameData.Data == null)
            {
                return;
            }

            unitMarkModel = Guid.NewGuid();
            SendCreateROIMessage(unitMarkModel);

        }
        [RelayCommand]
        private void SetUnitMarkLine1()
        {
            if (SelectedReferenceUnitMarks == null)
            {
                MessageBox.Show("请先选择Mark点!", "Tips", MessageBoxButton.OK);
                return;
            }
            if (SelectLens == null || SelectedCamera == null)
            {
                MessageBox.Show("请先选择镜头和镜头!", "Tips", MessageBoxButton.OK);
                return;
            }
            unitMarkLine1 = Guid.NewGuid();
            SendCreateROIMessage(unitMarkLine1);

        }

        [RelayCommand]
        private void SetUnitMarkLine2()
        {
            if (SelectedReferenceUnitMarks == null)
            {
                MessageBox.Show("请先选择Mark点!", "Tips", MessageBoxButton.OK);
                return;
            }
            if (SelectLens == null || SelectedCamera == null)
            {
                MessageBox.Show("请先选择镜头和镜头!", "Tips", MessageBoxButton.OK);
                return;
            }
            unitMarkLine2 = Guid.NewGuid();
            SendCreateROIMessage(unitMarkLine2);
        }

        #endregion

        #region 测量点方法
        private Guid measureDieMarkModel;
        private Guid measuredieMarkLine1;
        private Guid measuredieMarkLine2;

        [RelayCommand]
        private void AddMeasureDie()
        {
            if(IsOneDie)
            {
                if (MeasureDies.Count > 1)
                {
                    MessageBox.Show("请先删除已添加的测量点!","Tips",MessageBoxButton.OK);
                    return;
                }
            }
            var die = new DieInfo();
            die.Index = MeasureDies.Count;
            MeasureDies.Add(die);


        }
        [RelayCommand]
        private void SetMeasureParaDie()
        {
            if(SelectedMeasureDieMarks != null)
            {
                /*foreach(var measurePara in SelectedMeasureDieMarks.CaliperInfo.RakeParams)
                {
                    measurePara.RakeInfo.Threshold = MeasureThreshold;
                    measurePara.RakeInfo.Elements = MeasureRakeElements;
                }*/
                

            }


        }

        [RelayCommand]
        private void SeReferenceParaDie()
        {
            /*if (SelectedReferenceUnitMarks != null)
            {
                foreach (var measurePara in SelectedReferenceUnitMarks.CaliperInfo.RakeParams)
                {
                    measurePara.RakeInfo.Threshold = ReferenceThreshold;
                    measurePara.RakeInfo.Elements = ReferenceRakeElements;
                }


            }*/


        }
        [RelayCommand]
        private void DeleteMeasureDie()
        {
            if (SelectedMeasureDie == null)
            {
                return;
            }
            if(MessageBox.Show("确认删除吗?","Tips",MessageBoxButton.OKCancel) == MessageBoxResult.OK)
            {
                MeasureDies.Remove(SelectedMeasureDie);
            }
        }

        [RelayCommand]
        private void SetMeasureHeightMeasurePos()
        {
            if (SelectedUnit == null)
            {
                MessageBox.Show("请先在晶粒分布图选择一个unit!", "Tips", MessageBoxButton.OK);
                return;
            }
            if (MessageBox.Show("确认是否已经设置了拍照位置?", "Tips:", MessageBoxButton.OKCancel) == MessageBoxResult.OK)
            {

                var nowPos = new Position2D();

                nowPos.X = MotionService.AxisX.GetPosition();
                nowPos.Y = MotionService.AxisY.GetPosition();

                var heightMeasureOffset = new Position2D();
                //TODO 反向计算减少人为操作失误
                SelectedMeasureDieMarks.HeightMeasurePos.X = _lastMeasureMarkStagePos.X - nowPos.X;
                SelectedMeasureDieMarks.HeightMeasurePos.Y = _lastMeasureMarkStagePos.Y - nowPos.Y;


            }
           
        }
        private Position3D _lastMeasureMarkStagePos= new Position3D();
        [RelayCommand]
        private void SetMeasureMarkPos()
        {
            if(SelectedUnit == null)
            {
                MessageBox.Show("请先在晶粒分布图选择一个unit!", "Tips", MessageBoxButton.OK);
                return;
            }
            if (SelectedMeasureDieMarks == null)
            {
                MessageBox.Show("请先选择量测Mark点!", "Tips", MessageBoxButton.OK);
                return;
            }
            SelectedMeasureDieMarks.CameraKey = SelectedCamera.GetKey();
            SelectedMeasureDieMarks.LensKey = SelectLens.Name;
            SelectedMeasureDieMarks.VisionArg.Threshold = MeasureThreshold;
            //SelectedReferenceUnitMarks.LightValue = ;

            //获取选择unit的坐标
            double uX = SelectedUnit.StagePosition.X;
            double uY = SelectedUnit.StagePosition.Y;
            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            uX = uX - waferOffset.X;
            uY = uY - waferOffset.Y;
            //获取相机镜头偏移量
            var lensOffset = new Position3D();
            lensOffset = SynthesisService.GetOffsetByKey(SelectedCamera.GetKey(), SelectLens.Name,_currentRecipe.WaferMapInfo.WaferMapCameraKey, _currentRecipe.WaferMapInfo.WaferMapLensKey);
            uX = uX - lensOffset.X;
            uY = uY - lensOffset.Y;
            SelectedMeasureDieMarks.X = uX - MotionService.AxisX.GetPosition();
            SelectedMeasureDieMarks.Y = uY - MotionService.AxisY.GetPosition();
            SelectedMeasureDieMarks.Z = MotionService.AxisZ.GetPosition();
            SelectedMeasureDieMarks.Theta = MotionService.AxisR.GetPosition();

            _lastMeasureMarkStagePos.X = MotionService.AxisX.GetPosition(); 
            _lastMeasureMarkStagePos.Y = MotionService.AxisY.GetPosition();
            _lastMeasureMarkStagePos.Z = MotionService.AxisZ.GetPosition();
        }
        [RelayCommand]
        private void SetMeasureMarkModel()
        {
            if (SelectedMeasureDieMarks == null)
            {
                MessageBox.Show("请先选择Mark点!", "Tips", MessageBoxButton.OK);
                return;
            }
            if (SelectLens == null || SelectedCamera == null)
            {
                MessageBox.Show("请先选择镜头和镜头!", "Tips", MessageBoxButton.OK);
                return;
            }
            CameraService.StopGrabbingAll();
            if (SelectedCamera == null)
            {
                return;
            }
            currentFrameData = CameraService.GetImageByCameraKey(SelectedCamera.GetKey());
            if (currentFrameData.Data == null)
            {
                return;
            }

            measureDieMarkModel = Guid.NewGuid();
            SendCreateROIMessage(measureDieMarkModel);
        }
        [RelayCommand]
        private void SetMeasureMarkLine1()
        {
            if (SelectedMeasureDieMarks == null)
            {
                MessageBox.Show("请先选择Mark点!", "Tips", MessageBoxButton.OK);
                return;
            }
            if (SelectLens == null || SelectedCamera == null)
            {
                MessageBox.Show("请先选择镜头和镜头!", "Tips", MessageBoxButton.OK);
                return;
            }
            measuredieMarkLine1 = Guid.NewGuid();
            SendCreateROIMessage(measuredieMarkLine1);
        }
        [RelayCommand]
        private void SetMeasureMarkLine2()
        {
            if (SelectedMeasureDieMarks == null)
            {
                MessageBox.Show("请先选择Mark点!", "Tips", MessageBoxButton.OK);
                return;
            }
            if (SelectLens == null || SelectedCamera == null)
            {
                MessageBox.Show("请先选择镜头和镜头!", "Tips", MessageBoxButton.OK);
                return;
            }
            measuredieMarkLine2 = Guid.NewGuid();
            SendCreateROIMessage(measuredieMarkLine2);
        }

        [RelayCommand]
        private void DeleteDieMark()
        {

        }
        #endregion

        #region 选测Unit方法
        [RelayCommand]
        private void AddMeasureUnit()
        { 
            if(SelectedUnit == null)
            {
                MessageBox.Show("请先在晶粒分布图选择一个unit!","Tips",MessageBoxButton.OK);
            }
            MeasureUnits.Add(SelectedUnit);
        }
        [RelayCommand]
        private void AddAllUnit()
        {
            MeasureUnits.Clear();
            var activeUnits = UnitInfos.Where(x=>x.IsActive == true).ToList();
            foreach(var unit in activeUnits)
            {
                MeasureUnits.Add(unit);
            }

        }

        [RelayCommand]
        private void DeleteAllMeasureUnit()
        {
            if (MessageBox.Show("确认删除吗?", "Tips", MessageBoxButton.OKCancel) == MessageBoxResult.OK)
            {
                MeasureUnits.Clear();

            }
        }

        [RelayCommand]
        private void GrabFind()
        {
            var mark = SelectedMeasureDieMarks;
            if (mark == null)
            {
                return;
            }
            //var img = CameraService.GetImageByCameraKey(mark.CameraKey);
            var img = CurrentFrameData;
            var dir = Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieShift.Name);
            var imgName = $"{DateTime.Now.ToString("yymmdd-hhmmss")}.bmp";
            HObject h_img = new HObject();
            var bottomCaliper = mark.CaliperInfo.GetCaliperInfo();

            if (img != null)
            {
                h_img = img.ToHObject();
            }

            var bottom = HalconService.GetMarkeLocal(h_img, bottomCaliper);
            var bottomIamgePos = new Position2D(bottom.x, bottom.y);
            var stagePos = new Position2D();
            stagePos.X = AxisX.GetPosition();
            stagePos.Y = AxisY.GetPosition();

            var bottomStagePos = OpenCVAlgService.GetTemplatePosOfStage(bottomIamgePos, stagePos, (int)SelectedCamera.Config.Width, (int)SelectedCamera.Config.Height, new Position2D(SelectedCamera.MFTurret.TurretConfig.CurrentPixelSizeX, SelectedCamera.MFTurret.TurretConfig.CurrentPixelSizeY));
            ;
        }

        [RelayCommand]
        private void DeleteMeasureUnit()
        {
            if (SelectedMeasureUnit == null)
            {
                MessageBox.Show("请先在列表中选择一个unit!", "Tips", MessageBoxButton.OK);
            }
            if(MessageBox.Show("确认删除吗?","Tips",MessageBoxButton.OKCancel) == MessageBoxResult.OK)
            {
                MeasureUnits.Remove(SelectedMeasureUnit);
            }

        }

        [RelayCommand]
        private void InvertMeasureUnit()
        {
            _dieShift.MeasureUnits.Clear();
            MeasureUnits.Clear();
            var units = GetInvertMeasureInits();
            foreach (var unit in units)
            {
                MeasureUnits.Add(unit);
            }
            // 批量添加
            _dieShift.MeasureUnits = MeasureUnits.ToList();
            //_dieShift.MeasureUnits.AddRange(MeasureUnits); 
        }

        private List<UnitInfo> GetInvertMeasureInits()
        {
            List<UnitInfo> resUnits = new List<UnitInfo>();
            for (int i = 0; i < _currentRecipe.WaferMapInfo.MapRow; i++)
            {
                List<UnitInfo> unitInfo = new List<UnitInfo>();
                foreach (UnitInfo measureUnit in MeasureUnits)
                {
                    if (measureUnit.Row == i)
                    {
                        unitInfo.Add(measureUnit);
                    }
                }
                //按列翻转，加入list中
                unitInfo.Sort((x, y) => y.Column.CompareTo(x.Column));
                foreach (UnitInfo measureUnit in unitInfo)
                {
                    resUnits.Add(measureUnit);
                }
            }
            return resUnits;
        }

        #endregion

        #region 公共方法
        private void SendCreateROIMessage(Guid guid)
        {
            // Stop grabbing
           // _cameraService.StopGrabbingAll();
           // CurImageSource = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());

            if (SelectedCamera.GetKey() != string.Empty)
            {
              //  CurImageSource = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());
            }

            if (currentFrameData == null)
            {
                return;
            }
            // 创建请求
            var request = new RoiDrawRequest
            {
                RequestId = guid,
                RoiType = RoiType.RotatedRectangle,
                Color = "Red",
            };

            //uIMutualService.RequestDrawRoi(request);
        }
       
        private void ResloveRoi(object recipient, RoiDrawCompletedMessage message)
        {
            if (!message.Value.Success)
            {
                return;
            }
            MarkPosition markPosition = new MarkPosition();
            bool isUnitMark = false;
            if (message.Value.RequestId == unitMarkModel ||  message.Value.RequestId == unitMarkLine1 || message.Value.RequestId == unitMarkLine2)
            {
                markPosition = SelectedReferenceUnitMarks;
                isUnitMark = true;
            }
            else if(message.Value.RequestId == measureDieMarkModel || message.Value.RequestId == measuredieMarkLine1 || message.Value.RequestId == measuredieMarkLine2)
            {
                isUnitMark = false;
            }
            else
            {
                return;
            }
            RoiItem roi = message.Value.RoiItem;

            var rect = roi.Region;
            double imgPosx = 0, imgPosy = 0;
            
            string dir = "";
            if (isUnitMark)
            {
                int i = 1;
                foreach(var u in UnitInfos)
                {
                    u.Id = i;
                    i++;
                }
                dir = Path.Combine(_currentRecipe.RecipeAttachmentPath, _dieShift.Name, _dieShift.ReferenceUnitsSaveName,SelectedReferenceUnit.Id.ToString());
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                if (message.Value.RequestId == unitMarkModel)
                {
                    string imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieShift.Name, _dieShift.ReferenceUnitsSaveName, SelectedReferenceUnit.Id.ToString(),"ModelImage.bmp");
                    string tempelateSavePath = Path.Combine(dir, SelectedReferenceUnitMarks.Name + ".shm");
                    string imgDir = Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieShift.Name, _dieShift.ReferenceUnitsSaveName, SelectedReferenceUnit.Id.ToString());
                    if (!Directory.Exists(imgDir))
                    {
                        Directory.CreateDirectory(imgDir);
                    }
                    currentFrameData.ToBitmap().Save(imgPath, ImageFormat.Bmp);

                    if (HalconService.CreateShapeModel(imgPath, tempelateSavePath, rect))
                    {
                        /*SelectedReferenceUnitMarks.CaliperInfo.ToolType = ReferenceCaliperType;
                        SelectedReferenceUnitMarks.CaliperInfo.ShapeModeHandlePath = tempelateSavePath;
                        SelectedReferenceUnitMarks.CaliperInfo.ShapeModeRoi = roi;*/
                    }
                }
                else if(message.Value.RequestId == unitMarkLine1)
                {
                    RakeParam rakeParams = new RakeParam();
                    rakeParams.RoiItem = roi;
                    rakeParams.RakeInfo.Elements = ReferenceRakeElements;
                    rakeParams.RakeInfo.Threshold = ReferenceThreshold;
                    rakeParams.RakeInfo.Select = ReferenceEdgeSelect;
                    rakeParams.RakeInfo.Transition = ReferenceEdgeTransition;
                    /*if(SelectedReferenceUnitMarks.CaliperInfo.RakeParams.Count > 0)
                    {
                        SelectedReferenceUnitMarks.CaliperInfo.RakeParams[0]= rakeParams ;
                    }
                    else
                    {
                        SelectedReferenceUnitMarks.CaliperInfo.RakeParams.Add(rakeParams);
                    }*/
                }
                else if(message.Value.RequestId == unitMarkLine2)
                {
                    RakeParam rakeParams = new RakeParam();
                    rakeParams.RoiItem = roi;
                    rakeParams.RakeInfo.Elements = ReferenceRakeElements;
                    rakeParams.RakeInfo.Threshold = ReferenceThreshold;
                    rakeParams.RakeInfo.Select = ReferenceEdgeSelect;
                    rakeParams.RakeInfo.Transition = ReferenceEdgeTransition;
                    /*if (SelectedReferenceUnitMarks.CaliperInfo.RakeParams.Count > 1)
                    {
                        SelectedReferenceUnitMarks.CaliperInfo.RakeParams[1] = rakeParams;
                    }
                    else if(SelectedReferenceUnitMarks.CaliperInfo.RakeParams.Count == 1)
                    {
                        SelectedReferenceUnitMarks.CaliperInfo.RakeParams.Add(rakeParams);
                    }
                    else
                    {
                        if(SelectedReferenceUnitMarks.CaliperInfo.RakeParams.Count >2)
                        {

                        }
                        var line1 = new RakeParam();
                        SelectedReferenceUnitMarks.CaliperInfo.RakeParams.Add(line1);
                        SelectedReferenceUnitMarks.CaliperInfo.RakeParams.Add(rakeParams);
                    }*/
                }
            }
            else
            {
                dir = Path.Combine(_currentRecipe.RecipeAttachmentPath, _dieShift.Name, _dieShift.MeasureDiesSaveName,SelectedMeasureDie.Index.ToString());
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
     
                if (message.Value.RequestId == measureDieMarkModel)
                {
                    string imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieShift.Name, _dieShift.MeasureDiesSaveName, SelectedMeasureDie.Index.ToString(), "ModelImage.bmp");
                    string tempelateSavePath = Path.Combine(dir, SelectedMeasureDieMarks.Name + ".shm");
                    string imgDir = Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieShift.Name, _dieShift.MeasureDiesSaveName, SelectedMeasureDie.Index.ToString());

                    if (!Directory.Exists(imgDir))
                    {
                        Directory.CreateDirectory(imgDir);
                    }
                    currentFrameData.ToBitmap().Save(imgPath, ImageFormat.Bmp);
                    if (HalconService.CreateShapeModel(imgPath, tempelateSavePath, rect))
                    {
                        /*SelectedMeasureDieMarks.CaliperInfo.IsShapeMode = true;
                        SelectedMeasureDieMarks.CaliperInfo.ToolType = MeasureCaliperType;
                        SelectedMeasureDieMarks.CaliperInfo.ShapeModeHandlePath = tempelateSavePath;
                        SelectedMeasureDieMarks.CaliperInfo.ShapeModeRoi = roi;*/
                    }
                }
                else if (message.Value.RequestId == measuredieMarkLine1)
                {
                    RakeParam rakeParams = new RakeParam();
                    rakeParams.RoiItem = roi;
                    rakeParams.RakeInfo.Elements = MeasureRakeElements;
                    rakeParams.RakeInfo.Threshold = MeasureThreshold;
                    rakeParams.RakeInfo.Select = MeasureEdgeSelect;
                    rakeParams.RakeInfo.Transition = MeasureEdgeTransition;
                    /*if (SelectedMeasureDieMarks.CaliperInfo.RakeParams.Count > 0)
                    {
                        SelectedMeasureDieMarks.CaliperInfo.RakeParams[0] = rakeParams;
                    }
                    else
                    {
                        SelectedMeasureDieMarks.CaliperInfo.RakeParams.Add(rakeParams);
                    }*/
                }
                else if (message.Value.RequestId == measuredieMarkLine2)
                {
                    RakeParam rakeParams = new RakeParam();
                    rakeParams.RoiItem = roi;
                    rakeParams.RakeInfo.Elements = MeasureRakeElements;
                    rakeParams.RakeInfo.Threshold = MeasureThreshold;
                    rakeParams.RakeInfo.Select = MeasureEdgeSelect;
                    rakeParams.RakeInfo.Transition = MeasureEdgeTransition;
                    /*if (SelectedMeasureDieMarks.CaliperInfo.RakeParams.Count > 1)
                    {
                        SelectedMeasureDieMarks.CaliperInfo.RakeParams[1] = rakeParams;
                    }
                    else if (SelectedMeasureDieMarks.CaliperInfo.RakeParams.Count == 1)
                    {
                        SelectedMeasureDieMarks.CaliperInfo.RakeParams.Add(rakeParams);
                    }
                    else
                    {
                        if (SelectedMeasureDieMarks.CaliperInfo.RakeParams.Count > 2)
                        {

                        }
                        var line1 = new RakeParam();
                        SelectedMeasureDieMarks.CaliperInfo.RakeParams.Add(line1);
                        SelectedMeasureDieMarks.CaliperInfo.RakeParams.Add(rakeParams);
                    }*/
                }
            }
        }
  
       
        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _dieShift = recipeModule as DieShift;
            if (_dieShift == null || recipe == null)
                return;

            if (recipe.DieShift == _dieShift)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("DieShiftViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
     
            CameraService = NavContainer.NavService.Services?.GetService<ICameraService>();
            MotionService = NavContainer.NavService.Services?.GetService<IMotionService>();

            CameraKeys.Clear();
            foreach (var camera in CameraService.GetCameraKeys())
            {
                CameraKeys.Add(camera);
            }

            AxisX = MotionService?.AxisX;
            AxisY = MotionService?.AxisY;
            AxisZ = MotionService?.AxisZ;
            AxisR = MotionService?.AxisR;
            IsEnable = _dieShift.IsEnable;
            ReferenceMarkType = _dieShift.ReferenceMarkType;
            MeasureMarkType = _dieShift.MeasureMarkType;
            IsOneDie = _dieShift.IsOneDie;
            IsHeightMeasure = _dieShift.IsHeightMeasure;
            IsYAxisReflection = _dieShift.IsYAxisReflection;
            if (_dieShift.ReferenceUnits != null)
            {
                foreach (var unit in _dieShift.ReferenceUnits)
                {
                    ReferenceUnits.Add(unit);
                }
            }

            var unitd = ReferenceUnits.FirstOrDefault();
            if (unitd != null)
            {
                /*if(unitd.LeftTopPosition.CaliperInfo.RakeParams.Count>0)
                {
                    ReferenceRakeElements = unitd.LeftTopPosition.CaliperInfo.RakeParams.FirstOrDefault().RakeInfo.Elements;
                    ReferenceThreshold = unitd.LeftTopPosition.CaliperInfo.RakeParams.FirstOrDefault().RakeInfo.Threshold;
                    ReferenceEdgeSelect = unitd.LeftTopPosition.CaliperInfo.RakeParams.FirstOrDefault().RakeInfo.Select;
                    ReferenceEdgeTransition = unitd.LeftTopPosition.CaliperInfo.RakeParams.FirstOrDefault().RakeInfo.Transition;
                }
                ReferenceCaliperType = unitd.LeftTopPosition.CaliperInfo.ToolType;*/
                
            }
            if(_dieShift.MeasureDies != null)
            {
                foreach (var die in _dieShift.MeasureDies)
                {
                    MeasureDies.Add(die);
                }
            }
            
            var died = MeasureDies.FirstOrDefault();
            if (died != null)
            {
                /*if (died.LeftTopPosition.CaliperInfo.RakeParams.Count > 0)
                {
                    MeasureRakeElements = died.LeftTopPosition.CaliperInfo.RakeParams.FirstOrDefault().RakeInfo.Elements;
                    MeasureThreshold = died.LeftTopPosition.CaliperInfo.RakeParams.FirstOrDefault().RakeInfo.Threshold;
                    MeasureEdgeSelect = died.LeftTopPosition.CaliperInfo.RakeParams.FirstOrDefault().RakeInfo.Select;
                    MeasureEdgeTransition = died.LeftTopPosition.CaliperInfo.RakeParams.FirstOrDefault().RakeInfo.Transition;
                }
                MeasureCaliperType = died.LeftTopPosition.CaliperInfo.ToolType;*/
                
            }
            ObservableCollection<UnitInfo> units = new ObservableCollection<UnitInfo>();
            foreach(var unit in _currentRecipe.WaferMapInfo.UnitInfos)
            {
                foreach(var u in unit)
                {
                    units.Add(u);
                }
            }
            UnitInfos = units;

            if(_dieShift.MeasureUnits != null)
            {
                foreach(var unit in _dieShift.MeasureUnits)
                {
                    MeasureUnits.Add(unit);
                }
            }

            //WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage, string>(this, Commons.TOKEN_DRAW_ROI_COMPLETED, ResloveRoi);
        }
        public bool SaveRecipeData()
        {
            if (_currentRecipe == null)
            {
                LogService.Error("DieShiftEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            try
            {
                _dieShift.ReferenceUnits = ReferenceUnits.ToList();
                _dieShift.MeasureDies = MeasureDies.ToList();
                _dieShift.MeasureUnits = MeasureUnits.ToList();
                _dieShift.IsEnable = IsEnable;
                _dieShift.IsOneDie = IsOneDie;
                _dieShift.ReferenceMarkType = ReferenceMarkType;
                _dieShift.MeasureMarkType = MeasureMarkType;
                _dieShift.IsHeightMeasure = IsHeightMeasure;
                _dieShift.IsYAxisReflection = IsYAxisReflection;

                //_dieShift.ShiftRange = ra
                SaveRecipeDataEvent?.Invoke(_currentRecipe);
            }
            catch (Exception ex)
            {

            }

            return true;
        }

        public bool RunTeach()
        {
            for(int i = 0;i<TestCycleTimes;i++)
            {
                var referenceDies = _currentRecipe.DieShift.Run(_currentRecipe);
                Thread.Sleep(1000);
            }

            return true;
        }
        public bool CancelTeach()
        {
            _currentRecipe.DieShift.Cancel();
            TestCycleTimes = 1;
            return true;
        }

        [RelayCommand]
        private void TestRuler()
        {
            if(SelectedCamera== null || ReferenceUnits.Count <1)
            {
                return;
            }
            var unit = SelectedReferenceUnit;
            var topPos = new MarkPosition();
            var buttomPos = new MarkPosition();
            if (ReferenceMarkType == MarkType.LeftTopTwoCorner)
            {
                topPos = unit.LeftTopPosition;
                buttomPos = unit.RightBottomPosition;
            }
            else if(ReferenceMarkType == MarkType.RightTopTwoCorner)
            {
                topPos = unit.RightTopPosition;
                buttomPos = unit.LeftBottomPosition;
            }
            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            var topChangedPos =  new Position3D();
            var bottomChangedPos =  new Position3D();

            topChangedPos.X = topPos.X - waferOffset.X;
            topChangedPos.Y = topPos.Y - waferOffset.Y;
            topChangedPos.Z = topPos.Z;


            bottomChangedPos.X = buttomPos.X - waferOffset.X;
            bottomChangedPos.Y = buttomPos.Y - waferOffset.Y;
            bottomChangedPos.Z = buttomPos.Z;

            MotionService.AxesAbsMove3D(topChangedPos);

            currentFrameData = CameraService.GetImageByCameraKey(SelectedCamera.GetKey());
            string dir = Path.Combine(_currentRecipe.RecipeRunningDirPath, "RunningIamges");
            if(!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            string imageName = DateTime.Now.ToString("yyyyMMdd_HH_mm_ss")+".bmp";
            string imagePath = Path.Combine(dir, imageName);
            currentFrameData.ToBitmap().Save(imagePath,ImageFormat.Bmp);
            HObject ho_Image = new HObject();
            ho_Image.Dispose();
            HOperatorSet.ReadImage(out ho_Image, imagePath);
            var topCaliper = topPos.CaliperInfo.GetCaliperInfo();
            if(topCaliper == null)
            {
                return;  
            }
            var top = HalconService.GetMarkeLocal(ho_Image, topCaliper);
            //HOperatorSet.GenCrossContourXld(out HObject cross, top.y, top.x, 10, 0.5);
            if(top == (double.NaN, double.NaN))
            {
                return;
            }
            var topCameraKey = topPos.CameraKey;
            var topLensKey = topPos.LensKey;
            var scale =CameraService.GetPixelEquivalentByCameraAndLens(topCameraKey, topLensKey);
            var topIamgePos = new Position2D(top.x, top.y);
            var scale1 = new Position2D(scale.X, scale.Y);
            var cameraWidth = CameraService.GetCamera(topCameraKey).Config.Width;
            var cameraHeight = CameraService.GetCamera(topCameraKey).Config.Height;
            var topStagePos = OpenCVAlgService.GetTemplatePosOfStage(topIamgePos, topPos, (int)cameraWidth, (int)cameraHeight, scale1);

            MotionService.AxesAbsMove3D(bottomChangedPos);
            currentFrameData = CameraService.GetImageByCameraKey(SelectedCamera.GetKey());
            imageName = DateTime.Now.ToString("yyyyMMdd_HH_mm_ss") + ".bmp";
            imagePath = Path.Combine(dir, imageName);
            currentFrameData.ToBitmap().Save(imagePath, ImageFormat.Bmp);
            var h_bottom = new HObject();
            h_bottom.Dispose();
            HOperatorSet.ReadImage(out h_bottom, imagePath);
            var bottomCaliper = buttomPos.CaliperInfo.GetCaliperInfo();
            var bottom = HalconService.GetMarkeLocal(h_bottom, bottomCaliper);
            //HOperatorSet.GenCrossContourXld(out  cross, bottom.y, bottom.x, 10, 0.5);
            var bottomIamgePos = new Position2D(bottom.x, bottom.y);

            var bottomStagePos = OpenCVAlgService.GetTemplatePosOfStage(bottomIamgePos, buttomPos, (int)cameraWidth, (int)cameraHeight, scale1);
            ;
            var center = new Position2D();
            if(ReferenceMarkType == MarkType.LeftTopTwoCorner)
            {
                center  = new Position2D(topStagePos.X + (bottomStagePos.X - topStagePos.X) / 2, topStagePos.Y + (bottomStagePos.Y - topStagePos.Y) / 2);
            }
            else if(ReferenceMarkType == MarkType.RightTopTwoCorner)
            {
                center = new Position2D((topStagePos.X - bottomStagePos.X) / 2 + bottomStagePos.X, (bottomStagePos.Y - topStagePos.Y) / 2 + topStagePos.Y);
            }

            ;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            SaveRecipeData();
            base.UnLoadedView();
        }
        #endregion
        [ObservableProperty]
        private ObservableCollection<Position2D> runningMarks = new ObservableCollection<Position2D>();
        [ObservableProperty]
        private Position2D runningMark;

        [ObservableProperty]
        private int _testCycleTimes= 1;

        [RelayCommand]
        private void LoadRunningMark()
        {
            runningMarks.Clear();
            var path = _dieShift.GetRunningMarksPath();
            var path1 = "D:\\AB1Config\\RunningTimes\\Job\\t0107YR\\DieShift\\26_01_08_13_36_04\\marks.json";
            var marks= JsonSerializerHelper.DeserializeFromFile<Position2D>(path1);
            foreach(var mark in marks)
            {
                runningMarks.Add(mark);
            }
        }
        [RelayCommand]
        private void MoveRunningMark()
        {
            if(runningMark.X == 0)
            {

            }
            else
            {
                MotionService.AxesAbsMove2D(runningMark);

            }
        }
        [RelayCommand]
        private void GrabAllMark()
        {
            // var savePath = SelectFolderWithForms();
            var savePath = "C:\\Users\\Admin\\Desktop\\正反测试\\反\\mark图";
            int i = 0;
            foreach (var mark in runningMarks)
            {
                if (mark != null)
                {
                    if (mark.X == 0)
                    {

                    }
                    else
                    {
                        try
                        {
                            MotionService.AxesAbsMove2D(mark);
                            var img = CameraService.GetImageByCameraKey(SelectedCamera.GetKey());
                            var imgName = $"{i}-{mark.X}-{mark.Y}.bmp";
                            var path = Path.Combine(savePath, imgName);
                            img.ToBitmap().Save(path, ImageFormat.Bmp);
                        }
                        catch (Exception ex)
                        {

                        }

                    }
                }
                i++;
            }

        }
        [RelayCommand]
        private void MoveNextRunningMark()
        {
            int i = 0;
            int index = 0;
            foreach (var mark in runningMarks)
            {
                if (mark == runningMark)
                {
                    index = i + 1;
                }
                i++;
            }
            runningMark = runningMarks[index];
            LoadRunningMark();
        }

        public string SelectFolderWithForms()
        {
            var dlg = new OpenFolderDialog();
            if(dlg.ShowDialog() == true)
            {
                return dlg.FolderName;
             
            }
            else
            {
                return string.Empty;
            }
        }
    }
}
