using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.ViewTool.RecipeTool;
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


        //LeftGrab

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


        //RightGrab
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

            CurrentRecipe = Utils.DeepCopy<MeasureRecipe>(recipe);
            this.Glue = CurrentRecipe.Glue;
            this.TopGrabPositions = this.Glue.TopGrabPositions;
            this.LeftGrabPositions = this.Glue.LeftGrabPositions;
            this.RightGrabPositions = this.Glue.RightGrabPositions;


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
    }
}
