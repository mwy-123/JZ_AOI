using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.VisionService
{
    public class ReflectionDicService
    {
        public static Dictionary<string, Type> TypeDic = new Dictionary<string, Type>();
        public static void Init()
        {
            string currentAppPath = AppDomain.CurrentDomain.BaseDirectory;


            if (!Directory.Exists(currentAppPath))
            {
                LogService.Instance.Error($"不存在文件夹: {currentAppPath}");
                return;
            }

            TypeDic.Clear();

            // 获取目录下所有dll文件
            var dllFiles = Directory.GetFiles(currentAppPath, "*.dll").Where(m=>m.Contains("Recipe")).ToList();

            foreach (var dllFile in dllFiles)
            {
                try
                {
                    // 加载程序集
                    var assembly = Assembly.LoadFrom(dllFile);
                    var assemblyTypes = assembly.GetTypes().Where(t => t.IsPublic);
                    foreach (var type in assemblyTypes)
                    {
                        if(!TypeDic.ContainsKey(type.Name))
                        {
                            TypeDic.Add(type.Name, type);
                        }
                        else
                        {
                            if(TypeDic[type.Name].FullName != type.FullName)
                            {
                                TypeDic.Add(type.FullName, type);
                            }
                        }
                    }

                }
                catch (Exception ex) when ( ex is BadImageFormatException || ex is ReflectionTypeLoadException || ex is FileLoadException)
                {
                    // 忽略无法加载的程序集
                    LogService.Instance.Error($"无法加载程序集 {dllFile}: {ex.Message}");
                }
           
            }
            ;
            var dic = TypeDic;
        }
    }
}
