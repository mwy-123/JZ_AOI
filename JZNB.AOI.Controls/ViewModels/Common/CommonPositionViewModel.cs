using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.Camera.CaliBoard;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Motion;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Controls.ViewModels.Common
{
    public partial class CommonPositionViewModel : ViewModelBase
    {
        private string logModule = "InOutViewModel";
        [ObservableProperty]
        private ObservableCollection<CommonPosition>? commonPositionItem;

        [ObservableProperty]
        private CommonPosition? selectedCommonPosition;

        IMotionService? motion;
        MotionSafetyController? motionSafety;
        public CommonPositionViewModel(IMotionService motion, MotionSafetyController? motionSafety)
        {
            CommonPositionItem = new ObservableCollection<CommonPosition>();
            this.motion = motion;
            this.motionSafety = motionSafety;
            List<CommonPosition> positions = GlobalData.CommonPositions.Select(p => new CommonPosition
            {
                Name = p.Name,
                X = p.X,
                Y = p.Y,
                Z = p.Z,
                R = p.R
            }).ToList();
            //List<CommonPosition> positions = GlobalData.CommonPositions.ToList();
            foreach (var point in positions)
            {
                CommonPositionItem.Add(point);
            }

        }

        [RelayCommand]
        public async Task UpdateSelectedPos(CommonPosition? position)
        {
            await Task.Run(() =>
             {
                 if (position == null) return;
                 LogService.Info($"UpdateSelectedPos:{position.Name}", logModule);
                 position.X = motion!.AxisX!.GetPosition();
                 position.Y = motion!.AxisY!.GetPosition();
                 position.Z = motion!.AxisZ!.GetPosition();
                 position.R = motion!.AxisR!.GetPosition();
             });

        }
        [RelayCommand]
        public void AddPositon()
        {
            CommonPositionItem!.Add(new CommonPosition { Name = $"Name{CommonPositionItem.Count + 1}" });
        }
        [RelayCommand]
        public void DeletePosition(CommonPosition? position)
        {
            if (position == null) return;
            MessageBoxResult result = MessageBox.Show("确定要删除当前点位吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                LogService.Info($"DeletePosition:{position.Name}", logModule);
                CommonPositionItem!.Remove(position);
            }
            else
            {
                return;
            }


        }
        [RelayCommand]
        public void DeleteAllPosition()
        {
            MessageBoxResult result = MessageBox.Show("确定要删除所有点位吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                LogService.Info($"Clear All CommonPosition", logModule);
                CommonPositionItem!.Clear();
            }
            else
            {
                return;
            }
        }

        [RelayCommand]
        public void SaveCurPosition(CommonPosition? position)
        {

            //List<Position3D> ds= new List<Position3D>();
            //List<List<Position3D>> ds1= new List<List<Position3D>>();

            //ds.Add(new Position3D(187,242,-33));
            //ds.Add(new Position3D(185,242,-33));
            //ds.Add(new Position3D(183,242,-33));

            //ds1.Add(ds);

            //motion!.InterpolationMoveDirX(ds1);

            //return;

            if (position == null) return;
            int result = BaseDBService<CommonPosition>.Instance!.
                AsUpdateable(position!)
               .WhereColumns(it => new { it.Name })
               .ExecuteCommand();

            if (result > 0)
            {
                GlobalData.CommonPositions = BaseDBService<CommonPosition>.Instance!.AsQueryable().ToList();
                UpdateStageLoadPosition();
                LogService.Info("Save SaveCurPosition success", logModule);
            }
            else
            {
                LogService.Error("save SaveCurPosition fail", logModule);
            }

        }
        [RelayCommand]
        public void SaveAllPosition()
        {

            if (!BaseDBService<CommonPosition>.Instance!.Context.DbMaintenance.TruncateTable(nameof(CommonPosition)))
            {
                LogService.Error($"save SaveAllPosition fail", logModule);
                return;
            }

            if (BaseDBService<CommonPosition>.Instance!.AsInsertable(CommonPositionItem!.ToList()).ExecuteCommand() > 0)
            {
                GlobalData.CommonPositions = BaseDBService<CommonPosition>.Instance!.AsQueryable().ToList();
                UpdateStageLoadPosition();
                LogService.Info("Save SaveAllPosition success", logModule);
            }
            else
            {
                LogService.Error("save SaveAllPosition fail", logModule);
            }

        }
        [RelayCommand]
        public async Task MovePositon(CommonPosition? position)
        {
            await Task.Run(() =>
              {
                  if (position == null) return;
                  if (!motionSafety!.CheckTopPinCylinder())
                  {
                      return;
                  }
                  Position pos = new Position
                  {
                      X = position.X,
                      Y = position.Y,
                      Z = position.Z,
                      Theta = position.R
                  };
                  motion!.AxesAbsMoveAll(pos);
              });
        }
        [RelayCommand]
        public async Task MovePositon2D(CommonPosition? position)
        {
            await Task.Run(() =>
             {
                 if (position == null) return;
                 if (!motionSafety!.CheckTopPinCylinder())
                 {
                     return;
                 }
                 Position2D pos2D = new Position
                 {
                     X = position.X,
                     Y = position.Y
                 };
                 motion!.AxesAbsMove2D(pos2D);
             });

        }
        [RelayCommand]
        public async Task MovePositonX(CommonPosition? position)
        {
            await Task.Run(() =>
             {
                 if (position == null) return;
                 if (!motionSafety!.CheckTopPinCylinder())
                 {
                     return;
                 }
                 motion!.AxisX!.MoveAbsolute(position.X);
             });

        }
        [RelayCommand]
        public async Task MovePositonY(CommonPosition? position)
        {
            await Task.Run(() =>
             {
                 if (position == null) return;
                 if (!motionSafety!.CheckTopPinCylinder())
                 {
                     return;
                 }
                 motion!.AxisY!.MoveAbsolute(position.Y);
             });

        }
        [RelayCommand]
        public async Task MovePositonZ(CommonPosition? position)
        {
            await Task.Run(() =>
             {
                 if (position == null) return;
                 if (!motionSafety!.CheckTopPinCylinder())
                 {
                     return;
                 }
                 motion!.AxisZ!.MoveAbsolute(position.Z);
             });

        }
        [RelayCommand]
        public async Task MovePositonR(CommonPosition? position)
        {
            await Task.Run(() =>
             {
                 if (position == null) return;
                 if (!motionSafety!.CheckTopPinCylinder())
                 {
                     return;
                 }
                 motion!.AxisR!.MoveAbsolute(position.R);
             });

        }

        public void UpdateStageLoadPosition()
        {
            CommonPosition position = GlobalData.CommonPositions.FirstOrDefault(p => p.Name == "LoadPosition")!;
            if (position != null)
            {
                GlobalData.StageLoadPosition = new Position { X = position.X, Y = position.Y, Z = position.Z, Theta = position.R };
            }
        }


    }
}
