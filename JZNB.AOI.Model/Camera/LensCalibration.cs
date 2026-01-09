
using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;

using SqlSugar;

using System.Collections.ObjectModel;


namespace JZNB.AOI.Model.Camera
{

    /// <summary>
    /// 单个镜头的标定数据
    /// </summary>
    [SugarTable("LensCalibration")]
    public class LensCalibration : ObservableObject
    {
        private Magnification lensType;
        private Position3D markPosition;
        private bool isCalibrated;

        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int LensCaliId { get; set; }

        /// <summary>
        /// 外键 - 关联相机标定ID
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public int CameraCaliId { get; set; }

        /// <summary>
        /// 镜头类型
        /// </summary>
        public Magnification LensType
        {
            get => lensType;
            set => SetProperty(ref lensType, value);
        }

        /// <summary>
        /// Mark点在该镜头下十字中心时的机械坐标（JSON存储）
        /// </summary>
        [SugarColumn(IsJson = true, ColumnDataType = "nvarchar(500)")]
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
    [SugarTable("CameraCalibration")]
    public class CameraCalibration : ObservableObject
    {
        private CameraType cameraId;
        private string cameraName;


        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int CameraCaliId { get; set; }


        public int SystemCaliDataId { get; set; }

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
        /// 各镜头标定数据列表（一对多导航属性）
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToMany, nameof(LensCalibration.CameraCaliId))]
        public List<LensCalibration> LensCalibrationList { get; set; }

        /// <summary>
        /// 用于UI绑定的ObservableCollection（不存数据库）
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public ObservableCollection<LensCalibration> LensCalibrations
        {
            get => new ObservableCollection<LensCalibration>(LensCalibrationList ?? new List<LensCalibration>());
            set => LensCalibrationList = value?.ToList() ?? new List<LensCalibration>();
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
    [SugarTable("SohCalibration")]
    public class SohCalibration : ObservableObject
    {
        private string sensorId;
        private Position3D markPosition;
        private bool isCalibrated;

        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int SohCaliId { get; set; }

        //todo 临时设置默认值
        public double BaseValue { get; set; } = 0  ;
        /// <summary>
        /// 外键 - 关联系统标定数据ID
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public int SystemCaliDataId { get; set; }

        /// <summary>
        /// 传感器ID
        /// </summary>
        [SugarColumn(Length = 100, IsNullable = true)]
        public string SensorId
        {
            get => sensorId;
            set => SetProperty(ref sensorId, value);
        }

        /// <summary>
        /// Mark点在SOH中心时的机械坐标（JSON存储）
        /// </summary>
        [SugarColumn(IsJson = true, ColumnDataType = "nvarchar(500)")]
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
    [SugarTable("SystemCaliData")]
    public class SystemCaliData : ObservableObject
    {
        private Position3D markPointReference;
        private bool isValid;

        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int SystemCaliDataId { get; set; }

        /// <summary>
        /// Mark点参考坐标（JSON存储）
        /// </summary>
        [SugarColumn(IsJson = true, ColumnDataType = "nvarchar(500)")]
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

        // ========== 导航属性 ==========

        /// <summary>
        /// 相机标定数据列表（一对多）
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToMany, nameof(CameraCalibration.SystemCaliDataId))]
        public List<CameraCalibration> Cameras { get; set; }

        /// <summary>
        /// SOH传感器标定数据（一对一）
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToOne, nameof(SohCalibration.SystemCaliDataId))]
        public SohCalibration Soh { get; set; }

        // ========== 便捷属性 ==========

        /// <summary>
        /// 白光相机标定数据
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public CameraCalibration WhiteCamera =>
            Cameras?.FirstOrDefault(c => c.CameraId == CameraType.WhiteLightCamera);

        /// <summary>
        /// 红光相机标定数据
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public CameraCalibration RedCamera =>
            Cameras?.FirstOrDefault(c => c.CameraId == CameraType.RedLightCamera);

        public SystemCaliData()
        {
            Cameras = new List<CameraCalibration>();
            MarkPointReference = new Position3D();
        }

        /// <summary>
        /// 初始化默认相机数据
        /// </summary>
        public void InitializeDefaultCameras()
        {
            Cameras = new List<CameraCalibration>
            {
                new CameraCalibration(CameraType.WhiteLightCamera, "白光相机"),
                new CameraCalibration(CameraType.RedLightCamera, "红光相机")
            };
            Soh = new SohCalibration();
        }

        public Position3D GetCaliPos(string cameraKey, string lensKey)
        {
            // 1. 根据 cameraKey 匹配对应的相机对象
            CameraCalibration targetCamera = cameraKey?.ToLower() switch
            {
                "whitelightcamera" => WhiteCamera,   // 匹配白色相机
                "redlightcamera" => RedCamera,        // 匹配红色相机
                _ => null                  // 未知Key返回null
            };

            // 2. 防御性检查：如果相机对象为空，抛出异常或返回默认值
            if (targetCamera == null)
            {
                return new Position3D();
            }

            Magnification magnification = new Magnification();
            switch (lensKey)
            {
                case "白光10X镜头":
                case "红光10X镜头":
                    magnification = Magnification.Lens_10X;
                    break;
                case "白光5X镜头":
                case "红光5X镜头":
                    magnification = Magnification.Lens_5X;
                    break;

                case "白光2X镜头":
                case "红光2X镜头":
                    magnification = Magnification.Lens_2X;
                    break;
                default:
                    break;
            }

            LensCalibration lensCalibration =  targetCamera.LensCalibrations.Where(l => l.LensType == magnification).First();
            return lensCalibration.MarkPosition;
        }

        public SohCalibration GetCalisohPos()
        {
            return Soh;
        }

    }
}
