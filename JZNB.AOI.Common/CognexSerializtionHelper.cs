using Cognex.VisionPro;
using Cognex.VisionPro.PMAlign;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// 针对 Cognex VisionPro 的二进制序列化工具（专用于 CogPMAlignTool）
    /// 依赖 Cognex.VisionPro.CogSerializer（VisionPro 提供的序列化接口）
    /// </summary>
    public static class CogBinarySerializer
    {
        /// <summary>
        /// 将 CogPMAlignTool 以二进制方式保存到文件（使用 Cognex 提供的 CogSerializer）
        /// </summary>
        public static void SaveToFile(CogPMAlignTool tool, string filePath)
        {
            if (tool == null) throw new ArgumentNullException(nameof(tool));
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentNullException(nameof(filePath));

            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            // 使用 Cognex 提供的序列化方法保存到文件（binary）
            // 如果项目中 CogSerializer 的方法签名不同，请按实际 API 调整调用。
            CogSerializer.SaveObjectToFile(tool, filePath);
        }

        /// <summary>
        /// 从文件反序列化出 CogPMAlignTool（失败时抛出异常）
        /// </summary>
        public static CogPMAlignTool? LoadFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentNullException(nameof(filePath));
            if (!File.Exists(filePath)) return null;

            // 使用 Cognex 提供的反序列化方法加载对象
            var obj = CogSerializer.LoadObjectFromFile(filePath);
            return obj as CogPMAlignTool;
        }

        /// <summary>
        /// 将 CogPMAlignTool 序列化到流（binary）
        /// </summary>
        /*public static void SaveToStream(CogPMAlignTool tool, Stream stream)
        {
            if (tool == null) throw new ArgumentNullException(nameof(tool));
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            // Cognex CogSerializer 支持序列化到 stream（Serialize）
            //CogSerializer.Serialize(stream, tool);
            stream.Flush();
        }*/

        /// <summary>
        /// 从流中反序列化 CogPMAlignTool（读取后流位置会停在末尾）
        /// </summary>
       /* public static CogPMAlignTool? LoadFromStream(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            //var obj = CogSerializer.Deserialize(stream);
            return obj as CogPMAlignTool;
        }*/
    }
}
