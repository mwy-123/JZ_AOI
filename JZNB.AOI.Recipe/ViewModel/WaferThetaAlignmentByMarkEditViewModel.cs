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
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Media;
using MessageBox = System.Windows.MessageBox;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferThetaAlignmentByMarkEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private WaferThetaAlignmentByMark _waferThetaAlignmentByMark;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        [ObservableProperty]
        private bool isCheckAngle = false;

        [ObservableProperty]
        private ObservableCollection<MarkPosition> thetaAlignmentMarks = new ObservableCollection<MarkPosition>();

        private MarkPosition selectedMark;

        public MarkPosition SelectedMark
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

        //模板匹配的分数
        [ObservableProperty]
        private double _patternScore;


        //校正的角度
        [ObservableProperty]
        private double _angle;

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


        public WaferThetaAlignmentByMarkEditViewModel()
        {
            Title = "Theta Alignment By Mark";
            _openCVAlgService = NavService.Services?.GetService<OpenCVAlgService>();
            CameraService = NavService.Services?.GetService<ICameraService>();
            MotionService = NavService.Services?.GetService<IMotionService>();

            AxisX = MotionService.AxisX;
            AxisY = MotionService.AxisY;
            AxisZ = MotionService.AxisZ;
            AxisR = MotionService.AxisR;
           // WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage, string>(this, Commons.TOKEN_DRAW_ROI_COMPLETED, ResloveRoi);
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
            SelectedMark.X = AxisX.GetPosition();
            SelectedMark.Y = AxisY.GetPosition();
            SelectedMark.Z = AxisZ.GetPosition();
            SelectedMark.Theta = AxisR.GetPosition();

            SelectedMark.CameraKey = SelectedCamera.GetKey();
            SelectedMark.LensKey = SelectLens.Name;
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

            string modelExt = ".shm";
            if(SelectedMark.IsUseShapeModel)
            {
                modelExt = ".shm";
            }
            else
            {
                modelExt = ".ncm";
            }
            string tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferThetaAlignmentByMark.Name, SelectedMark.Name+ modelExt);
            string imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferThetaAlignmentByMark.Name, SelectedMark.Name+".bmp"); ;

            var dir = Directory.GetDirectories(tempelateSavePath);
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferThetaAlignmentByMark.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferThetaAlignmentByMark.Name));
            }
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferThetaAlignmentByMark.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferThetaAlignmentByMark.Name));
            }
            CurrentFrameData.ToBitmap().Save(imgPath, ImageFormat.Bmp);

            if(SelectedMark.IsUseShapeModel)
            {
                HalconService.CreateShapeModel(imgPath, tempelateSavePath, rect);
                SelectedMark.FindShapeModelArg.TemplatePath = tempelateSavePath;
            }
            else
            {
                HalconService.CreateNccModel(imgPath, tempelateSavePath, rect);
                SelectedMark.FindShapeModelArg.TemplatePath = tempelateSavePath;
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

        private double _moveAngle;
        [RelayCommand]
        public void ThetaAlignment()
        {
            //第一象限，顺时针旋转角度
            
            AxisR.MoveAbsolute(_moveAngle);
        }

        [RelayCommand]
        private void TestWaferThetaAlignment()
        {
            Position leftStagePos = new Position();
            MarkPosition leftMark = _waferThetaAlignmentByMark.FirstMark;
            MarkPosition rightMark = _waferThetaAlignmentByMark.SecondMark;
            if(leftMark.TemplatePath == string.Empty || rightMark.TemplatePath == string.Empty)
            {
                return;
            }
            FrameData firstIamge = new FrameData();
            FrameData secondIamge = new FrameData();

            if(!MoveMarkPositionAndGetImage(leftMark, out firstIamge))
            {
                return;
            }    
            if(!MoveMarkPositionAndGetImage(rightMark, out secondIamge))
            {
                return;
            }

            string leftImage = Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferThetaAlignmentByMark.Name, "firstImage.bmp");
            string rightImage = Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferThetaAlignmentByMark.Name, "secondImage.bmp");
            firstIamge.ToBitmap().Save(leftImage, ImageFormat.Bmp);
            secondIamge.ToBitmap().Save(rightImage, ImageFormat.Bmp);
            Position2D leftIamgePos = new Position2D();
            Position2D rightIamgePos = new Position2D();
            var leftRes = new ShapeMatchResult();
            var rightRes = new ShapeMatchResult();
            var leftImagePos = HalconService.FindOneShapeModel(leftImage, leftMark.TemplatePath, out leftRes, out double s);
            var rightImagePos = HalconService.FindOneShapeModel(rightImage, rightMark.TemplatePath, out rightRes, out double s1);

            leftIamgePos.X = leftRes.Column;
            leftIamgePos.Y = leftRes.Row;

            rightIamgePos.X = rightRes.Column;
            rightIamgePos.Y = rightRes.Row;

            var ascale = CameraService.GetPixelEquivalentByCameraAndLens(leftMark.CameraKey, leftMark.LensKey);
           
            Position2D scale = new Position2D(ascale.X, ascale.Y);
            if(scale.X == 0 || scale.Y == 0)
            {
                LogService.Error("GetPixelEquivalentByCameraAndLens error", "WaferThetaAlignment");
                return;
            }

            var leftMarkStage = HalconService.GetTemplatePosOfStage(leftIamgePos, leftMark, firstIamge.Width, firstIamge.Height, scale);
            var rightMarkStage = HalconService.GetTemplatePosOfStage(rightIamgePos, rightMark, secondIamge.Width, secondIamge.Height, scale);

            Angle = HalconService.CalculateAngleRadians2PI(leftMarkStage, rightMarkStage);
            var curAngle = AxisR.GetPosition();
            _moveAngle = curAngle + Angle;
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferThetaAlignmentByMark = recipeModule as WaferThetaAlignmentByMark;
            if (_waferThetaAlignmentByMark == null || recipe == null)
                return;
            if (recipe.WaferThetaAlignmentByMark == _waferThetaAlignmentByMark)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            DialogService = NavService.Services!.GetRequiredService<IDialogService>();
            var firstMark = _waferThetaAlignmentByMark.FirstMark;
            var secondMark = _waferThetaAlignmentByMark.SecondMark;
            ThetaAlignmentMarks.Clear();
            ThetaAlignmentMarks.Add(firstMark);
            ThetaAlignmentMarks.Add(secondMark);
        }
        public bool SaveRecipeData()
        {
            if (_currentRecipe == null)
            {
                LogService.Error("WaferInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            if(ThetaAlignmentMarks.Count == 2)
            {
                _waferThetaAlignmentByMark.FirstMark = ThetaAlignmentMarks[0];
                _waferThetaAlignmentByMark.SecondMark = ThetaAlignmentMarks[1];
            }
            _waferThetaAlignmentByMark.IsCheckAngle = IsCheckAngle;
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
                MotionService.AxesAbsMoveAll(stagePos);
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
