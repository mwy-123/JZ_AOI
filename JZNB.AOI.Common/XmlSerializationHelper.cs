using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZ.AOI.Common
{
    public static class XmlSerializationHelper
    {
        /// <summary>
        /// 将对象序列化为XML文件
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">要序列化的对象</param>
        /// <param name="filePath">XML文件路径</param>
        public static void SerializeToXml<T>(T obj, string filePath)
        {
            try
            {
                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    var serializer = new XmlSerializer(typeof(T));
                    var namespaces = new XmlSerializerNamespaces();
                    namespaces.Add("", ""); // 移除默认命名空间

                    serializer.Serialize(writer, obj, namespaces);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"序列化对象到XML文件时发生错误: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 从XML文件反序列化对象
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="filePath">XML文件路径</param>
        /// <returns>反序列化的对象</returns>
        public static T DeserializeFromXml<T>(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    throw new FileNotFoundException($"XML文件不存在: {filePath}");
                }

                using (var reader = new StreamReader(filePath, Encoding.UTF8))
                {
                    var serializer = new XmlSerializer(typeof(T));
                    return (T)serializer.Deserialize(reader);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"从XML文件反序列化对象时发生错误: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 将对象序列化为XML字符串
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">要序列化的对象</param>
        /// <returns>XML字符串</returns>
        public static string SerializeToXmlString<T>(T obj)
        {
            try
            {
                using (var stringWriter = new StringWriter())
                {
                    var serializer = new XmlSerializer(typeof(T));
                    var namespaces = new XmlSerializerNamespaces();
                    namespaces.Add("", "");

                    serializer.Serialize(stringWriter, obj, namespaces);
                    return stringWriter.ToString();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"序列化对象到XML字符串时发生错误: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 从XML字符串反序列化对象
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="xmlString">XML字符串</param>
        /// <returns>反序列化的对象</returns>
        public static T DeserializeFromXmlString<T>(string xmlString)
        {
            try
            {
                using (var stringReader = new StringReader(xmlString))
                {
                    var serializer = new XmlSerializer(typeof(T));
                    return (T)serializer.Deserialize(stringReader);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"从XML字符串反序列化对象时发生错误: {ex.Message}", ex);
            }
        }

    }
}
