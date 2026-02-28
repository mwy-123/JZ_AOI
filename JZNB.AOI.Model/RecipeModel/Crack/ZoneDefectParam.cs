using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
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
    /// Zone缺陷参数 - 每个Zone的缺陷判定规则
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public partial class ZoneDefectParam : ObservableObject
    {
        /// <summary>
        /// Zone名称
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private string zoneName = string.Empty;

        /// <summary>
        /// 是否已配置
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private bool isAlreadyConfigured = false;

        /// <summary>
        /// 缺陷参数列表
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private ObservableCollection<DefectJudgeItem> defectParamList = new ObservableCollection<DefectJudgeItem>();

        public ZoneDefectParam DeepCopy()
        {
            var copy = new ZoneDefectParam
            {
                ZoneName = this.ZoneName,
                IsAlreadyConfigured = this.IsAlreadyConfigured
            };

            foreach (var item in DefectParamList)
            {
                copy.DefectParamList.Add(item.DeepCopy());
            }

            return copy;
        }
    }

    /// <summary>
    /// 缺陷判定项
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public partial class DefectJudgeItem : ObservableObject
    {
        [ObservableProperty]
        [JsonProperty]
        private string defectType = string.Empty;

        [ObservableProperty]
        [JsonProperty]
        private string zoneName = string.Empty;

        [ObservableProperty]
        [JsonProperty]
        private double rectangleMinLength = 0;

        [ObservableProperty]
        [JsonProperty]
        private double rectangleMaxLength = double.MaxValue;

        [ObservableProperty]
        [JsonProperty]
        private double rectangleMinWidth = 0;

        [ObservableProperty]
        [JsonProperty]
        private double rectangleMaxWidth = double.MaxValue;

        [ObservableProperty]
        [JsonProperty]
        private double minArea = 0;

        [ObservableProperty]
        [JsonProperty]
        private double maxArea = double.MaxValue;

        [ObservableProperty]
        [JsonProperty]
        private double minAspectRatio = 0;

        [ObservableProperty]
        [JsonProperty]
        private double maxAspectRatio = double.MaxValue;

        [ObservableProperty]
        [JsonProperty]
        private double minFilling = 0;

        [ObservableProperty]
        [JsonProperty]
        private double maxFilling = 1;

        [ObservableProperty]
        [JsonProperty]
        private int minGray = 0;

        [ObservableProperty]
        [JsonProperty]
        private int maxGray = 255;

        [ObservableProperty]
        [JsonProperty]
        private bool isUseForZoneJudge = false;

        [ObservableProperty]
        [JsonProperty]
        private bool isEnableFitler = false;

        [ObservableProperty]
        [JsonProperty]
        private bool isConventionalDefects = true;

        [ObservableProperty]
        [JsonProperty]
        private bool isMainClass = false;

        [ObservableProperty]
        [JsonProperty]
        private bool enableRemove = true;

        [ObservableProperty]
        [JsonProperty]
        private InspectWaferType inspectType = InspectWaferType.DefectInspect;

        public DefectJudgeItem DeepCopy()
        {
            return new DefectJudgeItem
            {
                DefectType = this.DefectType,
                ZoneName = this.ZoneName,
                RectangleMinLength = this.RectangleMinLength,
                RectangleMaxLength = this.RectangleMaxLength,
                RectangleMinWidth = this.RectangleMinWidth,
                RectangleMaxWidth = this.RectangleMaxWidth,
                MinArea = this.MinArea,
                MaxArea = this.MaxArea,
                MinAspectRatio = this.MinAspectRatio,
                MaxAspectRatio = this.MaxAspectRatio,
                MinFilling = this.MinFilling,
                MaxFilling = this.MaxFilling,
                MinGray = this.MinGray,
                MaxGray = this.MaxGray,
                IsUseForZoneJudge = this.IsUseForZoneJudge,
                IsEnableFitler = this.IsEnableFitler,
                IsConventionalDefects = this.IsConventionalDefects,
                IsMainClass = this.IsMainClass,
                EnableRemove = this.EnableRemove,
                InspectType = this.InspectType
            };
        }
    }
}
