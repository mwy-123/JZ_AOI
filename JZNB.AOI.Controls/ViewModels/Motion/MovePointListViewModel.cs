using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Motion;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Motion
{
    public partial class MovePointListViewModel : ViewModelBase
    {
        [ObservableProperty]
        private ObservableCollection<MovePointInfo> movePointInfo;
        [ObservableProperty]
        private MovePointInfo selectedMovePoint;

        [ObservableProperty]
        private string selectedAxisInedx = "ALL";

        [ObservableProperty]
        private ObservableCollection<string> axisInedx;
        public string ModuleName { get; set; } = "MovePointListVM";

        IMotionService motion;
        public MovePointListViewModel(IMotionService motion)
        {
            this.motion = motion;
            MovePointInfo = new ObservableCollection<MovePointInfo>();
            SelectedMovePoint = new MovePointInfo();

            var pointInfo = BaseDBService<MovePointInfo>.Instance!.AsQueryable().ToList();
            foreach (var point in pointInfo)
            {
                MovePointInfo.Add(point);
            }
            AxisInedx = new ObservableCollection<string>() { "ALL", "XY", "XYZ", "X", "Y", "Z", "R" };
        }

        [RelayCommand]
        public void AddPoint()
        {
            MovePointInfo.Add(new MovePointInfo()
            {
                PointName = "Point" + (MovePointInfo.Count + 1).ToString(),
                XPoint = 0,
                YPoint = 0,
                ZPoint = 0,
                RPoint = 0,
            });
        }

        [RelayCommand]
        public void DeletePoint()
        {
            motion.ClosePEGAndLocationMapping();
            MovePointInfo.Remove(SelectedMovePoint);
        }
        [RelayCommand]
        public void ClearPoints()
        {
            MovePointInfo.Clear();
        }
        [RelayCommand]
        public void ReadPoint()
        {
            try
            {
                if (string.IsNullOrEmpty(SelectedAxisInedx))
                {
                    return;
                }

                switch (SelectedAxisInedx)
                {
                    case "ALL":
                        SelectedMovePoint.XPoint = Math.Round(motion.AxisX!.GetPosition(), 4);
                        SelectedMovePoint.YPoint = Math.Round(motion.AxisY!.GetPosition(), 4);
                        SelectedMovePoint.ZPoint = Math.Round(motion.AxisZ!.GetPosition(), 4);
                        SelectedMovePoint.RPoint = Math.Round(motion.AxisR!.GetPosition(), 4);
                        break;
                    case "XY":
                        SelectedMovePoint.XPoint = Math.Round(motion.AxisX!.GetPosition(), 4);
                        SelectedMovePoint.YPoint = Math.Round(motion.AxisY!.GetPosition(), 4);
                        break;
                    case "XYZ":
                        SelectedMovePoint.XPoint = Math.Round(motion.AxisX!.GetPosition(), 4);
                        SelectedMovePoint.YPoint = Math.Round(motion.AxisY!.GetPosition(), 4);
                        SelectedMovePoint.ZPoint = Math.Round(motion.AxisZ!.GetPosition(), 4);
                        break;
                    case "X":
                        SelectedMovePoint.XPoint = Math.Round(motion.AxisX!.GetPosition(), 4);
                        break;
                    case "Y":
                        SelectedMovePoint.YPoint = Math.Round(motion.AxisY!.GetPosition(), 4);
                        break;
                    case "Z":
                        SelectedMovePoint.ZPoint = Math.Round(motion.AxisZ!.GetPosition(), 4);
                        break;
                    case "R":
                        SelectedMovePoint.RPoint = Math.Round(motion.AxisR!.GetPosition(), 4);
                        break;
                    default:
                        LogService.Info($"Aixs {SelectedAxisInedx} read pos fail!");
                        break;
                }
            }

            catch (Exception ex)
            {
                LogService.Info($"Aixs {SelectedAxisInedx} read pos fail!");
            }

        }
        [RelayCommand]
        public void StartMove()
        {
            #region PEG测试
            List<double> x = new List<double>();
            List<double> z = new List<double>();
            List<double> y = new List<double>();

            x.Add(5);
            x.Add(8);
            x.Add(10);
            x.Add(13);
            x.Add(17);
            x.Add(22);
            x.Add(34);
            x.Add(80);
            x.Add(100);
            x.Add(120);

            y.Add(1.06);
            y.Add(1.01);
            y.Add(1.05);
            y.Add(1.03);
            y.Add(1.05);
            y.Add(1.1);
            y.Add(1.08);
            y.Add(1.09);
            y.Add(1.07);
            y.Add(1.3);

            z.Add(-1.06);
            z.Add(-1.01);
            z.Add(-1.05);
            z.Add(-1.03);
            z.Add(-1.05);
            z.Add(-1.1);
            z.Add(-1.08);
            z.Add(-1.09);
            z.Add(-1.07);
            z.Add(-1.3);

            List<Position3D> position3Ds = new List<Position3D>();
            //position3Ds.Add(new Position3D(5, 1.06, -1.06));
            //position3Ds.Add(new Position3D(7, 1.01, -1.04));
            //position3Ds.Add(new Position3D(11, 1.02, -1.02));
            //position3Ds.Add(new Position3D(16, 1.07, -1.11));
            //position3Ds.Add(new Position3D(22, 1.02, -1.12));
            //position3Ds.Add(new Position3D(35, 1.03, -1.46));
            //position3Ds.Add(new Position3D(47, 1.01, -1.25));

            position3Ds.Add(new Position3D(1.06, 5, -1.06));
            position3Ds.Add(new Position3D(1.01, 7, -1.04));
            position3Ds.Add(new Position3D(1.02, 11, -1.02));
            position3Ds.Add(new Position3D(1.07, 16, -1.11));
            position3Ds.Add(new Position3D(1.02, 22, -1.12));
            position3Ds.Add(new Position3D(1.03, 35, -1.46));
            position3Ds.Add(new Position3D(1.01, 47, -1.25));

            ////X,Y,Z运动到飞拍点位起点
            //motion.AxisX.MoveAbsolute(x[0]);
            //motion.AxisZ.MoveAbsolute(-1.1);
            ////写入飞拍的数据和Z轴位置跟随数据，开启PEG功能
            //motion.InterpolationMoveDirY(position3Ds);
            //X轴运动到飞拍的终点
            //motion.AxisX.MoveAbsolute(x.LastOrDefault());
            ////关闭PEG功能和XZ的位置映射关系
            //motion.ClosePEGAndLocationMapping();
            return;
            #endregion

            if (string.IsNullOrEmpty(SelectedAxisInedx))
            {
                return;
            }
            Task.Run(() =>
            {
                try
                {

                    switch (SelectedAxisInedx)
                    {
                        case "ALL":
                            Position pos = new Position()
                            {
                                X = SelectedMovePoint.XPoint,
                                Y = SelectedMovePoint.YPoint,
                                Z = SelectedMovePoint.ZPoint,
                                Theta = SelectedMovePoint.RPoint,
                            };
                            motion.AxesAbsMoveAll(pos);
                            break;
                        case "XY":
                            Position2D pos2D = new Position2D()
                            {
                                X = SelectedMovePoint.XPoint,
                                Y = SelectedMovePoint.YPoint,
                            };
                            motion.AxesAbsMove2D(pos2D);
                            break;
                        case "XYZ":
                            Position3D pos3D = new Position3D()
                            {
                                X = SelectedMovePoint.XPoint,
                                Y = SelectedMovePoint.YPoint,
                                Z = SelectedMovePoint.ZPoint,
                            };
                            motion.AxesAbsMove3D(pos3D);
                            break;
                        case "X":
                            motion.AxisX!.MoveAbsolute(SelectedMovePoint.XPoint);
                            break;
                        case "Y":
                            motion.AxisY!.MoveAbsolute(SelectedMovePoint.YPoint);
                            break;
                        case "Z":
                            motion.AxisZ!.MoveAbsolute(SelectedMovePoint.ZPoint);
                            break;
                        case "R":
                            motion.AxisR!.MoveAbsolute(SelectedMovePoint.RPoint);
                            break;
                        default:
                            LogService.Info($"Aixs {SelectedAxisInedx} abs move fail!", ModuleName);
                            break;
                    }
                }
                catch (Exception ex)
                {

                    LogService.Info($"Aixs {SelectedAxisInedx} abs move fail!" + ex.Message, ModuleName);
                }
            });

        }

        [RelayCommand]
        public void SavePoints()
        {
            if (!BaseDBService<MovePointInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(MovePointInfo)))
            {

                LogService.Error($"save MovePoint fail", ModuleName);
                return;
            }

            if (BaseDBService<MovePointInfo>.Instance!.AsInsertable(MovePointInfo.ToList()).ExecuteCommand() > 0)
            {
                LogService.Info("Save MovePoint success", ModuleName);
            }
            else
            {
                LogService.Error("save MovePoint fail", ModuleName);
            }
        }
    }
}
