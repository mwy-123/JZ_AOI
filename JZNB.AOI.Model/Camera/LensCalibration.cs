using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera
{
    using CommunityToolkit.Mvvm.ComponentModel;
    using JZNB.AOI.Common;
    using System;
    using System.Collections.ObjectModel;
    using System.Linq;

    /// <summary>
    /// 单个镜头的标定数据
    /// </summary>
    public class LensCalibration : ObservableObject
    {
        private Magnification lensType;
        private Position3D markPosition;
        private bool isCalibrated;

        /// <summary>
        /// 镜头类型
        /// </summary>
        public Magnification LensType
        {
            get => lensType;
            set => SetProperty(ref lensType, value);
        }

        /// <summary>
        /// Mark点在该镜头下十字中心时的机械坐标
        /// </summary>
        public Position3D MarkPosition
        {
            get => markPosition;
            set => SetProperty(ref markPosition, value);
        }

        /// <summary>
        /// 是否已标定
        /// </summary>
        public bool IsCalibrated
        {
            get => isCalibrated;
            set => SetProperty(ref isCalibrated, value);
        }

        public LensCalibration()
        {
            MarkPosition = new Position3D();
        }

        public LensCalibration(Magnification lensType)
        {
            LensType = lensType;
            MarkPosition = new Position3D();
        }
    }

    /// <summary>
    /// 单个相机的标定数据
    /// </summary>
    public class CameraCalibration : ObservableObject
    {
        private CameraType cameraId;
        private string cameraName;
        private ObservableCollection<LensCalibration> lensCalibrations;
        private int _baseLensIndex; // 基准镜头索引

        /// <summary>
        /// 相机ID
        /// </summary>
        public CameraType CameraId
        {
            get => cameraId;
            set => SetProperty(ref cameraId, value);
        }

        /// <summary>
        /// 相机名称
        /// </summary>
        public string CameraName
        {
            get => cameraName;
            set => SetProperty(ref cameraName, value);
        }

        /// <summary>
        /// 各镜头标定数据列表
        /// </summary>
        public ObservableCollection<LensCalibration> LensCalibrations
        {
            get => lensCalibrations;
            set => SetProperty(ref lensCalibrations, value);
        }

        /// <summary>
        /// 基准镜头索引（用于计算其他镜头的偏移量）
        /// </summary>
        public int BaseLensIndex
        {
            get => _baseLensIndex;
            set => SetProperty(ref _baseLensIndex, value);
        }

        public CameraCalibration()
        {
            LensCalibrations = new ObservableCollection<LensCalibration>();
        }

        public CameraCalibration(CameraType cameraId, string cameraName)
        {
            CameraId = cameraId;
            CameraName = cameraName;
            LensCalibrations = new ObservableCollection<LensCalibration>();
        }

        /// <summary>
        /// 获取指定镜头相对于基准镜头的偏移量
        /// </summary>
        public Position3D GetLensOffset(Magnification lenType)
        {
            //if (lensIndex < 0 || lensIndex >= LensCalibrations.Count)
            //    return new Position3D();

            //var baseLens = LensCalibrations[BaseLensIndex];
            //var targetLens = LensCalibrations[lensIndex];

            //return new Position3D(
            //    targetLens.MarkPosition.X - baseLens.MarkPosition.X,
            //    targetLens.MarkPosition.Y - baseLens.MarkPosition.Y,
            //    targetLens.MarkPosition.Z - baseLens.MarkPosition.Z
            //);
            return new Position3D();
        }

        /// <summary>
        /// 获取指定镜头类型的标定数据
        /// </summary>
        public LensCalibration GetLensCalibration(Magnification lensType)
        {
            return LensCalibrations.FirstOrDefault(l => l.LensType == lensType);
        }
    }

    /// <summary>
    /// SOH测高传感器标定数据
    /// </summary>
    public class SohCalibration : ObservableObject
    {
        private string sensorId;
        private Position3D markPosition;  
        private bool isCalibrated;

        /// <summary>
        /// 传感器ID
        /// </summary>
        public string SensorId
        {
            get => sensorId;
            set => SetProperty(ref sensorId, value);
        }

        /// <summary>
        /// Mark点在SOH中心时的机械坐标(XY)
        /// </summary>
        public Position3D MarkPosition
        {
            get => markPosition;
            set => SetProperty(ref markPosition, value);
        }

        /// <summary>
        /// 是否已标定
        /// </summary>
        public bool IsCalibrated
        {
            get => isCalibrated;
            set => SetProperty(ref isCalibrated, value);
        }

        public SohCalibration()
        {
            MarkPosition = new Position3D();
        }
    }

    /// <summary>
    /// 系统完整标定数据
    /// </summary>
    public class SystemCaliData : ObservableObject
    {
        private CameraCalibration whriteCamera;
        private CameraCalibration redCamera;
        private SohCalibration soh;
        private string markPointId;
        private Position3D markPointReference;  // Mark点的参考坐标
        private bool isValid;

        /// <summary>
        /// 相机1标定数据
        /// </summary>
        public CameraCalibration WhriteCamera
        {
            get => whriteCamera;
            set => SetProperty(ref whriteCamera, value);
        }

        /// <summary>
        /// 相机2标定数据
        /// </summary>
        public CameraCalibration RedCamera
        {
            get => redCamera;
            set => SetProperty(ref redCamera, value);
        }

        /// <summary>
        /// SOH传感器标定数据
        /// </summary>
        public SohCalibration Soh
        {
            get => soh;
            set => SetProperty(ref soh, value);
        }

        /// <summary>
        /// Mark点参考坐标
        /// </summary>
        public Position3D MarkPointReference
        {
            get => markPointReference;
            set => SetProperty(ref markPointReference, value);
        }

        /// <summary>
        /// 标定是否有效
        /// </summary>
        public bool IsValid
        {
            get => isValid;
            set => SetProperty(ref isValid, value);
        }

        public SystemCaliData()
        {
            WhriteCamera = new CameraCalibration(CameraType.WhiteLightCamera, "白光相机");
            RedCamera = new CameraCalibration(CameraType.RedLightCamera, "红光相机");
            Soh = new SohCalibration();
            MarkPointReference = new Position3D();
        }

        public Position3D GetCaliPos(string cameraKey, string lensKey)
        {
            // 1. 根据 cameraKey 匹配对应的相机对象
            CameraCalibration targetCamera = cameraKey?.ToLower() switch
            {
                "white" => WhriteCamera,   // 匹配白色相机
                "red" => RedCamera,        // 匹配红色相机
                _ => null                  // 未知Key返回null
            };

            // 2. 防御性检查：如果相机对象为空，抛出异常或返回默认值
            if (targetCamera == null)
            {
                return new Position3D();
            }

            return targetCamera.LensCalibrations.FirstOrDefault(l => l.LensType.ToString() == lensKey).MarkPosition;

        }

    }
}
