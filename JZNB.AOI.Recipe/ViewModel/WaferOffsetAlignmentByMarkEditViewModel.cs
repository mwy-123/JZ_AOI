using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.ViewTool.RecipeTool;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferOffsetAlignmentByMarkEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private WaferOffsetAlignmentByMark waferOffsetAlignmentByMark;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        [ObservableProperty]
        private bool isCheckOffset;

        [ObservableProperty]
        private double patternScore;

        //单位：um 偏移量容差范围
        [ObservableProperty]
        private Position2D _offsetRange;

        [ObservableProperty]
        private ObservableCollection<OffsetMarkPosition> offsetAlignmentMarks = new ObservableCollection<OffsetMarkPosition>();

        private OffsetMarkPosition selectedMark;

        public OffsetMarkPosition SelectedMark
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
                if (SelectedMark.IsUseShapeModel)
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
        private FindArgBase selectedMarkFindArg;
        [ObservableProperty]
        private double _offsetMarkScore = 0;

        [ObservableProperty]
        private Position2D _offsetValue = new Position2D();
        
        public WaferOffsetAlignmentByMarkEditViewModel()
        {
            Title = "Wafer Offset Alignment By Mark";
        }
        //设置Mark基础信息和模板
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
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
            if (CurrentFrameData == null)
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
            if (SelectedMark.IsUseShapeModel)
            {
                modelExt = ".shm";
            }
            else
            {
                modelExt = ".ncm";
            }
            string tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, waferOffsetAlignmentByMark.Name, SelectedMark.Name + modelExt);
            string imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, waferOffsetAlignmentByMark.Name, SelectedMark.Name + ".bmp"); ;

            var dir = Directory.GetParent(tempelateSavePath);
            if (!Directory.Exists(dir.FullName))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeAttachmentPath, waferOffsetAlignmentByMark.Name));
            }
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeRunningDirPath, waferOffsetAlignmentByMark.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeRunningDirPath, waferOffsetAlignmentByMark.Name));
            }
            CurrentFrameData.ToBitmap().Save(imgPath, ImageFormat.Bmp);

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
        private void SetStagePos()
        {
     
            if (SelectedMark == null)
            {
                MessageBox.Show("请先选择一个的mark点", "Tips:");
                return;
            }
            if(SelectedMark.StagePosition != null)
            {
                if(MessageBox.Show("这个mark已经设置过机械坐标了，重设会覆盖原来的信息！", "Tips:",MessageBoxButton.OKCancel) == MessageBoxResult.Cancel)
                {
                    return;
                }
            }
            if (!SynthesisService.ChangeLens(SelectedMark.CameraKey, SelectedMark.LensKey))
            {
                LogService.Error("切换镜头失败!", "RecipeModule");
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
            if(score == 0)
            {
                return;
            }
            var imgPos = new Position2D(result.Column, result.Row);
            var grabPos = new Position2D();
            grabPos.X = AxisX.GetPosition();
            grabPos.Y = AxisY.GetPosition();
            Position2D cameraSize = new Position2D();
            var scale = SynthesisService.GetCameraScale(SelectedMark.CameraKey, SelectedMark.LensKey);

            var res = SynthesisService.GetCameraSize(SelectedMark.CameraKey,out cameraSize);
            var stagePos = HalconService.GetTemplatePosOfStage(imgPos, grabPos,(int) cameraSize.X, (int)cameraSize.Y, scale);

            SelectedMark.StagePosition = stagePos;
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
            if (CurrentFrameData == null)
            {
                MessageBox.Show("请先采集一张图片", "Tips:");
                return;
            }
            double score = 0;
            ShapeMatchResult result = null;
            if (SelectedMark.IsUseShapeModel)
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
            if (!SynthesisService.ChangeLens(SelectedMark.CameraKey, SelectedMark.LensKey))
            {
                LogService.Error("切换镜头失败!", "RecipeModule");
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
        private void TestFindOffsetMark()
        {
            var offsetMark  = OffsetAlignmentMarks.Where(x=>x.IsCheckMark == false).FirstOrDefault();
            if (offsetMark != null)
            {
                MotionService.AxesAbsMove3D(offsetMark);
                var img = CameraService.GetImageByCameraKey(offsetMark.CameraKey);
                double score = 0;
                ShapeMatchResult result = null;
                if (offsetMark.IsUseShapeModel)
                {
                    if (offsetMark.FindShapeModelArg == null)
                        return;
                    HalconService.FindOneShapeModel(img, offsetMark.FindShapeModelArg, out result, out score);
                }
                else
                {
                    if (offsetMark.FindShapeModelArg == null)
                        return;
                    HalconService.FindOneNCCModel(img, offsetMark.FindNCCModelArg, out result, out score);
                }
                Position2D imgPos = new Position2D();
                imgPos.X = result.Column;
                imgPos.Y = result.Row;
                Position2D scale = new Position2D();
                scale.X = CameraService.GetPixelEquivalentByCameraAndLens(offsetMark.CameraKey, offsetMark.LensKey).X;
                scale.Y = CameraService.GetPixelEquivalentByCameraAndLens(offsetMark.CameraKey, offsetMark.LensKey).Y;
                Position2D nowPos = new Position2D();
                nowPos.X = AxisX.GetPosition();
                nowPos.Y = AxisY.GetPosition();

                var offsetPos = HalconService.GetTemplatePosOfStage(imgPos, nowPos, img.Width, img.Height, scale);
                Position2D offset = new Position2D();
                offset.X = offsetPos.X - offsetMark.StagePosition.X;
                offset.Y = offsetPos.Y - offsetMark.StagePosition.Y;
                OffsetValue = offset;
                waferOffsetAlignmentByMark.NowWaferOffset = OffsetValue;
                ;
            }
        }

        [RelayCommand]
        private void AddChckMark()
        {
            string checkName = "CheckMark"+OffsetAlignmentMarks.Count.ToString();
            var checkMark = new OffsetMarkPosition(checkName,true);
        }

        [RelayCommand]
        private void DeleteCheckMark()
        {
            if (SelectedMark == null)
            {
                MessageBox.Show("请选择要删除的mark点！", "Tips:", MessageBoxButton.OK);
                return;
            }
            else
            {
                if(SelectedMark.IsCheckMark)
                {
                    OffsetAlignmentMarks.Remove(SelectedMark);
                }
                else
                {
                    MessageBox.Show("你不能删除偏移量校正点！", "Tips:", MessageBoxButton.OK);
                    return;
                }
            }
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            waferOffsetAlignmentByMark = recipeModule as WaferOffsetAlignmentByMark;
            if (waferOffsetAlignmentByMark == null || recipe == null)
            {
                LogService.Error("WaferOffsetAlignmentByMarkEditViewModel LoadRecipeData Error: wafer info dose not match recipe", "RecipeModule");
                return;
            }
            if (recipe.WaferOffsetAlignmentByMark == waferOffsetAlignmentByMark)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferOffsetAlignmentByMarkEditViewModel LoadRecipeData Error: wafer info dose not match recipe","RecipeModule");
                return;
            }
      
            if(waferOffsetAlignmentByMark.OffsetMarks == null)
            {
                waferOffsetAlignmentByMark.OffsetMarks = new List<OffsetMarkPosition>();
                waferOffsetAlignmentByMark.OffsetMarks.Add(new OffsetMarkPosition("OffsetMark",false));
            }

            if (waferOffsetAlignmentByMark.OffsetMarks.Count == 0  )
            {
                waferOffsetAlignmentByMark.OffsetMarks = new List<OffsetMarkPosition>();
                waferOffsetAlignmentByMark.OffsetMarks.Add(new OffsetMarkPosition("OffsetMark", false));
            }
            OffsetAlignmentMarks.Clear();
            foreach (var mark in waferOffsetAlignmentByMark.OffsetMarks)
            {
                OffsetAlignmentMarks.Add(mark);
            }
            OffsetValue = waferOffsetAlignmentByMark.NowWaferOffset;
            OffsetRange = waferOffsetAlignmentByMark.OffsetRange;
            IsCheckOffset = waferOffsetAlignmentByMark.IsCheckOffset;

            CameraService = NavContainer.NavService.Services?.GetService<ICameraService>();
            MotionService = NavContainer.NavService.Services?.GetService<IMotionService>();
            AxisX = MotionService?.AxisX;
            AxisY = MotionService?.AxisY;
            AxisZ = MotionService?.AxisZ;
            AxisR = MotionService?.AxisR;
 
        }
        public bool SaveRecipeData()
        {
            if (_currentRecipe == null)
            {
                LogService.Error("WaferInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            waferOffsetAlignmentByMark.OffsetRange = OffsetRange;
            waferOffsetAlignmentByMark.IsCheckOffset = IsCheckOffset;

            waferOffsetAlignmentByMark.OffsetMarks = OffsetAlignmentMarks.ToList();
            waferOffsetAlignmentByMark.NowWaferOffset = OffsetValue;
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }
        public bool RunTeach()
        {
            if(waferOffsetAlignmentByMark.MarkStagePos == null)
            {
                LogService.Error("WaferOffsetAlignmentByMarkEditViewModel RunTeach Error: MarkStagePos is null","RecipeModule");
                return false;
            }
            foreach (var mark in waferOffsetAlignmentByMark.OffsetMarks)
            { 
                if(mark.StagePosition == null)
                {
                    LogService.Error($"WaferOffsetAlignment: {mark.Name} has not been set stage pos!", "RecipeModule");
                    return false;
                }
            }
            
            return true;
        }
        public bool CancelTeach() { return true; }
        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();

        }
    }
}
