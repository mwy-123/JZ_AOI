using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using HalconDotNet;
using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.CameraDebugCali;
using JZNB.AOI.Controls.Views.Recipe;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Recipe.DieShiftModule.Service;
using JZNB.AOI.Recipe.DieShiftModule.Views;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using JZNB.AOI.ViewTool.View;
using JZNB.AOI.ViewTool.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using OpenCvSharp;
using SkiaSharp;
using SqlSugar;
using System.Collections.ObjectModel;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MessageBox = System.Windows.MessageBox;
using Rect = System.Windows.Rect;


namespace JZNB.AOI.Recipe.DieShiftModule.ViewModel
{
    public partial class DieShiftEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private DieShift _dieShift;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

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
        #region Select mark

        [ObservableProperty]
        private ObservableCollection< ImageRect> roiCollection = new ObservableCollection<ImageRect>();

        [ObservableProperty]
        private IHeightMeasureSensorService _heightMeasureSensorService;

        [ObservableProperty]
        private BitmapImage sourceImage;

        [RelayCommand]
        private void TestAddMark()
        {
            var c = Rectangles.FirstOrDefault().Center;
            var cd = new Position2D(c.X / _imageScaleWidth, c.Y/_imageScaleHeight); 
            ImageRectangle rect = new ImageRectangle(300,300,300,0,"mark2");
            Rectangles.Add(rect);
           // Rectangles.Clear();


        }


        [ObservableProperty]
        private ImageSource _unitImageSource;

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
                        SelectedLensKey = LensKeys.FirstOrDefault();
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
        [ObservableProperty]
        private ObservableCollection<HeightMeasureOffsetInfo> _heightMeasureBases = new ObservableCollection<HeightMeasureOffsetInfo>();
        private MarkPosition _selectedMark;
        public MarkPosition SelectedMark
        {
            get => _selectedMark;
            set
            {
                if(value != _selectedMark)
                {
                    SetProperty(ref _selectedMark, value);
                    if(value != null)
                    {
                        var rect = Rectangles.Where(x => x.Name == _selectedMark.Name).FirstOrDefault();
                        if (rect != null && rect != SelectedMarkRect)
                        {
                            SelectedMarkRect = rect;
                        }
                        if (_selectedMark.CaliperNumber == CaliperNumber.One)
                        {
                            SetCaliper2Enable = false;
                        }
                        else
                        {
                            SetCaliper2Enable = true;
                        }
                        if(_selectedMark.IsUseShapeModel)
                        {
                            SelectedMarkFindArg = _selectedMark.FindShapeModelArg;
                        }
                        else
                        {
                            SelectedMarkFindArg = _selectedMark.FindNCCModelArg;
                        }

                        SelectedLensKey = _selectedMark.LensKey;
                        SelectedCameraKey = _selectedMark.CameraKey;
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
                    _selectedMarkRect = value;
                    OnPropertyChanged();
          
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
            SourceImage = bitmap ;
            double width = bitmap.PixelWidth;
            double height = bitmap.PixelHeight;
            double actualWidth = bitmap.Width;
            double actualHeight = bitmap.Height;
            _imageScaleWidth = actualWidth/ width;
            _imageScaleHeight = actualHeight / height;
            ;
        }
        private double _imageScaleWidth = 1;
        private double _imageScaleHeight = 1;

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

     
            // 获取Unit位置
            var cr = _currentRecipe.WaferUnitInfo.TemplateUnitRowColumn;
            
            var templateUnit = _currentRecipe.WaferMapInfo.GetUnitByRowCol(cr);
            if(templateUnit == null)
            {
                LogService.Error($"模板Unit没有查询到: {cr}", "DieShiftEdit");
                mat.Dispose();
                return;
            }
            var unitCentre = new Position2D();
            unitCentre.X = templateUnit.StagePosition.X;
            unitCentre.Y = templateUnit.StagePosition.Y;

            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            unitCentre.X = unitCentre.X + waferOffset.X;
            unitCentre.Y = unitCentre.Y + waferOffset.Y;
           
            foreach (var rect in Rectangles)
            {
                var rectPos = new Position2D(rect.Center.X, rect.Center.Y);
                rectPos.X = rectPos.X / _imageScaleWidth;
                rectPos.Y = rectPos.Y / _imageScaleHeight;
                var markStagePos = new Position2D();
                if (HalconService.TileImgTrans(mat, rectPos.Y, rectPos.X, out double y, out double x))
                {
                    markStagePos.X = x;
                    markStagePos.Y = y;
                    //markStagePos.X = markStagePos.X + waferOffset.X;
                    //markStagePos.Y = markStagePos.Y + waferOffset.Y;
                    var mark = UnitAllMarks.Where(x => x.Name == rect.Name).FirstOrDefault();
                    if (mark != null)
                    {
                        var lensOffset = new Position3D();
                 
                        //获取相机镜头偏移量
                        lensOffset = SynthesisService.GetOffsetByKey(mark.CameraKey, mark.LensKey, _currentRecipe.WaferUnitInfo.UnitImageCameraKey, _currentRecipe.WaferUnitInfo.UnitImageLensKey);
                        markStagePos.X =  markStagePos.X - lensOffset.X;
                        markStagePos.Y = markStagePos.Y - lensOffset.Y;

                        var waferLensOffset = SynthesisService.GetOffsetByKey(mark.CameraKey, mark.LensKey, _currentRecipe.WaferMapInfo.WaferMapCameraKey, _currentRecipe.WaferMapInfo.WaferMapLensKey); ;
                        var unitPosCopy = new Position2D();
                        unitPosCopy.X = unitCentre.X - waferLensOffset.X;
                        unitPosCopy.Y = unitCentre.Y - waferLensOffset.Y;

                        //取相对位置 Unit中心 减去当前Mark位置
                        mark.X = unitPosCopy.X - markStagePos.X;
                        mark.Y = unitPosCopy.Y - markStagePos.Y;
                        mark.Z = _currentRecipe.WaferUnitInfo.GrabUnitZPosition + lensOffset.Z;
                    }
                }
                else
                {
                    LogService.Error($"Mat位置转换失败: {matPath}", "DieShiftEdit");
                    continue;
                }
            }
            mat.Dispose();
        }

        [RelayCommand]
        private void CreateROIForMark()
        {
            if(SelectedMark == null)
            {
                MessageBox.Show("请选择一个Mark");
                return;
            }
            if (SelectedMark.Name == string .Empty)
            {
                MessageBox.Show("请为Mark命名");
            }
            string roiName = SelectedMark.Name;
            bool isExist = false;
            for(int i = 0; i < Rectangles.Count; i++)
            {
                if(Rectangles[i].Name == roiName)
                {
                    isExist = true;
                    break;
                }
            }
            if(isExist)
            {
                MessageBox.Show("该ROI已存在");
                return;
            }
            else
            {
                var rect = CreateImageRectangle(roiName);
            }
        }

        [RelayCommand]
        private void AddMark()
        {
            string markName = "Mark" + UnitAllMarks.Count;
            var rect = CreateImageRectangle(markName);
            Rectangles.Add(rect);
            var mark = new MarkPosition()
            {
                Name = markName,
                CameraKey = SelectedCameraKey,
                LensKey = SelectedLensKey,
                IsActive = true,
            };
            UnitAllMarks.Add(mark);


        }

        private ImageRectangle CreateImageRectangle(string rectName)
        {
            ImageRectangle rect = null;
            //获取拼图的缩放比例
            double imageScale = _currentRecipe.WaferUnitInfo.TilUnitImageScale;
            //获取拼图的像素当量
            var imageLensScale = new Position2D();
            var cameraScale = new Position2D();
            try
            {
                var scale = CameraService.GetPixelEquivalentByCameraAndLens(_currentRecipe.WaferUnitInfo.UnitImageCameraKey, _currentRecipe.WaferUnitInfo.UnitImageLensKey);
                var selectedCameraKeyScale = CameraService.GetPixelEquivalentByCameraAndLens(SelectedCameraKey, SelectedLensKey);
                imageLensScale.X= scale.X;
                imageLensScale.Y= scale.Y;
                cameraScale.X = selectedCameraKeyScale.X;
                cameraScale.Y = selectedCameraKeyScale.Y;
            }
            catch
            {
                imageLensScale.X = 0.00034;
                imageLensScale.Y = 0.00034;
                cameraScale.X = 0.00034;
                cameraScale.Y = 0.00034;
            }
            var cameraSize = new Position2D();
            try
            {
                cameraSize = new Position2D(CameraService.GetCamera(SelectedCameraKey).Config.Width, CameraService.GetCamera(SelectedCameraKey).Config.Height);

            }
            catch
            {
                cameraSize.X = 2448;
                cameraSize.Y = 2048;
            }

            //获取该Mark像素当量

            //获取等相机比例下视野像素大小
            var rectSize = new Position2D(cameraSize.X * imageScale, cameraSize.Y * imageScale);
            //换算镜头比例
            var lensScale = new Position2D(cameraScale.X / imageLensScale.X, cameraScale.Y / imageLensScale.Y);
            rectSize.X = rectSize.X * lensScale.X * _imageScaleWidth;
            rectSize.Y = rectSize.Y * lensScale.Y * _imageScaleHeight; 
            // 确保在图像范围内
            double x = rectSize.X;
            double y = rectSize.Y;
            rect = new ImageRectangle(
                x: x,
                y: y,
                width: rectSize.X,
                height: rectSize.Y,
                name: rectName
            );
            return rect;
        }

        [RelayCommand]
        private void DeleteMark()
        {
            if(SelectedMark == null)
            {
                MessageBox.Show("请先选择一个mark点", "Tips:");
                return;
            }
            if (MessageBox.Show($"确定要删除{SelectedMark.Name}吗？", "提示", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                ImageRectangle selectedRect = null;
                foreach(var rect in Rectangles)
                {
                    if (rect.Name == SelectedMark.Name)
                    {
                        selectedRect = rect;
                        break;
                    }
                }
                if(selectedRect != null)
                {
                    Rectangles.Remove(selectedRect);
                }
                else
                {
                    LogService.Error($"未找到{SelectedMark.Name} Rect", "DieShiftEdit");
                }
                UnitAllMarks.Remove(SelectedMark);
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
            if (ROILayers != null)
            {
                ROILayers.ClearROIs();

            }
            var unitCentre = new Position2D();
            unitCentre.X =  templateUnit.StagePosition.X;
            unitCentre.Y = templateUnit.StagePosition.Y;

            var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
            unitCentre.X = unitCentre.X + waferOffset.X;
            unitCentre.Y = unitCentre.Y + waferOffset.Y;

            //加上镜头偏移
            var waferLensOffset = SynthesisService.GetOffsetByKey(SelectedMark.CameraKey, SelectedMark.LensKey, _currentRecipe.WaferMapInfo.WaferMapCameraKey, _currentRecipe.WaferMapInfo.WaferMapLensKey); ;
            var unitPosCopy = new Position2D();
            unitPosCopy.X = unitCentre.X - waferLensOffset.X;
            unitPosCopy.Y = unitCentre.Y - waferLensOffset.Y;


            var movePos = new Position3D();
            movePos.X = unitPosCopy.X - SelectedMark.X;
            movePos.Y = unitPosCopy.Y - SelectedMark.Y;
            movePos.Z = SelectedMark.Z;
            /*if(!SynthesisService.ChangeLens(SelectedMark.CameraKey, SelectedMark.LensKey))
            {
                LogService.Error($"切换镜头失败: {SelectedMark.CameraKey} {SelectedMark.LensKey}", "DieShiftEdit");
                return;
            }*/
            //以当前的位置测高拍照
            var offsetInfo = SelectedMark.HeightMeasureOffset;
            if(offsetInfo == null)
            {
                if (MessageBox.Show("该mark没有配置测高基准值，是否用默认高度拍照？","Warnning:",MessageBoxButton.YesNo) == MessageBoxResult.No)
                {
                    return;
                }

            }

            var heightPos = new Position3D(movePos.X - offsetInfo.Offset.X, movePos.Y - offsetInfo.Offset.Y, offsetInfo.MeasureHeight);
            MotionService.AxesAbsMove3D(heightPos);
            var res =_heightMeasureSensorService.StartOneAcquisition();
            movePos.Z = offsetInfo.MeasureHeight + offsetInfo.Offset.Z + (offsetInfo.BaseValue - res.measureValue) / 1000;
            MotionService.AxesAbsMove3D(movePos);
            CurrentFrameData = CameraService.GetImageByCameraKey(SelectedMark.CameraKey);

            if(CurrentFrameData == null)
            {
                LogService.Error($"移动轴抓取图像失败: {movePos}", "DieShiftEdit");
            }

        }

        [ObservableProperty]
        private EdgeSelect _edgeSelect;

        [ObservableProperty]
        private EdgeTransition _edgeTransition;

        [ObservableProperty]
        private int _markRakeElements;
        [ObservableProperty]
        private double _markThreshold;
        [ObservableProperty]
        private CaliperType _markCaliperType;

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
            string imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieShift.Name, SelectedMark.Name + ".bmp");

            //var dir = Directory.GetDirectories(tempelateSavePath);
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
            var line1Roi = GetROIByName(line1RoiName);
            var line2Roi = GetROIByName(line2RoiName);
            var line3Roi = GetROIByName(line3RoiName);
            var line4Roi = GetROIByName(line4RoiName);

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
            SelectedMark.CaliperInfo.ToolType = MarkCaliperType;
            SelectedMark.CaliperInfo.ShapeModeHandlePath = tempelateSavePath;
            SelectedMark.CaliperInfo.ShapeModeRoi = modelRoi;
            if (line1Roi == null || line2Roi == null)
            {
                LogService.Error($"{line1Roi}/{line2Roi}不存在", "DieShiftEdit");
                return;
            }
            RakeParam rake1 = new RakeParam();
            RakeParam rake2 = new RakeParam();
            rake1.RoiItem = line1Roi;
            rake1.RakeInfo.Elements = MarkRakeElements;
            rake1.RakeInfo.Threshold = MarkThreshold;
            rake1.RakeInfo.Select = EdgeSelect;
            rake1.RakeInfo.Transition = EdgeTransition;
            rake2.RoiItem = line2Roi;
            rake2.RakeInfo.Elements = MarkRakeElements;
            rake2.RakeInfo.Threshold = MarkThreshold;
            rake2.RakeInfo.Select = EdgeSelect;
            rake2.RakeInfo.Transition = EdgeTransition;

            SelectedMark.CaliperInfo.RakeParams.Clear();
            SelectedMark.CaliperInfo.RakeParams.Add(rake1);
            SelectedMark.CaliperInfo.RakeParams.Add(rake2);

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
                rake3.RakeInfo.Elements = MarkRakeElements;
                rake3.RakeInfo.Threshold = MarkThreshold;
                rake3.RakeInfo.Select = EdgeSelect;
                rake3.RakeInfo.Transition = EdgeTransition;
                rake4.RoiItem = line4Roi;
                rake4.RakeInfo.Elements = MarkRakeElements;
                rake4.RakeInfo.Threshold = MarkThreshold;
                rake4.RakeInfo.Select = EdgeSelect;
                rake4.RakeInfo.Transition = EdgeTransition;

                SelectedMark.CaliperInfo.RakeParams.Add(rake3);
                SelectedMark.CaliperInfo.RakeParams.Add(rake4);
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

            GrabMarkImage();

            var top = HalconService.GetMarkeLocal(CurrentFrameData, topCaliper);
            if(top.x == double.NaN)
            {
                return;
            }
            
            var tempPos =new Position2D(top.x, top.y);
            var scale = CameraService.GetPixelEquivalentByCameraAndLens(_currentRecipe.WaferUnitInfo.UnitImageCameraKey, _currentRecipe.WaferUnitInfo.UnitImageLensKey);
            var cameraSize = new Position2D(CameraService.GetCamera(SelectedCameraKey).Config.Width, CameraService.GetCamera(SelectedCameraKey).Config.Height);
            var stagePos = MotionService.GetXYZRStagePos();
            var pos = HalconService.GetTemplatePosOfStage(tempPos, stagePos, (int) cameraSize.X, (int)cameraSize.Y,new Position2D(scale.X, scale.Y));

            MotionService.AxesAbsMove2D(pos);
            //计算实际机械坐标
            ;
        }
        #endregion

        #region Coordinates
        [ObservableProperty]
        private UserControl _coordEditView;

        private ObservableCollection<CoordTreeItem> _coordTreeItems = new ObservableCollection<CoordTreeItem>();
        public ObservableCollection<CoordTreeItem> CoordTreeItems
        {
            get => _coordTreeItems;
            set
            {
                if (value != _coordTreeItems)
                {
                    SetProperty(ref _coordTreeItems, value);
                }
            }
        }
        [ObservableProperty]
        private ObservableCollection<CoordinatesInfo> _coordinates = new ObservableCollection<CoordinatesInfo>();
        [RelayCommand]
        private void AddCoordinates()
        {
            string name = "Coordinates";
            for (int i = 0; i < 1000; i++)
            {
                name = "Coordinates" + (i + 1);
                bool isExist = false;
                foreach (var coord in Coordinates)
                {
                    if (coord.Name == name)
                    {

                        isExist = true;
                    }
                }
                if (!isExist)
                {
                    break;
                }
            }
            var coordinatesInfo = new CoordinatesInfo(name);
            Coordinates.Add(coordinatesInfo);
            var coordItem = CreateCoordTreeItem(coordinatesInfo);
            CoordTreeItems.Add(coordItem);
        }
        [RelayCommand]
        private void DeleteCoordinates()
        {
            if(selectedCoordTreeItem != null)
            {
              
                CoordinatesInfo coordinates = null;
                foreach (var coord in Coordinates)
                {
                    if(coord == selectedCoordTreeItem.NodeObject)
                    {
                        coordinates = coord;
                        break;
                    }
                }
                if(coordinates != null)
                {
                    Coordinates.Remove(coordinates);
                }
                CoordTreeItems.Remove(selectedCoordTreeItem);
                selectedCoordTreeItem = null;
            }
            
        }
        private CoordTreeItem selectedCoordTreeItem;
        private CoordTreeItem CreateCoordTreeItem(CoordinatesInfo coord)
        {
            CoordTreeItem coordItem = new CoordTreeItem(coord.Name, coord);
            //反射这个类的属性，得到要编辑的属性和当前
            var typeInfo = coord.GetType().GetProperties();
            foreach (var propertyInfo in typeInfo)
            {
                var propName = propertyInfo.Name;
                var propValue = propertyInfo.GetValue(coord);
                var coordItemProp = new CoordTreeItem(propName, propValue);
                coordItemProp.NodePropertyInfo = propertyInfo;
                coordItemProp.SetParent(coordItem);
                coordItemProp.ParentObject = coord;
                var type = propValue.GetType();
                if(propValue.GetType().IsClass && propValue.GetType().IsPublic && type != typeof(string))
                {
                    SetCoordTreeItem(coordItemProp, propValue);
                }

                coordItem.Children.Add(coordItemProp);
             
            }
            Visibility unitInfoVisibility = Visibility.Visible;
            foreach (CoordTreeItem item in coordItem.Children)
            {
                if(item.NodePropertyInfo.PropertyType == typeof(CoordinatesType))
                {
                    if(CoordinatesType.UnitCoordinates.toString() == item.NodeObject.toString())
                    {
                        unitInfoVisibility = Visibility.Collapsed;
                    }
                    
                }
                else if (item.NodePropertyInfo.PropertyType == typeof(ReferencePoint))
                {
                    Visibility mark2 = Visibility.Visible;

                    foreach (var pointItem in item.Children)
                    {
                        var subItem = pointItem as CoordTreeItem;
                        if(subItem.NodePropertyInfo.PropertyType == typeof(ReferencePointType))
                        {
                            if (ReferencePointType.ReferenceByMark.toString() == subItem.NodeObject.toString())
                            {
                                mark2 = Visibility.Collapsed;
                            }
                        }
                        else if(subItem.NodePropertyInfo.Name == "Mark2")
                        {
                            subItem.Visibility = mark2;
                        }
                        else if(subItem.NodePropertyInfo.PropertyType == typeof(UnitInfo))
                        {
                            subItem.Visibility = unitInfoVisibility;

                        }
                    }

                }
            }
            return coordItem;
        }


        private void SetCoordTreeItem(CoordTreeItem parentNode,object parentObject)
        {
            var typeInfos = parentObject.GetType().GetProperties();
            foreach (var propertyInfo in typeInfos)
            {
                try 
                {
                    var propName = propertyInfo.Name;
                    var propValue = propertyInfo.GetValue(parentObject);
                    var coordItemProp = new CoordTreeItem(propName, propValue);
                    coordItemProp.NodePropertyInfo = propertyInfo;
                    coordItemProp.SetParent(parentNode);
                    coordItemProp.ParentObject = parentObject;
                    if (propName == "Name")
                    {
                        parentNode.Name = propValue.ToString();
                    }
                    if (propValue != null)
                    {
                        var type = propValue.GetType();
                        if (propValue.GetType().IsClass && propValue.GetType().IsPublic && type != typeof(string))
                        {
                            var parse = propertyInfo.GetCustomAttribute<ParseAttribute>();
                            if (parse != null)
                            {
                                if (parse.IsParse)
                                {
                                    SetCoordTreeItem(coordItemProp, propValue);
                                }
                            }
                            else
                            {
                                SetCoordTreeItem(coordItemProp, propValue);
                            }

                        }
                    }

                    parentNode.AddChild(coordItemProp);
                }
                catch(Exception e)
                {

                }
            
            }
            
        }

        [RelayCommand]
        private void CoordTreeSelectionChanged(CoordTreeItem selectedNode)
        {
            if(selectedNode == null)
            {
                return;
            }
            Dictionary<string, object> param = new Dictionary<string, object>();
            if (selectedNode.NodePropertyInfo != null)
            {
                var type = selectedNode.NodePropertyInfo.PropertyType;
                if(type == typeof(string) || type == typeof(int) || type == typeof(double))
                {
                    param.Add("NodeParam", selectedNode);

                    //显示编辑界面
                    var textEditView = NavContainer.NavService.Services.GetService<TextEditView>();
                    var textEditViewModel = NavContainer.NavService.Services.GetService<TextEditViewModel>();
                    textEditView.DataContext = textEditViewModel;
                    CoordEditView = textEditView;
                    textEditViewModel.NavigateTo(param);
                  
                }
                else if(type.IsEnum)
                {
                    //显示枚举界面
                    param.Add("NodeParam", selectedNode);
                    //显示编辑界面
                    var textEditView = NavContainer.NavService.Services.GetService<EnumEditView>();
                    var textEditViewModel = NavContainer.NavService.Services.GetService<EnumEditViewModel>();
                    textEditView.DataContext = textEditViewModel;
                    textEditViewModel.NavigateTo(param);
                    CoordEditView = textEditView;
                }
                else if (type.IsClass)
                {
                    //特殊类型继续解析
                    var value = selectedNode.NodePropertyInfo.GetValue(selectedNode.ParentObject);
                    var attributes = selectedNode.NodePropertyInfo.GetCustomAttributes(typeof(ParseAttribute), false) ;
                    if(attributes.Length > 0)
                    {
                        var parse = attributes[0] as ParseAttribute;
                        if (parse != null)
                        {
                            if (!parse.IsParse)
                            {
                                param.Add("NodeParam", selectedNode);
                                //选取对应的界面和参数
                                if (selectedNode.NodePropertyInfo.PropertyType == typeof(UnitInfo))
                                {
                                    //选取UnitInfo
                                    List<UnitInfo> units = new List<UnitInfo>();
                                    //获取所有UnitInfo
                                    var allUnits = _currentRecipe.WaferMapInfo.UnitInfos;
                                    foreach (var rowUnit in allUnits)
                                    {
                                        foreach(var unit in rowUnit)
                                        {
                                            if(unit.IsActive)
                                            {
                                                units.Add(unit);
                                            }
                                        }
                                    }
                                    param.Add("ListSource", units);
                                    //显示编辑界面
                                    var listEditView = NavContainer.NavService.Services.GetService<ListSelectEditView>();
                                    var listEditViewModel = NavContainer.NavService.Services.GetService<ListSelectEditViewModel>();
                                    listEditView.DataContext = listEditViewModel;
                                    listEditViewModel.NavigateTo(param);
                                    CoordEditView = listEditView;

                                }
                                else if(selectedNode.NodePropertyInfo.PropertyType == typeof(MarkPosition))
                                {
                                    //选取Mark
                                    List<MarkPosition> marks = new List<MarkPosition>();
                                    //marks = UnitAllMarks.ToList();
                                    marks = UnitAllMarks.ToList();
                                    param.Add("ListSource", marks);
                                    //显示编辑界面
                                    var listEditView = NavContainer.NavService.Services.GetService<ListSelectEditView>();
                                    var listEditViewModel = NavContainer.NavService.Services.GetService<ListSelectEditViewModel>();
                                    listEditView.DataContext = listEditViewModel;
                                    CoordEditView = listEditView;
                                    listEditViewModel.NavigateTo(param);
                                 
                                }
                                else
                                {

                                }


                            }
                        }
                    }
                    else
                    {
                        CoordEditView = null;
                    }

                    

                }
                else 
                {
                    //暂未解析显示空界面
                    CoordEditView = null;
                }
                
            }
            else
            {
                //编辑界面为空
                CoordEditView = null;
            }
            if(selectedNode.Parent == null)
            {
                selectedCoordTreeItem = selectedNode;
            }
            else
            {
                selectedCoordTreeItem = null;
            }
        }

        private void InitCoordTreeItems()
        { 
        }

        #endregion

        #region Measure Die
        [ObservableProperty]
        private ObservableCollection<string> _measureFuncs = new ObservableCollection<string>();

        [ObservableProperty]
        private ObservableCollection<DieInfo> _measureDies = new ObservableCollection<DieInfo>();
        [RelayCommand]
        private void DieMark2Change(object selectedItem)
        {

        }
        [RelayCommand]
        private void DieMark1Change(object selectedItem)
        {
           
        }
        [RelayCommand]
        private void SetMeasureDies()
        {
            //InitMeasureDies();
        }

        private void InitMeasureDies()
        {
            // 获取Unit位置
            var cr = _currentRecipe.WaferUnitInfo.TemplateUnitRowColumn;

            var templateUnit = _currentRecipe.WaferMapInfo.GetUnitByRowCol(cr);
            if(templateUnit == null ) 
            {
                return;
            }
            var unit = templateUnit.DeepCopyBySerialization();
            if(unit.DieInfos == null)
            {
                unit.DieInfos = new List<DieInfo>();
                for(int i = 1; i< _currentRecipe.WaferInfo.DieCount+1; i++)
                {
                    DieInfo die = new DieInfo();
                    die.Index = i;
                    unit.DieInfos.Add(die);
                }
            }
            MeasureDies.Clear();
            foreach(var die in unit.DieInfos)
            {
                MeasureDies.Add(die);
            }
        }

        [ObservableProperty]
        private Visibility _setOneUnitVisibility;

        [ObservableProperty]
        private Visibility _loadBaseValueVisibility;

        [ObservableProperty]
        private Visibility _setAllUnitVisibility;

        [ObservableProperty]
        private Visibility _testRunSetBaseValueVisibility;


        [ObservableProperty]
        private ObservableCollection<string> _setDieBaseValueModes = new ObservableCollection<string>();

        private string setBaseValueMode;
        public string SetBaseValueMode
        {
            get => setBaseValueMode;
            set
            {
                if(setBaseValueMode != value)
                {
                    setBaseValueMode = value;
                    OnPropertyChanged();
                    SetOneUnitVisibility = Visibility.Collapsed;
                    LoadBaseValueVisibility = Visibility.Collapsed;
                    SetAllUnitVisibility = Visibility.Collapsed;
                    TestRunSetBaseValueVisibility = Visibility.Collapsed;
                    switch (value)
                    {
                        case "Set one unit":
                            SetOneUnitVisibility = Visibility.Visible;
                            break;
                        case "Set all unit":
                            SetAllUnitVisibility = Visibility.Visible;
                            break;
                        case "Load base value":
                            LoadBaseValueVisibility = Visibility.Visible;
                            break;
                        case "Test run and set base value":
                            TestRunSetBaseValueVisibility = Visibility.Visible;
                            break;
                        default:
                            break;
                    }
                }

            }
        }

        [ObservableProperty]
        private DieInfo _selectedMeasureDie;

        [ObservableProperty]
        private ObservableCollection<DieInfo> _activeDies = new ObservableCollection<DieInfo>();

        [ObservableProperty]
        private UnitInfo _selectedActiveDie;



        [ObservableProperty]
        private ObservableCollection<UnitInfo> _allUnitBaseValue = new ObservableCollection<UnitInfo>();

        [ObservableProperty]
        private ObservableCollection<DieInfo> _allUnitDies = new ObservableCollection<DieInfo>();


        [ObservableProperty]
        private UnitInfo _allUnitSelectedDie;

        private MarkPosition dieMark1;
        public MarkPosition DieMark1
        {
            get => dieMark1;
            set
            {
                if(dieMark1 != value)
                {
                    dieMark1 = value;
                    OnPropertyChanged();
                }

            }
        }


        [ObservableProperty]
        private UnitInfo _selectedActiveUnit;

        private List<UnitInfo> _dieShiftBaseValue = new List<UnitInfo>();

        //把一个unit的基准值信息,赋值给所有unit 
        [RelayCommand]
        private void SetOneUnit()
        {
            var newUnits = new List<UnitInfo>();
            var allActiveUnits = _currentRecipe.WaferMapInfo.GetActiveUnits();
            foreach (var unit in allActiveUnits)
            {
                var newUnit = unit.DeepCopyBySerialization();
                for(int i = 0; i < unit.DieInfos.Count; i++)
                {
                    var newDie = _activeDies[i].DeepCopyBySerialization();
                    newUnit.DieInfos[i].DieShiftArgs = newDie.DieShiftArgs;
                }
                newUnits.Add(newUnit);
            }
            _dieShiftBaseValue = newUnits;
            AllUnitBaseValue.Clear();
            _dieShiftBaseValue.ForEach(x => AllUnitBaseValue.Add(x));
        }
        private void LoadAllUnitDiesBaseValue()
        {
            AllUnitBaseValue.Clear();
            var allActiveUnits = _currentRecipe.WaferMapInfo.GetActiveUnits();
            for (int i = 0; i < allActiveUnits.Count; i++)
            {
                var unit = allActiveUnits[i];
                var newDies = new List<DieInfo>();
                var newUnit = unit.DeepCopyBySerialization();
              /*  for (int j = 0; j < unit.DieInfos.Count; j++)
                {
                    var newDie = newUnit.DieInfos[j].DeepCopyBySerialization();
                    newDies.Add(newDie);
                }*/
                AllUnitBaseValue.Add(newUnit);
            }
        }
        //直接赋值所有unit
        [RelayCommand]
        private void SetAllUnit()
        {
            _dieShiftBaseValue = AllUnitBaseValue.ToList();
        }
        [RelayCommand]
        private void LoadBaseValue()
        {

        }
        CancellationTokenSource testCTS = new CancellationTokenSource();
        [RelayCommand]
        private void TestRunSetBaseValue()
        {
            testCTS = new CancellationTokenSource();
            Task.Run(() => {
                var units = MeasureUnits;
                _dieShift.MeasureUnits = units.ToList();
                DieShiftService dieShiftService = new DieShiftService(_currentRecipe);
                dieShiftService.Run(CurrentRecipe, testCTS);
                ;
            }, testCTS.Token);
 
        }

        private void InitMeasureFuncs()
        {
            MeasureFuncs.Clear();
            MeasureFuncs.Add("Distance");
            MeasureFuncs.Add("Angle");
            MeasureFuncs.Add("CenterOffset");
            MeasureFuncs.Add("CenterOffsetAngle");
            MeasureFuncs.Add("DeltaXYAngleRef");
            MeasureFuncs.Add("Distance");
        }

        #endregion

        #region 选测Unit

        [ObservableProperty]
        private DrawWaferMapInfo drawWaferMapInfo;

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
            _heightMeasureSensorService = NavContainer.NavService.Services.GetService<IHeightMeasureSensorService>();

            CameraKeys.Clear();
            foreach (var camera in CameraService.GetCameraKeys())
            {
                CameraKeys.Add(camera);
            }
            HeightMeasureBases.Clear();
            foreach (var heightBase in _currentRecipe.HeightMeasureInfo.HeightMeasureOffsetInfos)
            {
                HeightMeasureBases.Add(heightBase);
            }

            SelectedCameraKey = CameraKeys.FirstOrDefault();
            IsEnable = _dieShift.IsEnable;
            IsHeightMeasure = _dieShift.IsHeightMeasure;
            IsYAxisReflection = _dieShift.IsYAxisReflection;
            UnitAllMarks.Clear();
            foreach (var mark in _dieShift.MarkPositions)
            {
                UnitAllMarks.Add(mark);
            }
            CoordTreeItems.Clear();
            Coordinates.Clear();
            foreach(var coord in _dieShift.CoordinatesInfos)
            {
                Coordinates.Add(coord);
                CoordTreeItems.Add(CreateCoordTreeItem(coord));
            }

            MeasureDies.Clear();
            foreach (var die in _dieShift.MeasureDies)
            {
                MeasureDies.Add(die);
            }
            Rectangles.Clear();
            foreach (var rect in _dieShift.MarkRectangles)
            {
                Rectangles.Add(rect);
            }

            InitMeasureFuncs();

            if (_dieShift.MeasureUnits != null && _dieShift.MeasureUnits?.Count > 0)
            {
                foreach(var unit in _dieShift.MeasureUnits)
                {
                    MeasureUnits.Add(unit);
                }
            }
            else
            {
                InitMeasureDies();
            }
            
            SetDieBaseValueModes = new ObservableCollection<string> { "Set one unit", "Set all unit", "Load base value", "Test run and set base value" };
            SetBaseValueMode = SetDieBaseValueModes[0];
            LoadAllUnitDiesBaseValue();
            //WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage, string>(this, Commons.TOKEN_DRAW_ROI_COMPLETED, ResloveRoi);
            DrawWaferMapInfo = _currentRecipe.WaferMapInfo.GetDrawWaferInfo();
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
                _dieShift.IsEnable = IsEnable;
                _dieShift.IsHeightMeasure = IsHeightMeasure;
                _dieShift.IsYAxisReflection = IsYAxisReflection;

                _dieShift.MeasureUnits = MeasureUnits.ToList();
                _dieShift.MarkPositions = UnitAllMarks.ToList();
                _dieShift.CoordinatesInfos = Coordinates.ToList();
                _dieShift.MeasureDies = MeasureDies.ToList();
                _dieShift.MarkRectangles.Clear();
                _dieShift.MarkRectangles = Rectangles.ToList();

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

        public void LoadedView(object sender, RoutedEventArgs e)
        {

        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            SaveRecipeData();
            base.UnLoadedView();
        }
        #endregion

        #region test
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
        #endregion

    }
}
