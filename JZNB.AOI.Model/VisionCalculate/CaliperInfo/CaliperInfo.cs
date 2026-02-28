using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera.ROI;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.VisionCalculate.CaliperInfo
{
    /// <summary>
    /// 卡尺信息类 - 包含卡尺的完整信息（用于集合管理）
    /// </summary>
    public class CaliperInfo
    {

        /// <summary>
        /// 创建模板的ROI
        /// </summary>
        public RoiItem ShapeModeRoi { get; set; } = new RoiItem();

        /// <summary>
        /// 创建模板的句柄
        /// </summary>

        public HTuple shapeModeHandle { get; set; } = new HTuple();

        /// <summary>
        /// 是否是边缘检测模板
        /// </summary>

        public bool IsShapeMode { get; set; }
        /// <summary>
        /// 卡尺类型
        /// </summary>
        public CaliperType ToolType { get; set; }

        #region 参数
        public List<RakeParam> RakeParams { get; set; } = new();

        #endregion
    }
    /// <summary>
    /// 用于序列化保存的卡尺信息
    /// </summary>
    public class CaliperSave
    {
        public RoiItem ShapeModeRoi { get; set; } = new RoiItem();
        public string ShapeModeHandlePath { get; set; } = string.Empty;

        /// <summary>
        /// 卡尺类型
        /// </summary>
        public CaliperType ToolType { get; set; }

        #region 参数
        public List<RakeParam> RakeParams { get; set; } = new();

        public bool IsShapeMode { get; set; } = true;
        #endregion

        public bool GetShapeModeHandle(out HTuple hTuple)
        {
            hTuple = new HTuple();

            if (File.Exists(ShapeModeHandlePath) == false)
            {
                return false;
            }

            try
            {
                hTuple.Dispose();
                HOperatorSet.ReadShapeModel(ShapeModeHandlePath, out hTuple);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        public bool GetNCCModeHandle(out HTuple hTuple)
        {
            hTuple = new HTuple();

            if (File.Exists(ShapeModeHandlePath) == false)
            {
                return false;
            }

            try
            {
                hTuple.Dispose();
                HOperatorSet.ReadNccModel(ShapeModeHandlePath, out hTuple);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public CaliperInfo GetCaliperInfo()
        {
            CaliperInfo caliperInfo = new CaliperInfo();
            HTuple hTuple = new HTuple();
            if (IsShapeMode)
            {
                if (GetShapeModeHandle(out hTuple) == false)
                {
                    caliperInfo = null;
                    return caliperInfo;
                }

            }
            else
            {
                if (GetNCCModeHandle(out hTuple) == false)
                {
                    caliperInfo = null;
                    return caliperInfo;
                }
            }
            caliperInfo.IsShapeMode = IsShapeMode;
            caliperInfo.ToolType = ToolType;
            caliperInfo.ShapeModeRoi = ShapeModeRoi;
            caliperInfo.shapeModeHandle = hTuple;
            caliperInfo.RakeParams = RakeParams;
            return caliperInfo;
        }
    }

    public class RakeParam
    {
        public RoiItem RoiItem { get; set; }
        public RakeCaliperInfo RakeInfo { get; set; } = new RakeCaliperInfo();
        public CircleCaliperInfo CircleInfo { get; set; } = new CircleCaliperInfo();

    }

    /// <summary>
    /// 卡尺事件参数
    /// </summary>
    public class CaliperEventArgs : EventArgs
    {
        public CaliperInfo CaliperInfo { get; set; }
    }

    /// <summary>
    /// 匹配模板参数类
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public class FindModelParam : IDisposable
    {
        public FindModelParam(string modeName)
        {
            ModelName = modeName;
        }

        public FindModelParam()
        {
        }
        /// <summary>
        /// 模板名称
        /// </summary>
        [JsonProperty]
        public string ModelName { get; set; } = string.Empty;

        /// <summary>
        /// 模板ROI
        /// </summary>
        [JsonProperty]
        public RoiItem ShapeModeRoi { get; set; } = new RoiItem();


        /// <summary>
        /// 创建模板时，模板中心坐标（相对于图像坐标系）
        /// </summary>
        [JsonProperty]
        public Position2D ModelCenter { get; set; } = new Position2D();

        private readonly object _lockObj = new object();

        /// <summary>
        /// 模板文件路径
        /// </summary>
        [JsonProperty]
        public string ShapeModeSavePath { get; set; } = string.Empty;


        private HTuple shapeModeHandle = new HTuple();
        /// <summary>
        /// 模板句柄
        /// </summary>
        [XmlIgnore]
        public HTuple ShapeModeHandle
        {
            get
            {
                lock (_lockObj)
                {
                    // 1. 如果句柄有效，直接返回
                    if (IsValidHandle(shapeModeHandle))
                    {
                        return shapeModeHandle;
                    }

                    // 2. 句柄为空，尝试从文件读取
                    if (!string.IsNullOrEmpty(ShapeModeSavePath) && File.Exists(ShapeModeSavePath))
                    {
                        try
                        {
                            HOperatorSet.ReadShapeModel(ShapeModeSavePath, out shapeModeHandle);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"读取模板失败: {ex.Message}");
                            shapeModeHandle = new HTuple();
                        }
                    }

                    return shapeModeHandle;
                }
            }
            set
            {
                lock (_lockObj)
                {
                    // 1. 释放旧句柄
                    ClearHandle();

                    // 2. 赋新值
                    shapeModeHandle = value ?? new HTuple();
                }
            }
        }



        /// <summary>
        /// 获取模板句柄文件完整路径 (.shm)
        /// </summary>
        private string GetShapeModelFilePath()
        {
            if (string.IsNullOrEmpty(ShapeModeSavePath) || string.IsNullOrEmpty(ModelName))
                return string.Empty;

            return Path.Combine(ShapeModeSavePath, $"{ModelName}.shm");
        }

        /// <summary>
        /// 获取JSON配置文件完整路径
        /// </summary>
        private string GetJsonFilePath()
        {
            if (string.IsNullOrEmpty(ShapeModeSavePath) || string.IsNullOrEmpty(ModelName))
                return string.Empty;

            return Path.Combine(ShapeModeSavePath, $"{ModelName}.json");
        }

        /// <summary>
        /// 判断句柄是否有效
        /// </summary>
        public bool IsValidHandle(HTuple handle)
        {
            return handle != null && handle.Length > 0;
        }

        /// <summary>
        /// 句柄是否有效（只读属性）
        /// </summary>
        public bool HasValidHandle => IsValidHandle(shapeModeHandle);

        /// <summary>
        /// 清除/释放句柄
        /// </summary>
        public void ClearHandle()
        {
            lock (_lockObj)
            {
                if (IsValidHandle(shapeModeHandle))
                {
                    try
                    {
                        HOperatorSet.ClearShapeModel(shapeModeHandle);
                    }
                    catch { }
                }
                shapeModeHandle = new HTuple();
            }
        }


        #region 文件操作
        /// <summary>
        /// 保存模板到文件
        /// </summary>
        /// <returns>是否保存成功</returns>
        public bool SaveToFile(SelectDieCorner selectDieCorner)
        {
            try
            {
                // 1. 检查路径
                if (string.IsNullOrEmpty(ShapeModeSavePath))
                {
                    LogService.Instance.Error("模板保存路径为空，无法保存模板。");
                    return false;
                }

                // 2. 检查模板名称
                if (string.IsNullOrEmpty(ModelName))
                {
                    LogService.Instance.Error("模板名称为空，无法保存模板。");
                    return false;
                }

                // 3. 确保目录存在
                if (!Directory.Exists(ShapeModeSavePath))
                {
                    Directory.CreateDirectory(ShapeModeSavePath);
                }

                // 4. 保存模板句柄 (.shm 文件)
                if (HasValidHandle)
                {
                    string shmFilePath = GetShapeModelFilePath();
                    HOperatorSet.WriteShapeModel(shapeModeHandle, shmFilePath);
                    LogService.Instance.Info($"模板句柄已保存: {shmFilePath}");
                }
                else
                {
                    LogService.Instance.Warn($"模板 [{ModelName}] 句柄无效，跳过模板句柄保存。");
                }

                // 5. 保存ROI（使用RoiItem自带的SaveToFile方法）
                if (ShapeModeRoi != null)
                {
                    // 设置ROI名称（如果未设置）
                    if (string.IsNullOrEmpty(ShapeModeRoi.RoiName))
                    {
                        ShapeModeRoi.RoiName = $"{ModelName}_Roi";
                    }
                    ShapeModeRoi.SaveRegion(ShapeModeSavePath, selectDieCorner);
                }

                // 6. 保存整个FindModelParam的JSON配置
                string jsonFilePath = GetJsonFilePath();
                var settings = new JsonSerializerSettings
                {
                    Formatting = Formatting.Indented,
                    NullValueHandling = NullValueHandling.Ignore
                };
                string json = JsonConvert.SerializeObject(this, settings);
                string findModelParamPath = Path.Combine(ShapeModeSavePath, $"{ModelName}_FindModelParam.json");
                File.WriteAllText(findModelParamPath, json);
                LogService.Instance.Info($"模板配置已保存: {jsonFilePath}");

                return true;
            }
            catch (HalconException hex)
            {
                LogService.Instance.Error($"保存模板Halcon操作失败: {hex.GetErrorMessage()}");
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"保存模板文件失败: {ex.Message}");
                return false;
            }
        }


        /// <summary>
        /// 从文件夹加载模板（强制重新加载）
        /// </summary>
        /// <param name="folderPath">文件夹路径（可选，为空则使用ShapeModeHandlePath）</param>
        /// <returns>是否加载成功</returns>
        public bool LoadFromFile(string folderPath = null)
        {
            lock (_lockObj)
            {
                // 如果传入了路径，更新路径
                if (!string.IsNullOrEmpty(folderPath))
                {
                    ShapeModeSavePath = folderPath;
                }

                // 检查路径
                if (string.IsNullOrEmpty(ShapeModeSavePath) || !Directory.Exists(ShapeModeSavePath))
                {
                    LogService.Instance.Error($"模板文件夹不存在: {ShapeModeSavePath}");
                    return false;
                }

                try
                {
                    // 先释放旧的句柄
                    ClearHandle();

                    // 读取模板句柄
                    string shmFilePath = GetShapeModelFilePath();
                    if (File.Exists(shmFilePath))
                    {
                        HOperatorSet.ReadShapeModel(shmFilePath, out shapeModeHandle);
                    }

                    // 读取ROI Region
                    if (ShapeModeRoi != null && !string.IsNullOrEmpty(ShapeModeRoi.RoiName))
                    {
                        string regionPath = Path.Combine(ShapeModeSavePath, $"{ShapeModeRoi.RoiName}.reg");
                        if (File.Exists(regionPath))
                        {
                            HOperatorSet.ReadRegion(out HObject region, regionPath);
                            ShapeModeRoi.Region?.Dispose();
                            ShapeModeRoi.Region = region;
                        }
                    }

                    return IsValidHandle(shapeModeHandle);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"加载模板失败: {ex.Message}");
                    shapeModeHandle = new HTuple();
                    return false;
                }
            }
        }

        /// <summary>
        /// 从JSON文件加载FindModelParam对象
        /// </summary>
        /// <param name="jsonFilePath">JSON文件完整路径</param>
        /// <returns>加载的对象，失败返回null</returns>
        public static FindModelParam LoadFromJsonFile(string jsonFilePath)
        {
            try
            {
                if (!File.Exists(jsonFilePath))
                {
                    LogService.Instance.Error($"配置文件不存在: {jsonFilePath}");
                    return null;
                }

                string json = File.ReadAllText(jsonFilePath);
                var param = JsonConvert.DeserializeObject<FindModelParam>(json);

                if (param != null)
                {
                    // 从JSON文件路径推断文件夹路径
                    param.ShapeModeSavePath = Path.GetDirectoryName(jsonFilePath);

                    // 加载模板句柄和ROI
                    param.LoadFromFile();
                }

                return param;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"加载模板配置失败: {ex.Message}");
                return null;
            }
        }

        public void Dispose()
        {
            ShapeModeRoi?.Dispose();
            ClearHandle();
            GC.SuppressFinalize(this);
        }
        #endregion
    }
}
