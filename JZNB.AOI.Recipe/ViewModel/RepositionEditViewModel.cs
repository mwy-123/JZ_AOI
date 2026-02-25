using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Media;
using MessageBox = System.Windows.MessageBox;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class RepositionEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private Reposition _reposition;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        [ObservableProperty]
        private DrawWaferMapInfo _drawWaferMapInfo;

        [ObservableProperty]
        private UnitInfo _selectedUnit;

        [ObservableProperty]
        private bool _isRespositionDie;

        [ObservableProperty]
        private ObservableCollection<RepositionMark> _repositionMarks = new ObservableCollection<RepositionMark>();

        private RepositionMark selectedMark;
        public RepositionMark SelectedMark
        {
            get => selectedMark;
            set
            {
                if (value == null)
                {
                    SelectedMarkFindArg = null;
                    return;
                }
                SetProperty(ref selectedMark, value);
                if(SelectedMark.IsUseShapeModel)
                {
                    SelectedMarkFindArg = SelectedMark.FindShapeModelArg;
                }
                else
                {
                    SelectedMarkFindArg = SelectedMark.FindNCCModelArg;
                }
            }
        }

        [ObservableProperty]
        private MarkPosition _unitMark;

        //模板匹配的分数
        [ObservableProperty]
        private double _patternScore;

        //[ObservableProperty]
        //[NotifyPropertyChangedFor(nameof(ModelFindArgVisibility))]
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
            get=> modelFindArgVisibility;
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


        public RepositionEditViewModel()
        {
            Title = "Reposition";
        }


        [RelayCommand]
        private void LoadWaferImage()
        {
            string path = Path.Combine(_currentRecipe.RecipeAttachmentPath, _currentRecipe.WaferMapInfo.Name, _currentRecipe.WaferMapInfo.WaferImageSaveName);
            if(!File.Exists(path))
            {
                LogService.Error($"{path} not exists!", "RecipeModule");
            }

            Bitmap image = new Bitmap(path);
            CameraService.StopGrabbingAll();
            CurrentFrameData = FrameData.FromBitmap(image);
        }


        [RelayCommand]
        private void CreateUnitRoi()
        {
            if (CurrentFrameData == null)
            {
                MessageBox.Show("请先加载晶圆大图", "Tips:");
            }
            string roiName = $"Unit_ROI";
            foreach (var item in ROILayers.ListROIs)
            {
                if (item.RoiName == roiName)
                {
                    MessageBox.Show("该ROI已存在", "Tips:");
                    return;
                }
            }
            var roi = CreateRectangleROI(roiName);
        }

        [ObservableProperty]
        private string setUnitCenterTips = "1.先在晶圆图选取目标Unit；2.加载Wafer大图，然后找到对应选取的unit位置，创建矩形，把矩形中心对准Unit中心";
        [RelayCommand]
        private void ConfirmUnitRoi()
        {
            string roiName = $"Unit_ROI";
            var roi = ROILayers.GetROIByName(roiName);
            var rect = roi.GetRectROI().ToRect();
            var center = new Position();
            center.X = rect.X + rect.Width / 2;
            center.Y = rect.Y + rect.Height / 2;
            HTuple mat = new HTuple();
            string matPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _currentRecipe.WaferMapInfo.RecipeMoudelDirectory, _currentRecipe.WaferMapInfo.WaferMatSaveName);
            bool res = HalconService.ReadTupele(matPath, out mat);
            HalconService.TileImgTrans(mat, center.Y, center.X, out double posY, out double posX);
            mat.Dispose();
            UnitCenter = new Position();
            UnitCenter.X = posX;
            UnitCenter.Y = posY;

        }


        [RelayCommand]
        private void CreateROI()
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
            string roiName = $"{SelectedMark.Name}_ROI";
            foreach(var item in ROILayers.ListROIs)
            {
                if (item.RoiName == roiName)
                {
                    MessageBox.Show("该ROI已存在", "Tips:");
                    return;
                }
            }
            var roi = CreateRectangleROI(roiName);
        }

        [RelayCommand]
        private void DeleteROI()
        {
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
            string roiName = $"{SelectedMark.Name}_ROI";
            ROILayers.RemoveROI(roiName);
        }

        //设置Mark基础信息和模板
        [RelayCommand]
        private void SetMarkModel()
        {
            if(SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
            if(CurrentFrameData == null)
            {
                MessageBox.Show("请先采集一张图片", "Tips:");
            }
            var markStagePos = new Position3D();

            markStagePos.X = AxisX.GetPosition();
            markStagePos.Y = AxisY.GetPosition();
            markStagePos.Z = AxisZ.GetPosition();
            
            SelectedMark.CameraKey = SelectedCamera.GetKey();
            SelectedMark.LensKey = SelectLens.Name;

            var lensOffset = SynthesisService.GetOffsetByKey(SelectedMark.CameraKey, SelectedMark.LensKey, _currentRecipe.WaferMapInfo.WaferMapCameraKey, _currentRecipe.WaferMapInfo.WaferMapLensKey);
            SelectedMark.X = SelectedUnit.StagePosition.X - markStagePos.X;
            SelectedMark.Y = SelectedUnit.StagePosition.Y - markStagePos.Y;

            SelectedMark.LightArg.LightValue = SelectedCamera.LightControl.CurrentIntensity;
            SelectedMark.LightArg.Exposure = SelectedCamera.Config.ExposureTime;
            string roiName = $"{SelectedMark.Name}_ROI";
            var roi = ROILayers.GetROIByName(roiName);
            if (roi == null)
            {
                MessageBox.Show("请先创建ROI", "Tips:");
                 return;
            }

            var rect = roi.GetRectROI().ToRect();

            string modelExt = SelectedMark.IsUseShapeModel ? ".shm": ".ncm";

            string tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _reposition.Name, SelectedMark.Name+ modelExt);
            string imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, _reposition.Name, SelectedMark.Name+".bmp"); 

            //var dir = Directory.GetDirectories(tempelateSavePath);
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeAttachmentPath, _reposition.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeAttachmentPath, _reposition.Name));
            }
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeRunningDirPath, _reposition.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeRunningDirPath, _reposition.Name));
            }
            CurrentFrameData.ToBitmap().Save(imgPath, ImageFormat.Bmp);
            var roiCenter = new Position2D(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f);
            var s = CameraService.GetPixelEquivalentByCameraAndLens(SelectedMark.CameraKey, SelectedMark.LensKey);
            var scale = new Position2D(s.X, s.Y);
            var roiCenterStage = HalconService.GetTemplatePosOfStage(roiCenter, markStagePos, CurrentFrameData.Width, CurrentFrameData.Height, scale);
            
            SelectedMark.OffsetFromUnitCenter.X = roiCenterStage.X - UnitCenter.X;
            SelectedMark.OffsetFromUnitCenter.Y = roiCenterStage.Y - UnitCenter.Y;

            if (SelectedMark.IsUseShapeModel)
            {
                HalconService.CreateShapeModel(imgPath, tempelateSavePath, rect);
                SelectedMark.FindShapeModelArg.ModelPath = tempelateSavePath;
            }
            else
            {
                HalconService.CreateNccModel(imgPath, tempelateSavePath, rect);
                SelectedMark.FindShapeModelArg.ModelPath = tempelateSavePath;
            }

            SelectedMark.TemplatePath = tempelateSavePath;
            SelectedMark.TemplatePos.X = rect.X + rect.Width / 2f;
            SelectedMark.TemplatePos.Y = rect.Y + rect.Height / 2f;
        }

        [RelayCommand]
        private void SetLightArg()
        {
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }

            SelectedMark.LightArg.LightValue = SelectedCamera.LightControl.CurrentIntensity;
            SelectedMark.LightArg.Exposure = SelectedCamera.Config.ExposureTime;
        }

        [RelayCommand]
        private void TestFindModel()
        {
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
            if(CurrentFrameData == null )
            {
                MessageBox.Show("请先采集一张图片", "Tips:");
                return;
            }
            double score = 0;
            ShapeMatchResult result = null;
            if(SelectedMark.IsUseShapeModel )
            {
                if (SelectedMark.FindShapeModelArg == null)
                    return;
                HalconService.FindOneShapeModel(CurrentFrameData, SelectedMark.FindShapeModelArg, out result, out score);
            }
            else
            {
                if (SelectedMark.FindShapeModelArg == null)
                    return;
                HalconService.FindOneNCCModel(CurrentFrameData, SelectedMark.FindNCCModelArg, out result, out score);
            }
            PatternScore = score;
        }
        [RelayCommand]
        private void TestFindMark()
        {
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
            if(!SynthesisService.ChangeLens(SelectedMark.CameraKey, SelectedMark.LensKey))
            {
                LogService.Error("切换镜头失败!","RecipeModule");
                return;
            }
            MotionService.AxesAbsMove3D(SelectedMark);
            var img = CameraService.GetImageByCameraKey(SelectedMark.CameraKey);
            double score = 0;
            ShapeMatchResult result = null;
            if (SelectedMark.IsUseShapeModel)
            {
                if (SelectedMark.FindShapeModelArg == null)
                    return;
                HalconService.FindOneShapeModel(img, SelectedMark.FindShapeModelArg, out result, out score);
            }
            else
            {
                if (SelectedMark.FindShapeModelArg == null)
                    return;
                HalconService.FindOneNCCModel(img, SelectedMark.FindNCCModelArg, out result, out score);
            }
            PatternScore = score;
        }

        [RelayCommand]
        private void MoveToSelectedUnit()
        {
            if (SelectedUnit != null)
            {
                string cameraKey = SelectedCamera.GetKey();
                string lensKey = SelectLens.Name;

                string waferC = _currentRecipe.WaferMapInfo.WaferMapCameraKey;
                string waferl = _currentRecipe.WaferMapInfo.WaferMapLensKey;

                var offset = SynthesisService.GetOffsetByKey(cameraKey, lensKey, waferC, waferl);
                var waferOffset = _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset;
                Position3D centerPos = new Position3D();
                centerPos.X = SelectedUnit.StagePosition.X + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.X;
                centerPos.Y = SelectedUnit.StagePosition.Y + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.Y;
                centerPos.X = centerPos.X - offset.X;
                centerPos.Y = centerPos.Y - offset.Y;
                centerPos.Z = _currentRecipe.WaferMapInfo.PositionZ - offset.Z;
                MotionService.AxesAbsMove3D(centerPos);
            }
        }
        [ObservableProperty]
        private Position2D unitCenter;

        [ObservableProperty]
        private Position2D offsetMarkFromCenter;

        private Position2D unitLeftTop;

        [ObservableProperty]
        private bool setUnitLeftTopEnable = true;
        [ObservableProperty]
        private bool setUnitRightBottomEnable = false;


        
        [RelayCommand] 
        private void RunReposition()
        { 
            var allUnit = _currentRecipe.WaferMapInfo.GetActiveUnits();
            var unitMark = RepositionMarks.Where(x => x.Name == _reposition.UnitMark.Name).FirstOrDefault();
            var s = CameraService.GetPixelEquivalentByCameraAndLens(unitMark.CameraKey, unitMark.LensKey);
            var scale = new Position2D(s.X,s.Y);
            var offsetByCamera = SynthesisService.GetOffsetByKey(unitMark.CameraKey, unitMark.LensKey,_currentRecipe.WaferMapInfo.WaferMapCameraKey,_currentRecipe.WaferMapInfo.WaferMapLensKey);
            var offsetByHeightSensor = SynthesisService.GetOffsetHeighMeasure(unitMark.CameraKey, unitMark.LensKey);
            //测高值得到的偏移量（-）
            List<double> positionZ = new List<double>();
            var heightMeasureService = NavService.Services.GetService<IHeightMeasureSensorService>();
            var heightOffset = _currentRecipe.HeightMeasureInfo.GetHeightMeasureOffsetInfo(unitMark.CameraKey, unitMark.LensKey);
            
            foreach(var unit in allUnit)
            {
                var grabPos = new Position3D();
                grabPos.X = unit.StagePosition.X - unitMark.X;
                grabPos.Y = unit.StagePosition.Y - unitMark.Y;
       
                grabPos.X = grabPos.X - heightOffset.Offset.X;
                grabPos.Y = grabPos.Y - heightOffset.Offset.Y;
                grabPos.Z = _currentRecipe.WaferUnitInfo.GrabUnitZPosition - offsetByCamera.Z - heightOffset.Offset.Z;

                double posZ = _currentRecipe.WaferUnitInfo.GrabUnitZPosition - offsetByCamera.Z;
                if (SynthesisService.HeightMeasure(grabPos,MotionService,heightMeasureService,out double height ))
                {
                    double detValue = (height - heightOffset.BaseValue)/1000;
                    posZ = posZ - detValue;
                    positionZ.Add(posZ);
                }
                else
                {
                    positionZ.Add(posZ);
                }
            }
            //切换镜头
            SynthesisService.ChangeLens(unitMark.CameraKey, unitMark.LensKey);
            for (int i = 0 ;i < allUnit.Count; i++)
            {
                var unit = allUnit[i];
                var grabPos = new Position3D();
                grabPos.X = unit.StagePosition.X - unitMark.X;
                grabPos.Y = unit.StagePosition.Y - unitMark.Y;
                grabPos.Z = positionZ[i];
                MotionService.AxesAbsMove3D(grabPos);
                var img = CameraService.GetImageByCameraKey(unitMark.CameraKey);
                var result = new ShapeMatchResult();
                double score = 0;
                bool res = false;
                if(unitMark.IsUseShapeModel)
                {
                    res= HalconService.FindOneShapeModel(img, SelectedMark.FindShapeModelArg, out result, out score);
                }
                else
                {
                    res = HalconService.FindOneNCCModel(img, SelectedMark.FindNCCModelArg, out result, out score);
                }

                if(res && score > 0.5)
                {
                    var imgPos = new Position2D(result.Column, result.Row);
                    var stagePos = HalconService.GetTemplatePosOfStage(imgPos, grabPos, img.Width,img.Height, scale);
                    var centerPos = new Position2D();
                    centerPos.X = stagePos.X - OffsetMarkFromCenter.X;
                    centerPos.Y = stagePos.Y - OffsetMarkFromCenter.Y;
                    unitMark.X = centerPos.X + offsetByCamera.X;
                    unitMark.Y = centerPos.Y + offsetByCamera.Y;
                }
            }
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _reposition = recipeModule as Reposition;
            if (_reposition == null || recipe == null)
                return;
            if (recipe.Reposition == _reposition)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            if (_reposition.UnitMark == null)
                _reposition.UnitMark = new RepositionMark("UnitMark");
            
            OffsetMarkFromCenter =  _reposition.OffsetMarkFromCenter;
            DrawWaferMapInfo = _currentRecipe.WaferMapInfo.GetDrawWaferInfo();
            CameraService = NavService.Services?.GetService<ICameraService>();
            MotionService = NavService.Services?.GetService<IMotionService>();
            AxisX = MotionService.AxisX;
            AxisY = MotionService.AxisY;
            AxisZ = MotionService.AxisZ;
            AxisR = MotionService.AxisR;
        }
        public bool SaveRecipeData()
        {
            if (_currentRecipe == null)
            {
                LogService.Error("WaferInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            _reposition.OffsetMarkFromCenter = offsetMarkFromCenter;
            var unitMark = RepositionMarks.FirstOrDefault(x => x.Name == "UnitMark");
            _reposition.UnitMark = unitMark;



            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }
        public bool RunTeach()
        {
            return true;
        }
        public bool CancelTeach()
        {
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();
   
        }

        private bool MoveMarkPositionAndGetImage( MarkPosition markPosition, out FrameData image)
        {
            bool res = true;
            string cameraName = markPosition.CameraKey;
            string lensName = markPosition.LensKey;
            try
            {
                ICamera camera = CameraService.GetCamera(cameraName);
                var lensConfigs = CameraService.GetLensListByCameraKey(markPosition.CameraKey);
                LensConfig lens = lensConfigs.FirstOrDefault(x => x.Name == lensName);
                //camera.MFTurret.MoveDesignateLens(lens.Magnification);
               // var cameraOffset = _cameraService.GetOffsetByCameraAndLens(cameraName, lensName);

                if(!camera.IsConnected)
                {
                    image = null;
                    LogService.Error($"camera:{camera.GetKey()} not Connected!", "ICamera");
                    return false;
                }

                Position stagePos = new Position();
                stagePos.X = markPosition.X ;
                stagePos.Y = markPosition.Y ;
                stagePos.Z = markPosition.Z ;
                stagePos.Theta = markPosition.Theta;
                MotionService.AxesAbsMove3D(stagePos);
            }

            catch (Exception ex)
            {
                image = null;
                LogService.Error(ex.toString(), "MoveMarkPosition");
                return false;
            }
            image = CameraService.GetImageByCameraKey(cameraName);
            return res;
        }
    }


}
