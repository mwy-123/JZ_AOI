using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.RotationCenterCali
{
    public class RotationCenterCaliResult : ObservableObject
    {
        /// <summary>
        /// 主键ID
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int RotationCenterCaliID { get; set; }

        /// <summary>
        /// 是否标定成功
        /// </summary>
        private bool success;

        [SugarColumn(IsNullable = true)]
        public bool Success
        {
            get { return success; }
            set { success = value;  OnPropertyChanged(); }
        }


        private CameraType caliBenchmarkCam;

        /// <summary>
        /// 以那个相机作为基准做的旋转中心标定
        /// 后续相机之间的位置关系 也以这个相机为基准
        /// </summary>
        public CameraType CaliBenchmarkCam
        {
            get { return caliBenchmarkCam; }
            set { caliBenchmarkCam = value;  OnPropertyChanged(); }
        }

        /// <summary>
        /// 错误信息
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string ErrorMessage { get; set; } = string.Empty;

        #region 旋转中心坐标
        /// <summary>
        /// 拟合圆圆心行坐标 机械坐标
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double CenterY { get; set; }

        /// <summary>
        /// 拟合圆圆心列坐标 - 机械坐标
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double CenterX { get; set; }

        #endregion

        #region 拟合参数
        /// <summary>
        /// 拟合圆的半径 (mm)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double FitRadiusMm { get; set; }

        [SugarColumn(IsNullable = true)]
        public double FitRadius { get; set; }

        /// <summary>
        /// RMS拟合误差 (pixel)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double RmsError { get; set; }

        /// <summary>
        /// 最大拟合误差 (pixel)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double MaxError { get; set; }

        /// <summary>
        /// 标定点数量
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public int PointCount { get; set; }

        #endregion

        #region 相机与SOH相对坐标关系
        /// <summary>
        /// 白光相机 位于Chunk盘中心时X 机械坐标(mm)
        /// </summary>
        public double WhiteCamChuckCenterX { get; set; }

        /// <summary>
        /// 白光相机 位于Chunk盘中心时Y 机械坐标(mm)
        /// </summary>
        public double WhiteCamChuckCenterY { get; set; }

        /// <summary>
        /// 白光相机 在SohCaliZ 测高数据下 最清晰的Z轴高度(mm)
        /// </summary>
        public double WhiteCameraFocusZ { get; set; }

        /// <summary>
        /// SOH测高传感器  位于Chunk盘中心时X 机械坐标
        /// </summary>
        public double SohChuckCenterX { get; set; }

        /// <summary>
        /// SOH测高传感器  位于Chunk盘中心时Y 机械坐标
        /// </summary>
        public double SohChuckCenterY { get; set; }

        /// <summary>
        /// 当红光白光俩个相机都在最清晰聚焦高度时 SOH测到的高度值(mm)
        /// </summary>
        public double SohCaliZ { get; set; }

        /// <summary>
        /// 红光相机 位于Chunk盘中心时X 机械坐标
        /// </summary>
        public double RedCamChuckCenterX { get; set; }

        /// <summary>
        /// 红光相机 位于Chunk盘中心时Y 机械坐标
        /// </summary>
        public double RedCamChuckCenterY { get; set; }

        /// <summary>
        /// 红光相机  在SohCaliZ 测高数据下 最清晰的Z轴高度(mm)
        /// </summary>
        public double RedCameraFocusZ { get; set; }
        #endregion

        #region 标定参数记录

        /// <summary>
        /// 起始角度 (度)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double StartAngle { get; set; }

        /// <summary>
        /// 结束角度 (度)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double EndAngle { get; set; }

        /// <summary>
        /// 角度步长 (度)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double AngleStep { get; set; }

        /// <summary>
        /// 标定时间
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public DateTime CalibrationTime { get; set; } = DateTime.Now;

        #endregion


        #region 获取相对位置关系方法
        /// <summary>
        /// CameraType 转换为 DevicePosRelation
        /// </summary>
        public DevicePosRelation ToDeviceType(CameraType camera)
        {
            return camera switch
            {
                CameraType.WhiteLightCamera => DevicePosRelation.WhiteLightCamera,
                CameraType.RedLightCamera => DevicePosRelation.RedLightCamera,
                _ => throw new ArgumentException($"未知相机类型: {camera}")
            };
        }

        /// <summary>
        /// 获取指定设备位于Chuck盘中心时的机械坐标
        /// </summary>
        /// <param name="device">设备类型</param>
        /// <returns>Chuck中心时的机械坐标(X, Y)</returns>
        public (double X, double Y) GetDeviceChuckCenterPosition(DevicePosRelation device)
        {
            return device switch
            {
                DevicePosRelation.WhiteLightCamera => (WhiteCamChuckCenterX, WhiteCamChuckCenterY),
                DevicePosRelation.RedLightCamera => (RedCamChuckCenterX, RedCamChuckCenterY),
                DevicePosRelation.SOH => (SohChuckCenterX, SohChuckCenterY),
                _ => throw new ArgumentException($"未知设备类型: {device}")
            };
        }


        /// <summary>
        /// 获取基准相机位于Chuck盘中心时的机械坐标
        /// </summary>
        public (double X, double Y) GetBenchmarkCameraChuckCenterPosition()
        {
            return CaliBenchmarkCam switch
            {
                CameraType.WhiteLightCamera => (WhiteCamChuckCenterX, WhiteCamChuckCenterY),
                CameraType.RedLightCamera => (RedCamChuckCenterX, RedCamChuckCenterY),
                _ => throw new ArgumentException($"未知基准相机类型: {CaliBenchmarkCam}")
            };
        }


        /// <summary>
        /// 获取指定设备相对于基准相机的XY偏移量
        /// </summary>
        /// <param name="device">目标设备</param>
        /// <returns>相对于基准相机的偏移量(mm)</returns>
        /// <remarks>
        /// 计算公式：偏移量 = 目标设备Chuck中心坐标 - 基准相机Chuck中心坐标
        /// </remarks>
        public (double OffsetX, double OffsetY) GetOffsetFromBenchmark(DevicePosRelation device)
        {
            var benchmarkPos = GetBenchmarkCameraChuckCenterPosition();
            var devicePos = GetDeviceChuckCenterPosition(device);

            return (devicePos.X - benchmarkPos.X,devicePos.Y - benchmarkPos.Y);
        }


        /// <summary>
        /// 计算从一个相机切换到另一个相机时的XY补偿量
        /// </summary>
        /// <param name="fromDevice">源相机</param>
        /// <param name="toDevice">目标相机</param>
        /// <returns>需要移动的XY增量(mm)</returns>
        /// <remarks>
        /// 计算公式：补偿量 = 目标设备Chuck中心坐标 - 源设备Chuck中心坐标
        /// 
        /// 示意图：
        /// 源设备看Chuck中心 → 机械坐标为 (100, 200)
        /// 目标设备看Chuck中心 → 机械坐标为 (150, 200)
        /// 补偿量 = (150-100, 200-200) = (50, 0)
        /// 即：要让目标设备看到同一点，机械需要移动 +50mm
        /// </remarks>
        public (double DeltaX, double DeltaY) GetSwitchCompensation(DevicePosRelation fromDevice, DevicePosRelation toDevice)
        {
            var fromPos = GetDeviceChuckCenterPosition(fromDevice);
            var toPos = GetDeviceChuckCenterPosition(toDevice);

            return (toPos.X - fromPos.X,toPos.Y - fromPos.Y);
        }

        /// <summary>
        /// 根据当前设备观察的目标点位置，计算切换到另一设备后需要移动到的机械位置
        /// </summary>
        /// <param name="currentMechanicalX">当前机械X坐标</param>
        /// <param name="currentMechanicalY">当前机械Y坐标</param>
        /// <param name="fromDevice">当前使用的设备</param>
        /// <param name="toDevice">目标设备</param>
        /// <returns>切换后的目标机械坐标</returns>
        /// <remarks>
        /// 场景：当前白光相机正在观察某个点，现在要切换到红光相机观察同一个点
        /// 计算：目标位置 = 当前位置 + (目标设备Chuck中心 - 源设备Chuck中心)
        /// </remarks>
        public (double TargetX, double TargetY) CalculateSwitchPosition(
            double currentMechanicalX,
            double currentMechanicalY,
            DevicePosRelation fromDevice,
            DevicePosRelation toDevice)
        {
            var (deltaX, deltaY) = GetSwitchCompensation(fromDevice, toDevice);

            return (
                currentMechanicalX + deltaX,
                currentMechanicalY + deltaY
            );
        }

        /// <summary>
        /// 根据产品坐标，计算指定设备需要移动到的机械坐标
        /// </summary>
        /// <param name="productX">产品坐标系X(相对于Chuck中心)</param>
        /// <param name="productY">产品坐标系Y(相对于Chuck中心)</param>
        /// <param name="device">使用的设备</param>
        /// <returns>机械坐标</returns>
        public (double MechanicalX, double MechanicalY) ProductToMechanical(
            double productX,
            double productY,
            DevicePosRelation device)
        {
            var chuckCenter = GetDeviceChuckCenterPosition(device);

            return (
                chuckCenter.X + productX,
                chuckCenter.Y + productY
            );
        }


        /// <summary>
        /// 根据机械坐标，计算产品坐标(相对于Chuck中心)
        /// </summary>
        public (double ProductX, double ProductY) MechanicalToProduct(
            double mechanicalX,
            double mechanicalY,
            DevicePosRelation device)
        {
            var chuckCenter = GetDeviceChuckCenterPosition(device);

            return (
                mechanicalX - chuckCenter.X,
                mechanicalY - chuckCenter.Y
            );
        }


        /// <summary>
        /// 获取指定相机的标定对焦Z值
        /// </summary>
        public double GetCalibratedFocusZ(CameraType camera)
        {
            return camera switch
            {
                CameraType.WhiteLightCamera => WhiteCameraFocusZ,
                CameraType.RedLightCamera =>RedCameraFocusZ,
                _ => throw new ArgumentException($"未知相机类型: {camera}")
            };
        }

        /// <summary>
        /// 根据SOH测量值，计算指定相机的最佳对焦Z轴位置
        /// </summary>
        /// <param name="sohMeasuredValue">SOH当前测量值(mm)</param>
        /// <param name="camera">目标相机</param>
        /// <returns>最佳对焦Z轴位置(mm)</returns>
        /// <remarks>
        /// 计算原理：
        /// 标定时：SohCaliZ=10mm 时，白光相机最清晰Z=50mm
        /// 实际时：SOH测得=12mm（产品高了2mm）
        /// 目标Z = 50 + (12-10) = 52mm
        /// 
        /// 公式：目标Z = 标定时最佳Z + (当前SOH值 - 标定SOH值)
        /// </remarks>
        public double CalculateBestFocusZ(double sohMeasuredValue, CameraType camera)
        {
            // 高度变化量 = 当前SOH测量值 - 标定时SOH值
            double deltaHeight = sohMeasuredValue - SohCaliZ;

            // 获取标定时该相机的最佳对焦Z
            double calibratedFocusZ = GetCalibratedFocusZ(camera);

            // 目标Z = 标定时最佳Z + 高度变化量
            return calibratedFocusZ + deltaHeight;
        }

        /// <summary>
        /// 根据SOH测量值，同时计算两个相机的最佳对焦Z
        /// </summary>
        public (double WhiteCameraZ, double RedCameraZ) CalculateBothCameraFocusZ(double sohMeasuredValue)
        {
            return (
                CalculateBestFocusZ(sohMeasuredValue, CameraType.WhiteLightCamera),
                CalculateBestFocusZ(sohMeasuredValue, CameraType.RedLightCamera)
            );
        }
        #endregion
    }
}
