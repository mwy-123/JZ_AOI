using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.Glue;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using log4net;
using SharpVectors.Dom.Svg;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.Glue.ViewModel
{
    public partial class GlueEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        public string ModuleName { get; set; } = "Glue";
        public event Action<MeasureRecipe>? SaveRecipeDataEvent;

        GlueMeasureInfo? Glue { get; set; }

        private bool CanExecute()
        {
            return !Commons.IsBusy && !Commons.EAPRemote;
        }

        protected override void NotifyCanExecute()
        {
            AddTopGrabPositionCommand.NotifyCanExecuteChanged();
            ClearTopGrabPositionCommand.NotifyCanExecuteChanged();
            DeleteTopGrabPositionCommand.NotifyCanExecuteChanged();
            TopGrabCommand.NotifyCanExecuteChanged();

            AddLeftGrabPositionCommand.NotifyCanExecuteChanged();
            ClearLeftGrabPositionCommand.NotifyCanExecuteChanged();
            DeleteLeftGrabPositionCommand.NotifyCanExecuteChanged();
            LeftGrabCommand.NotifyCanExecuteChanged();

            AddRightGrabPositionCommand.NotifyCanExecuteChanged();
            ClearRightGrabPositionCommand.NotifyCanExecuteChanged();
            DeleteRightGrabPositionCommand.NotifyCanExecuteChanged();
            RightGrabCommand.NotifyCanExecuteChanged();


        }

        IMotionService motion;
        public GlueEditViewModel(IMotionService motion)
        {
            this.motion = motion;
        }

        #region TopGrb
        [ObservableProperty]
        private ObservableCollection<Position> topGrabPositions = new ObservableCollection<Position>();

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AddTopGrabPosition()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            double x, y, z, theta = 0;
            if (GlobalData.Simulation)
            {
                Random random = new Random();
                x = random.NextDouble() * 10;
                y = random.NextDouble() * 10;
                z = random.NextDouble() * 10;
                theta = random.NextDouble() * 10;
            }
            else
            {
                x = motion.AxisX!.GetPosition();
                y = motion.AxisX!.GetPosition();
                z = motion.AxisZ!.GetPosition();
                theta = motion.AxisR!.GetPosition();
            }
            TopGrabPositions.Add(new Position(x, y, z, theta));
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void ClearTopGrabPosition()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            TopGrabPositions.Clear();
        }
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void DeleteTopGrabPosition(Position position)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            TopGrabPositions.Remove(position);
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void TopGrab()
        {

            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

            var temp = CurrentRecipe.RecipeRunningDirPath;


            if (TopGrabPositions.Count == 0)
            {
                str = Utils.TryFindResource("PositionsAreEmptyStr", "Positions Are Empty");
                LogService.Warn($"{str}", ModuleName);
                return;
            }
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                Task.Delay(5000).Wait();
                for (int i = 0; i < TopGrabPositions.Count; i++)
                {
                    if (!motion.GoToPosition(TopGrabPositions[i]))
                    {
                        break;
                    }
                    var data = SelectedCamera?.GrabOne(500);
                    if (data == null)
                    {
                        str = Utils.TryFindResource("CannotGetImageStr", "Can not Get Image");
                        LogService.Error($"{str}", ModuleName);
                        return;
                    }
                    string imgPath = Path.Combine(CurrentRecipe.RecipeRunningDirPath, $"Top_{i + 1}.bmp");
                    data!.ToBitmap().Save(imgPath, ImageFormat.Bmp);

                    //ICamera camera = CameraService.GetCamera(cameraName);
                    //var lensConfigs = CameraService.GetLensListByCameraKey(markPosition.CameraKey);
                    //LensConfig lens = lensConfigs.FirstOrDefault(x => x.Name == lensName);
                    ////camera.MFTurret.MoveDesignateLens(lens.Magnification);
                    //// var cameraOffset = _cameraService.GetOffsetByCameraAndLens(cameraName, lensName);

                    //if (!camera.IsConnected)
                    //{
                    //    image = null;
                    //    LogService.Error($"camera:{camera.GetKey()} not Connected!", "ICamera");
                    //    return false;
                    //}
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            });

        }
        #endregion

        #region LeftGrab

        [ObservableProperty]
        private ObservableCollection<Position> leftGrabPositions = new ObservableCollection<Position>();

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AddLeftGrabPosition()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            double x, y, z, theta = 0;
            if (GlobalData.Simulation)
            {
                Random random = new Random();
                x = random.NextDouble() * 10;
                y = random.NextDouble() * 10;
                z = random.NextDouble() * 10;
                theta = random.NextDouble() * 10;
            }
            else
            {
                x = motion.AxisX!.GetPosition();
                y = motion.AxisX!.GetPosition();
                z = motion.AxisZ!.GetPosition();
                theta = motion.AxisR!.GetPosition();
            }
            LeftGrabPositions.Add(new Position(x, y, z, theta));
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void ClearLeftGrabPosition()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            LeftGrabPositions.Clear();
        }
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void DeleteLeftGrabPosition(Position position)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            LeftGrabPositions.Remove(position);
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void LeftGrab()
        {

            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

            var temp = CurrentRecipe.RecipeRunningDirPath;


            if (LeftGrabPositions.Count == 0)
            {
                str = Utils.TryFindResource("PositionsAreEmptyStr", "Positions Are Empty");
                LogService.Warn($"{str}", ModuleName);
                return;
            }
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                Task.Delay(5000).Wait();
                for (int i = 0; i < LeftGrabPositions.Count; i++)
                {
                    if (!motion.GoToPosition(LeftGrabPositions[i]))
                    {
                        break;
                    }
                    var data = SelectedCamera?.GrabOne(500);
                    if (data == null)
                    {
                        str = Utils.TryFindResource("CannotGetImageStr", "Can not Get Image");
                        LogService.Error($"{str}", ModuleName);
                        return;
                    }
                    string imgPath = Path.Combine(CurrentRecipe.RecipeRunningDirPath, $"Top_{i + 1}.bmp");
                    data!.ToBitmap().Save(imgPath, ImageFormat.Bmp);

                    //ICamera camera = CameraService.GetCamera(cameraName);
                    //var lensConfigs = CameraService.GetLensListByCameraKey(markPosition.CameraKey);
                    //LensConfig lens = lensConfigs.FirstOrDefault(x => x.Name == lensName);
                    ////camera.MFTurret.MoveDesignateLens(lens.Magnification);
                    //// var cameraOffset = _cameraService.GetOffsetByCameraAndLens(cameraName, lensName);

                    //if (!camera.IsConnected)
                    //{
                    //    image = null;
                    //    LogService.Error($"camera:{camera.GetKey()} not Connected!", "ICamera");
                    //    return false;
                    //}
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            });

        }
        #endregion

        #region RightGrab
        [ObservableProperty]
        private ObservableCollection<Position> rightGrabPositions = new ObservableCollection<Position>();

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AddRightGrabPosition()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            double x, y, z, theta = 0;
            if (GlobalData.Simulation)
            {
                Random random = new Random();
                x = random.NextDouble() * 10;
                y = random.NextDouble() * 10;
                z = random.NextDouble() * 10;
                theta = random.NextDouble() * 10;
            }
            else
            {
                x = motion.AxisX!.GetPosition();
                y = motion.AxisX!.GetPosition();
                z = motion.AxisZ!.GetPosition();
                theta = motion.AxisR!.GetPosition();
            }
            RightGrabPositions.Add(new Position(x, y, z, theta));
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void ClearRightGrabPosition()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            RightGrabPositions.Clear();
        }
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void DeleteRightGrabPosition(Position position)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            RightGrabPositions.Remove(position);
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void RightGrab()
        {

            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

            var temp = CurrentRecipe.RecipeRunningDirPath;


            if (RightGrabPositions.Count == 0)
            {
                str = Utils.TryFindResource("PositionsAreEmptyStr", "Positions Are Empty");
                LogService.Warn($"{str}", ModuleName);
                return;
            }
            Task.Run(() =>
            {
                Commons.IsBusy = true;
                Task.Delay(5000).Wait();
                for (int i = 0; i < RightGrabPositions.Count; i++)
                {
                    if (!motion.GoToPosition(RightGrabPositions[i]))
                    {
                        break;
                    }
                    var data = SelectedCamera?.GrabOne(500);
                    if (data == null)
                    {
                        str = Utils.TryFindResource("CannotGetImageStr", "Can not Get Image");
                        LogService.Error($"{str}", ModuleName);
                        return;
                    }
                    string imgPath = Path.Combine(CurrentRecipe.RecipeRunningDirPath, $"Top_{i + 1}.bmp");
                    data!.ToBitmap().Save(imgPath, ImageFormat.Bmp);

                    //ICamera camera = CameraService.GetCamera(cameraName);
                    //var lensConfigs = CameraService.GetLensListByCameraKey(markPosition.CameraKey);
                    //LensConfig lens = lensConfigs.FirstOrDefault(x => x.Name == lensName);
                    ////camera.MFTurret.MoveDesignateLens(lens.Magnification);
                    //// var cameraOffset = _cameraService.GetOffsetByCameraAndLens(cameraName, lensName);

                    //if (!camera.IsConnected)
                    //{
                    //    image = null;
                    //    LogService.Error($"camera:{camera.GetKey()} not Connected!", "ICamera");
                    //    return false;
                    //}
                }
            }).ContinueWith(t =>
            {
                Commons.IsBusy = false;
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            });

        }
        #endregion

        #region Template
        [ObservableProperty]
        private GlueTemplateInfo template = new GlueTemplateInfo();

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void CreateTemplateROI()
        {
            if (CurrentFrameData == null)
            {
                LogService.Error("Can not find Image");
                return;
            }
            CreateRectangleROI("Template");
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void ShowTemplateROI()
        {
            ROILayers.DetachAll();

            if (Template != null)
            {
                ImageDisplayService.ClearWindow();

                HOperatorSet.ReadImage(out HObject image, Template.RawImagePath);
                CurrentFrameData = FrameData.FromHObject(image);
                image.Dispose();
            }
            var roi = ROILayers.GetROIByName("Template");
            if (roi == null)
            {
                LogService.Error("Can not find ROI");
                return;
            }
            ROILayers.AttachROI(roi);
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void CreateTemplate()
        {
            if (CurrentFrameData == null)
            {
                LogService.Error("Can not find Image");
                return;
            }
            var roi = ROILayers.GetROIByName("Template");
            if (roi == null)
            {
                LogService.Error("Can not find ROI");
                return;
            }
            var rect = roi.GetRectROI().ToRect();

            string modelExt = Template.IsUseShapeModel ? ".shm" : ".ncm";

            string templateSavePath = Path.Combine(CurrentRecipe.RecipeAttachmentPath, Template.Name, Template.Name + modelExt);
            string templateImageSavePath = Path.Combine(CurrentRecipe.RecipeAttachmentPath, Template.Name, Template.Name + ".bmp");
            string imgPath = Path.Combine(CurrentRecipe.RecipeRunningDirPath, Template.Name, Template.Name + ".bmp");

            if (!Directory.Exists(Path.Combine(CurrentRecipe.RecipeAttachmentPath, Template.Name)))
            {
                Directory.CreateDirectory(Path.Combine(CurrentRecipe.RecipeAttachmentPath, Template.Name));
            }
            if (!Directory.Exists(Path.Combine(CurrentRecipe.RecipeRunningDirPath, Template.Name)))
            {
                Directory.CreateDirectory(Path.Combine(CurrentRecipe.RecipeRunningDirPath, Template.Name));
            }
            CurrentFrameData.ToBitmap().Save(imgPath, ImageFormat.Bmp);

            if (Template.IsUseShapeModel)
            {
                HalconService.CreateShapeModel(imgPath, templateSavePath, templateImageSavePath, rect);
            }
            else
            {
                HalconService.CreateNccModel(imgPath, templateSavePath, templateImageSavePath, rect);
            }
            Template.TemplatePath = templateSavePath;
            Template.TemplateImagePath = templateImageSavePath;
            Template.RawImagePath = imgPath;
            Template.TemplatePosition.X = rect.X + rect.Width / 2f;
            Template.TemplatePosition.Y = rect.Y + rect.Height / 2f;
            Template.RowPixel = rect.Y;
            Template.ColumnPixel = rect.X;
            Template.WidthPixel = rect.Width;
            Template.HeightPixel = rect.Height;
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void ShowTemplate()
        {
            if (Template == null)
            {
                LogService.Error("Can not find Template");
                return;
            }
            ROILayers.DetachAll();
            ImageDisplayService.ClearWindow();

            HOperatorSet.ReadImage(out HObject image, Template.TemplateImagePath);
            CurrentFrameData = FrameData.FromHObject(image);
            image.Dispose();

        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void FindTemplate()
        {
            if (GlobalData.Simulation)
            {
                HOperatorSet.ReadImage(out HObject image, Template.RawImagePath);
                CurrentFrameData = FrameData.FromHObject(image);
              
            }

            if (CurrentFrameData == null)
            {
                LogService.Error("Can not find Image");
                return;
            }
            if (Template == null)
            {
                LogService.Error("Can not find Template");
                return;
            }
            ROILayers.DetachAll();
            ImageDisplayService.ClearWindow();          
          
            ShapeMatchResult? result = null;
           
            if (Template.IsUseShapeModel)
            {
                HalconService.FindOneShapeModel(Template.RawImagePath, Template.TemplatePath, out result, out double score);
            }
            else
            {
                HalconService.FindOneNCCModel(Template.RawImagePath, Template.TemplatePath, out result, out double score);
            }
            if (result != null)
            {
                double width = Template.WidthPixel;
                double height = Template.HeightPixel;
                HOperatorSet.GenRectangle2(out HObject ho_Rectangle, result.Row, result.Column, result.Angle, width / 2.0, height / 2.0);
                //HOperatorSet.GenRectangle2(out HObject ho_Rectangle, 300, 300, 0, 50, 50);
                //ImageDisplayService.AddContour(ho_Rectangle);
                HOperatorSet.SetColor(HWindowHandle, "red");
                HOperatorSet.SetDraw(HWindowHandle, "margin"); // 设置只画轮廓，不填充
                HOperatorSet.DispObj(ho_Rectangle, HWindowHandle);

                ho_Rectangle.Dispose();
            }
        
        }
        #endregion
        public bool CancelTeach()
        {
            return true;
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            if (CurrentRecipe != null && recipe.RecipeName == CurrentRecipe.RecipeName)
                return;

            CurrentRecipe = recipe;
            this.Glue = CurrentRecipe.Glue;
            this.TopGrabPositions = this.Glue.TopGrabPositions;
            this.LeftGrabPositions = this.Glue.LeftGrabPositions;
            this.RightGrabPositions = this.Glue.RightGrabPositions;
            this.Template = this.Glue.Template;
           

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        public bool RunTeach()
        {
            return true;
        }

        public bool SaveRecipeData()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            if (CurrentRecipe == null)
            {
                str = Utils.TryFindResource("CurrentRecipeIsNullStr", "Current Recipe Is Null");
                LogService.Error("Current recipe is null", ModuleName);
                return false;
            }
            CurrentRecipe.Glue.TopGrabPositions = this.TopGrabPositions;
            CurrentRecipe.Glue.LeftGrabPositions = this.LeftGrabPositions;
            CurrentRecipe.Glue.RightGrabPositions = this.RightGrabPositions;
            CurrentRecipe.Glue.Template = this.Template;

            try
            {
                SaveRecipeDataEvent?.Invoke(CurrentRecipe);
            }
            catch (Exception ex)
            {
                LogService.Error($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
                return false;
            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {

        }
        public void LoadedView(object sender, RoutedEventArgs e)
        {

        }
    }
}
