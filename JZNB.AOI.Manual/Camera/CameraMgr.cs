using HalconDotNet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Serialization;

namespace JZNB.AOI.Manual.Camera
{
    public class CameraFactory
    {
        public static ICamera GetCameraInstance(CameraParam cameraParam)
        {
            if (cameraParam.CameraBrand == CameraBrand.Euresys)
            {
                try
                {
                    var swirCamera = new Camera_BoPixel((int)CameraBrand.Euresys);
                    return swirCamera;
                }
                catch (Exception ex)
                {
                    throw new ArgumentException("载入相机品牌错误");
                }
            }
            throw new ArgumentException("载入相机品牌错误");
        }

    }
    public class CameraMgr
    {
        #region 单例
        public static CameraMgr GetHandler()
        {
            //线程安全写法
            if (_instance == null)
            {
                lock (lockObject)
                {
                    if (_instance == null)
                    {
                        _instance = new CameraMgr();
                    }
                }
            }
            return _instance;
        }
        private static CameraMgr _instance = null;
        private static readonly object lockObject = new object();
        // 添加 Halcon 图像事件
        public event Action<HImage> ImageGrabbed;
        #endregion


        public CameraMgr()
        {
            ImageGrabbed += OnHalconImageGrabbed;
        }
        private void OnHalconImageGrabbed(HImage image)
        {
            //Dispatcher.Invoke(() =>
            //{
            //    try
            //    {
            //        // 直接设置到 Halcon 窗口
            //        //halconWindow.HalconWindow.DispObj(image);
            //        //halconWindow.SetFullImagePart(); // 自动适应窗口

            //        // 更新状态
            //        //txtStatus.Text = $"图像尺寸: {image.Width} x {image.Height}";
            //    }
            //    catch (Exception ex)
            //    {
            //        //Debug.WriteLine($"显示 Halcon 图像失败: {ex.Message}");
            //    }
            //});
        }


        /// <summary>
        /// 只供类内调用的硬件连接信息
        /// </summary>
        private List<Tuple<string, string, string>> ConnectStatusInfo
        {
            get;
            set;
        } = new List<Tuple<string, string, string>>();
        /// <summary>
        /// 只供类内调用的相机字典
        /// </summary>
        private Dictionary<CameraID, ICamera> CameraList
        {
            get;
            set;
        } = new Dictionary<CameraID, ICamera>();
        /// <summary>
        /// 从配置文件中加载硬件并且初始化连接
        /// </summary>
        /// <param name="offsetX"></param>
        /// <param name="offsetY"></param>
        public void Init()
        {

            ConnectStatusInfo.Clear();
            foreach (var cameraParam in GlobalConfigManager().CameraConfigList.Where(a => a.Enable).ToList())
            {
                try
                {
                    CameraList.Add(cameraParam.CameraID, CameraFactory.GetCameraInstance(cameraParam));
                }
                catch (Exception e)
                {
                    ConnectStatusInfo.Add(new Tuple<string, string, string>($"{cameraParam.CameraID.ToString()}", "Disconnected", "Configuration Error"));

                }
            }
            foreach (var camera in CameraList)
            {
                try
                {
                    if (!camera.Value.OpenCamera())
                    {
                        //ConnectStatusInfo.Add(new Tuple<string, string, string>(Application.Current?.FindResource($"{camera.Key.ToString()}").ToString(), Application.Current?.FindResource("Disconnected").ToString(), Application.Current?.FindResource("ConfigurationError").ToString()));
                        ConnectStatusInfo.Add(new Tuple<string, string, string>($"{camera.Key.ToString()}", "Disconnected", "Configuration Error"));
                    }
                    else
                    {
                        //ConnectStatusInfo.Add(new Tuple<string, string, string>(Application.Current?.FindResource($"{camera.Key.ToString()}").ToString(), Application.Current?.FindResource("Connected").ToString(), Application.Current?.FindResource("Succeed").ToString()));
                        ConnectStatusInfo.Add(new Tuple<string, string, string>($"{camera.Key.ToString()}", "Connected", "Succeed"));
                        //一开始都把它的曝光设置为5，防止过曝
                        camera.Value.SetExposure(5);
                    }
                    // 暂时先屏蔽，后面要重写GlobalTurretManager.GetHandler().UpdataTurretPosIndex后再放开
                    //TurretMgr.GetHandler().UpdataTurretPosIndex += camera.Value.UpdataTurretPosIndex;
                }
                catch (Exception e)
                {
                    ConnectStatusInfo.Add(new Tuple<string, string, string>($"{camera.Key.ToString()}", "Disconnected", "Configuration Error"));
                }

            }
        }
        public CameraParamConfig GlobalConfigManager()
        {
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory; // 程序运行目录
            string relativePath = @"Config/CameraParamConfig.xml";
            string configFullPath = Path.GetFullPath(Path.Combine(baseDirectory, relativePath));
            if (!System.IO.File.Exists(configFullPath))
            {
                CameraParamConfig areaCameraParam = new CameraParamConfig();
                return areaCameraParam;
            }
            Encoding encoding = Encoding.UTF8;
            string xml = File.ReadAllText(configFullPath, encoding);

            XmlSerializer mySerializer = new XmlSerializer(typeof(CameraParamConfig));
            using (MemoryStream ms = new MemoryStream(encoding.GetBytes(xml)))
            {
                using (StreamReader sr = new StreamReader(ms, encoding))
                {
                    //CameraConfigList = mySerializer.Deserialize(sr) as List<AreaCameraParam>;
                    return (CameraParamConfig)mySerializer.Deserialize(sr);
                }
            }
        }
        /// <summary>
        /// 获取对应ID的相机实例
        /// </summary>
        /// <param name="lightID"></param>
        /// <returns>相应相机实例</returns>
        public ICamera GetCameraByID(CameraID cameraID)
        {
            if (CameraList.ContainsKey(cameraID))
            {
                return CameraList[cameraID];
            }
            return null;
        }


        /// <summary>
        /// 获取所有的相机实例
        /// </summary>
        /// <returns>所有的相机实例</returns>
        public Dictionary<CameraID, ICamera> GetAllCamera()
        {
            return CameraList;
        }

        /// <summary>
        /// 判断当前是否含有该ID的相机被启用
        /// </summary>
        /// <param name="cameraID"></param>
        /// <returns>相机启用标志位</returns>
        public bool ContainsCameraByID(CameraID cameraID)
        {
            return CameraList.ContainsKey(cameraID);
        }

        /// <summary>
        /// 获取硬件连接状态的信息（用于WinHardwaresStatus界面展示）
        /// </summary>
        /// <returns>硬件连接信息</returns>
        public List<Tuple<string, string, string>> GetHardWareStatus()
        {
            return ConnectStatusInfo;
        }

        /// <summary>
        /// 打开对应ID的相机
        /// </summary>
        /// <param name="cameraID"></param>
        /// <returns></returns>
        public bool OpenCamera(CameraID cameraID)
        {
            ICamera camera = GetCameraByID(cameraID);
            if (camera == null)
                return false;

            return camera.OpenCamera();
        }

        /// <summary>
        /// 获取对应ID的相机是否连接
        /// </summary>
        /// <param name="lightID"></param>
        public bool GetCameraConnect(CameraID cameraID)
        {
            ICamera camera = GetCameraByID(cameraID);
            if (camera == null)
                return false;

            return camera.IsConnected;
        }
        /// <summary>
        /// 设置增益
        /// </summary>
        /// <param name="lightID"></param>
        public bool SetGain(CameraID cameraID, double gain)
        {
            ICamera camera = GetCameraByID(cameraID);
            if (camera == null)
                return false;
            return camera.SetGain(gain);

        }
        /// <summary>
        /// 设置曝光
        /// </summary>
        /// <param name="lightID"></param>
        public bool SetExposure(CameraID cameraID, double exposure)
        {
            ICamera camera = GetCameraByID(cameraID);
            if (camera == null)
                return false;
            return camera.SetExposure(exposure);
        }
        /// <summary>
        /// 获取增益
        /// </summary>
        /// <param name="lightID"></param>
        public bool GetGain(CameraID cameraID, ref double curGain)
        {
            ICamera camera = GetCameraByID(cameraID);
            if (camera == null)
                return false;
            camera.GetGainRange(ref curGain);
            return true;

        }
        /// <summary>
        /// 获取曝光
        /// </summary>
        /// <param name="lightID"></param>
        public bool GetExposure(CameraID cameraID, ref double curExp)
        {
            ICamera camera = GetCameraByID(cameraID);
            if (camera == null)
                return false;

            return camera.GetExpTimeRange(ref curExp);
        }

        /// <summary>
        /// 获取对应ID的相机是否连接
        /// </summary>
        /// <param name="lightID"></param>
        public HImage StartGrabingByHardwareTrigger(CameraID cameraID)
        {
            ICamera camera = GetCameraByID(cameraID);
            if (camera == null)
                return null;

            return camera.StartGrabingByHardwareTrigger();
        }

    }
    public class CameraParamConfig
    {
        public List<CameraParam> CameraConfigList
        {
            get;
            set;
        } = new List<CameraParam>();

    }
}
