using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Model.Camera.CaliBoard;
using System;
using System.Collections.Generic;
using JZNB.AOI.Logging;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class SOHAdjustCoplanarityViewMode : CameraViewModelBase
    {
        #region 字段
        private ObservableCollection<string> direction;

        public ObservableCollection<string> MyProperty
        {
            get { return direction; }
            set { direction = value; }
        }

        #endregion

        public override string LogSource => "SOHAdjustCoplanarityViewMode";

        private ObservableCollection<SOHPos> sOHPosData;

        public ObservableCollection<SOHPos> SOHPosData
        {
            get { return sOHPosData; }
            set { sOHPosData = value; OnPropertyChanged(); }
        }

        private SOHPos currentSOHPos;

        public SOHPos CurrentSOHPos
        {
            get { return currentSOHPos; }
            set { currentSOHPos = value;  OnPropertyChanged(); }
        }



        [RelayCommand]
        public async Task GetSOH()
        {
            await Task.Run(() =>
            {
                List<double> data = SensorService!.StartOneAcquisition();
            });
        }

        /// <summary>
        /// 添加点位
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        public void AddCurrentPos()
        {
            SOHPos sohpos = new SOHPos()
            {
                X = MotionService!.AxisX!.GetPosition(),
                Y = MotionService!.AxisY!.GetPosition(),
                Index = SOHPosData.Count + 1
            };

            SOHPosData.Add(sohpos);
        }

        [RelayCommand]
        public void UpdateSelectedPos(SOHPos? position)
        {
            if (position == null) return;

            position.X = MotionService!.AxisX!.GetPosition();  // 获取当前X轴位置
            position.Y = MotionService!.AxisY!.GetPosition(); ;  // 获取当前Y轴位置
        }

        [RelayCommand]
        public void DelSelectedPos(SOHPos? position)
        {
            if (position == null) return;
            var selpos = SOHPosData.Where(s => s.Index == position!.Index).First();
            if (selpos != null)
            {
                SOHPosData.Remove(selpos);
            }
        }

        [RelayCommand]
        public void DelAllPos(SOHPos? position)
        {
            SOHPosData.Clear();
        }


        /// <summary>
        /// 移动到该点位
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        [RelayCommand]
        public async Task MoveToSelectedPos(SOHPos? position)
        {
            //优先使用传入的参数，否则使用选中项
           var targetPos = position ?? CurrentSOHPos;

            if (targetPos == null)
            {
                LogService.Instance.Error("未选择需要运动的点位", LogSource);
                MessageBox.Show("请选择要移动的点位", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                IsBusy = true;
                LogService.Instance.Info($"正在移动到点位 {targetPos.Index}...", LogSource);

                // 将同步的运动操作放到后台线程执行，不阻塞UI
                bool res = await Task.Run(() => MotionService!.AxesAbsMove2D(targetPos));

                if (res)
                {
                    LogService.Instance.Info($"成功移动到点位 {targetPos.Index}: X={targetPos.X:F3}, Y={targetPos.Y:F3}", LogSource);
                }
                else
                {
                    MessageBox.Show($"运动到点位 {targetPos.Index} 失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"运动到点位 {targetPos.Index} 失败", LogSource);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"移动到点位异常: {ex.Message}", LogSource);
                MessageBox.Show($"移动失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

    }
}
