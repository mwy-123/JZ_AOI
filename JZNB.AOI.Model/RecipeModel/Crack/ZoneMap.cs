using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Model.Camera.ROI;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel.Crack
{
    /// <summary>
    /// Zone区域映射 - 对应原Cognex的ZoneMap
    /// </summary>
    public partial class ZoneMap : ObservableObject, IDisposable
    {
        /// <summary>
        /// Zone名称
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private string name = string.Empty;

        /// <summary>
        /// 是否反转（用于删除区域）
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private bool inverse = false;

        /// <summary>
        /// ROI区域
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private RoiItem regionFOV;

        /// <summary>
        /// Zone索引
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private int zoneIndex;

        public ZoneMap()
        {
            RegionFOV = new RoiItem();
        }

        public ZoneMap Clone()
        {
            return new ZoneMap
            {
                Name = this.Name,
                Inverse = this.Inverse,
                RegionFOV = this.RegionFOV?.Clone(),
                ZoneIndex = this.ZoneIndex
            };
        }

        public void Dispose()
        {
            RegionFOV?.Dispose();
        }
    }
}
