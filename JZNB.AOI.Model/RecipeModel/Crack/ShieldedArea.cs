using JZNB.AOI.Model.Camera.ROI;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel.Crack
{
    /// <summary>
    /// 屏蔽区域
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public class ShieldedArea : IDisposable
    {
        [JsonProperty]
        public string Name { get; set; } = string.Empty;

        [JsonProperty]
        public RoiItem RegionRoi { get; set; }

        [JsonProperty]
        public bool IsEnabled { get; set; } = true;

        public ShieldedArea Clone()
        {
            return new ShieldedArea
            {
                Name = this.Name,
                RegionRoi = this.RegionRoi?.Clone(),
                IsEnabled = this.IsEnabled
            };
        }

        public void Dispose()
        {
            RegionRoi?.Dispose();
        }
    }

    /// <summary>
    /// 算法方法函数配置
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public class MethodFunction
    {
        [JsonProperty]
        public string FunctionName { get; set; } = string.Empty;

        [JsonProperty]
        public ObservableCollection<MethodArgument> ArgumentList { get; set; } = new ObservableCollection<MethodArgument>();

        public MethodFunction Clone()
        {
            var clone = new MethodFunction
            {
                FunctionName = this.FunctionName
            };

            foreach (var arg in ArgumentList)
            {
                clone.ArgumentList.Add(arg.Clone());
            }

            return clone;
        }
    }

    /// <summary>
    /// 算法参数
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public class MethodArgument
    {
        [JsonProperty]
        public string Name { get; set; }

        [JsonProperty]
        public object Value { get; set; }

        [JsonProperty]
        public Type DataType { get; set; }

        [JsonProperty]
        public string MinVal { get; set; } = "N/A";

        [JsonProperty]
        public string MaxVal { get; set; } = "N/A";

        [JsonProperty]
        public string Description { get; set; }

        public MethodArgument Clone()
        {
            return new MethodArgument
            {
                Name = this.Name,
                Value = this.Value,
                DataType = this.DataType,
                MinVal = this.MinVal,
                MaxVal = this.MaxVal,
                Description = this.Description
            };
        }
    }
}
