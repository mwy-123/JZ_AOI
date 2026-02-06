using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Recipe;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Result
{
    public class DieShiftResultHelper
    {
        private static string ModuleName { get; set; } = "DieShiftResultHelper";
        public static bool SaveResultToCsv(List<DieShiftResultInfo> result, string filePath)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

                using (StreamWriter sw = new StreamWriter(filePath,false))
                {
                    var names = typeof(DieShiftResultInfo).GetProperties().Select(m => m.Name).ToList();
                    sw.WriteLine(string.Join(",", names));
                    Type type = typeof(DieShiftResultInfo);
                    result.ForEach(m =>
                    {
                        var values = names.Select(n => type.GetProperty(n)!.GetValue(m)!.ToString()).ToList();
                        sw.WriteLine(string.Join(",", values));
                    });

                }

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;

            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {ex}", ModuleName);
                return false;
            }
        }

    }
}
