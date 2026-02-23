using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Sensor;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;


namespace JZNB.AOI.Service.VisionService
{
    public class SynthesisService
    {
        IHeightMeasureSensorService _heightMeasureSensorService;
        ICameraService _cameraService;
        IMotionService _motionService;
        public SynthesisService()
        {
            _heightMeasureSensorService = NavContainer.NavService.Services.GetService<IHeightMeasureSensorService>();
            _cameraService = NavService.Services?.GetService<ICameraService>();
            _motionService = NavService.Services?.GetService<IMotionService>();
        }
        BlockingCollection<FrameData> _images = new BlockingCollection<FrameData>();

        /// <summary>
        /// 去一个点测高，out 测高值
        /// </summary>
        /// <param name="mark">去测高的位置</param>
        /// <param name="motionService"></param>
        /// <param name="heightMeasure"></param>
        /// <param name="heightValue"></param>
        /// <param name="offsetX">如果有偏移量方向X(向量)，可以在测高失败的时候往那个方向移动然后再测高</param>
        /// <param name="offsetY">如果有偏移量方向Y(向量)，可以在测高失败的时候往那个方向移动然后再测高</param>
        /// <returns></returns>
        public static bool HeightMeasure(Position3D mark, IMotionService motionService, IHeightMeasureSensorService heightMeasure,out double heightValue,double offsetX = 0,double offsetY = 0, double offsetStep = 0.1, int offsetTimes = 10)
        {
            heightValue = 0;
            var measurePos = mark.DeepCopy();
            if(offsetX < 0)
            {
                offsetStep = -offsetStep;
            }
            if(offsetY < 0)
            {
                offsetStep = -offsetStep;
            }
            if (!heightMeasure.IsConnected)
                return false;
            try
            {
                measurePos.X = measurePos.X - offsetX;
                measurePos.Y = measurePos.Y - offsetY;
                int count = 0;
                while(count < offsetTimes)
                {
                    measurePos.X = offsetStep * count;
                    motionService.AxesAbsMove3D(mark);
                    var res = heightMeasure.StartOneAcquisition();
                    //判断条件
                    if(res.effectivePercentage > 0 &&  Math.Abs(res.measureValue - 1800)<200) 
                    {
                        heightValue = res.measureValue;
                        count = offsetTimes;
                        return true;

                    }
                    count++;

                }
                if(count == offsetTimes)
                {
                    LogService.Instance.Error("测高失败！", "HeightMeasure");
                    return false;
                }



            }
            catch(Exception ex)
            {
                LogService.Instance.Error(ex.ToString(), "HeightMeasure");
            }
            

            return true;
        }


        private void GrabAll(string cameraKey,List<MarkPosition> marks)
        {
            var camera = _cameraService.GetCamera(cameraKey);   
            if (camera == null)
            {
                return;
            }
            camera.StartIOGrab();

            //todo运动点位
            camera.StopGrabbing();
        }

        public static bool GetCameraSize(string cameraKey, out Position2D size)
        {
            size = new Position2D();
            ICameraService cameraService = NavService.Services?.GetService<ICameraService>();
            var camera = cameraService.GetCamera(cameraKey);
            if (camera == null)
            {
                return false;
            }
            size.X = camera.Config.Width;
            size.Y = camera.Config.Height;
            return true;
        }
        public static Position2D GetCameraScale(string cameraKey,string lensKey)
        {
            var res = new Position2D();
            ICameraService cameraService = NavService.Services?.GetService<ICameraService>();
            var scale = cameraService.GetPixelEquivalentByCameraAndLens(cameraKey, lensKey);
            res.X = scale.X;
            res.Y = scale.Y;
            return res;
        }

        /// <summary>
        /// 切换镜头
        /// </summary>
        /// <param name="cameraKey"></param>
        /// <param name="lensKey"></param>
        /// <returns></returns>
        public static bool ChangeLens(string cameraKey, string lensKey)
        {
            var cameraService = NavService.Services?.GetService<ICameraService>();
            try
            {
                var cameara = cameraService.GetCamera(cameraKey);
                if (cameara.MFTurret.TurretConfig.CurrentLens.Name == lensKey)
                {
                    return true;
                }
                return cameraService.SwitchToLens(cameraKey, lensKey);
            }
            catch (Exception e)
            {
                LogService.Instance.Error(e.ToString(), "ChangeLens");
                return false;
            }
        }

        public static FrameData Move3DAnGrabOne(Position3D pos,string cameraKey )
        {
            if(pos == null)
            {
                return null;
            }
            ICameraService cameraService = NavService.Services?.GetService<ICameraService>();
            IMotionService motionService = NavService.Services?.GetService<IMotionService>();
            if(!cameraService.GetCamera(cameraKey).IsConnected)
            {
                LogService.Instance.Error("相机未连接！", "SynthesisService");
                return null;
            }
            if (motionService.AxesAbsMove3D(pos))
            {
                LogService.Instance.Error("运动失败！", "SynthesisService");
                return null;
            }
            return cameraService.GetImageByCameraKey(cameraKey);

        }
        /// <summary>
        /// 运动到mark点位置并且切换对应镜头，抓取一张图片并且返回
        /// </summary>
        /// <param name="mark"></param>
        /// <returns></returns>
        public static FrameData MoveMarkAnGrabOne(MarkPosition mark)
        {
            if (mark == null)
            {
                return null;
            }
            ICameraService cameraService = NavService.Services?.GetService<ICameraService>();
            IMotionService motionService = NavService.Services?.GetService<IMotionService>();
            if (!cameraService.GetCamera(mark.CameraKey).IsConnected)
            {
                LogService.Instance.Error("相机未连接！", "SynthesisService");
                return null;
            }
            if(ChangeLens(mark.CameraKey,mark.LensKey) == false)
            {
                LogService.Instance.Error("镜头切换失败！", "SynthesisService");
                return null;
            }
            if (motionService.AxesAbsMove3D(mark))
            {
                LogService.Instance.Error("运动失败！", "SynthesisService");
                return null;
            }
            return cameraService.GetImageByCameraKey(mark.CameraKey);

        }

        public static Position2D GetMarkStagePosition(MarkPosition mark,double minScore = 0.4)
        {
            Position2D res = new Position2D();
            var img = MoveMarkAnGrabOne(mark);
            if(img == null)
            {
                return null;
            }
            double score = 0;
            ShapeMatchResult result = null;
            if (mark.IsUseShapeModel)
            {
                if (mark.FindShapeModelArg == null)
                    return null;
                HalconService.FindOneShapeModel(img, mark.FindShapeModelArg, out result, out score);
            }
            else
            {
                if (mark.FindShapeModelArg == null)
                    return null;
                HalconService.FindOneNCCModel(img, mark.FindNCCModelArg, out result, out score);
            }

            if (score < minScore)
            {
                LogService.Instance.Error("匹配失败！", "SynthesisService");
                return null;
            }
            var imgPos = new Position2D(result.Column, result.Row);
            var grabPos = new Position2D();

            Position2D cameraSize = new Position2D();
            var scale = SynthesisService.GetCameraScale(mark.CameraKey, mark.LensKey);
            if(SynthesisService.GetCameraSize(mark.CameraKey, out cameraSize)==false)
            {
                return null; 
            }
            var stagePos = HalconService.GetTemplatePosOfStage(imgPos, grabPos, (int)cameraSize.X, (int)cameraSize.Y, scale);

            return res;
        }
        private void GetImagesByI0(string cameraKey)
        {
            var camera = _cameraService.GetCamera(cameraKey);
            if (camera == null)
            {
                return;
            }
            camera.IndexedFrameArrived -= Camera_IndexedFrameArrived;
            camera.IndexedFrameArrived += Camera_IndexedFrameArrived;
        }
        
        private void Camera_IndexedFrameArrived(object? sender, KeyValuePair<DieLocaInfo, FrameData> e)
        {
            var key = e.Key;
            _images.TryAdd(e.Value);
        }

        private void RunGrabAllPosition(string cameraKey)
        {
            var grabCamera = _cameraService.GetCamera(cameraKey);
            //grabCamera.
        }

        /// <summary>
        /// 获取两个相机的位置关系，old - target 用法:targetPos - offset
        /// </summary>
        /// <param name="targetCameraKey"></param>
        /// <param name="tagretLensKey"></param>
        /// <param name="oldCameraKey"></param>
        /// <param name="oldLensKey"></param>
        /// <returns></returns>
        public static Position3D GetOffsetByKey(string targetCameraKey, string tagretLensKey, string oldCameraKey , string oldLensKey)
        {

            SystemCaliData systemCaliData = GlobalData.SystemCaliData;
            var res = new Position3D();
            var targetPos = new Position3D();   
            var oldPos = new Position3D();
            try
            {
                targetPos = systemCaliData.GetCaliPos(targetCameraKey, tagretLensKey);
                oldPos = systemCaliData.GetCaliPos(oldCameraKey, oldLensKey);
            }
            catch (Exception)
            {
                return res;
            }

            res.X = oldPos.X - targetPos.X;
            res.Y = oldPos.Y - targetPos.Y;
            res.Z = oldPos.Z - targetPos.Z;
            return res;
        }
        /// <summary>
        /// 相机镜头相对测高传感器感应位置的偏移量
        /// </summary>
        /// <param name="cameraKey"></param>
        /// <param name="lensKey"></param>
        /// <returns></returns>
        public static Position3D GetOffsetHeighMeasure(string cameraKey, string lensKey)
        {
    
            SystemCaliData systemCaliData = GlobalData.SystemCaliData;
            var heightPos = systemCaliData.GetCalisohPos().MarkPosition;
            var cameraPos = systemCaliData.GetCaliPos(cameraKey, lensKey);
            var offset = new Position3D();
            offset.X = cameraPos.X - heightPos.X;
            offset.Y = cameraPos.Y - heightPos.Y;
            offset.Z = cameraPos.Z - heightPos.Z;

            return offset;
        }

        public static Position3D GetCameraLensZ(string cameraKey, string lensKey)
        {
            SystemCaliData systemCaliData = GlobalData.SystemCaliData;
            Position3D cameraPos = systemCaliData.GetCaliPos(cameraKey, lensKey);
            return cameraPos;
        }

        public static double GetHeightMeasureBaseValue ()
        {

             return GlobalData.SystemCaliData.Soh.BaseValue;
        }


    }

    public static class CsvHelper
    {
        /// <summary>
        /// 将 List 对象导出为 CSV 文件
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="list">数据列表</param>
        /// <param name="filePath">文件路径</param>
        /// <param name="includeHeader">是否包含表头</param>
        /// <param name="delimiter">分隔符，默认逗号</param>
        public static void ExportToCsv<T>(List<T> list, string filePath, bool includeHeader = true, char delimiter = ',')
        {
            if (list == null || list.Count == 0)
                return;

            var csvContent = GenerateCsvContent(list, includeHeader, delimiter);
            File.WriteAllText(filePath, csvContent, Encoding.UTF8);
        }

        /// <summary>
        /// 生成 CSV 字符串内容
        /// </summary>
        public static string GenerateCsvContent<T>(List<T> list, bool includeHeader = true, char delimiter = ',')
        {
            var sb = new StringBuilder();
            var type = typeof(T);
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                               .Where(p => p.CanRead)
                               .ToArray();

            // 写入表头
            if (includeHeader && properties.Length > 0)
            {
                var headers = properties.Select(p => EscapeCsvField(p.Name));
                sb.AppendLine(string.Join(delimiter, headers));
            }

            // 写入数据行
            foreach (var item in list)
            {
                var values = properties.Select(p =>
                {
                    try
                    {
                        var value = p.GetValue(item, null);
                        return EscapeCsvField(value?.ToString() ?? string.Empty);

                    }
                    catch
                    {
                        return null;
                    }

                });
                sb.AppendLine(string.Join(delimiter, values));
            }

            return sb.ToString();
        }

        /// <summary>
        /// CSV 字段转义处理
        /// </summary>
        private static string EscapeCsvField(string field)
        {
            if (string.IsNullOrEmpty(field))
                return string.Empty;

            // 如果字段包含逗号、双引号或换行符，用双引号包围
            if (field.Contains(',') || field.Contains('"') || field.Contains('\n') || field.Contains('\r'))
            {
                // 将字段中的双引号替换为两个双引号
                field = field.Replace("\"", "\"\"");
                return $"\"{field}\"";
            }

            return field;
        }
    }

    public class JsonSerializerHelper
    {
        // 序列化
        public static string SerializeList<T>(List<T> list)
        {
            return JsonSerializer.Serialize(list);
        }

        // 序列化到文件
        public static void SerializeToFile<T>(List<T> list, string filePath)
        {
            var json = JsonSerializer.Serialize(list, new JsonSerializerOptions
            {
                WriteIndented = true // 格式化的JSON
            });
            File.WriteAllText(filePath, json);
        }

        // 反序列化
        public static List<T> DeserializeList<T>(string json)
        {
            return JsonSerializer.Deserialize<List<T>>(json);
        }

        // 从文件反序列化
        public static List<T> DeserializeFromFile<T>(string filePath)
        {

            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<List<T>>(json);
        }
    }
}
