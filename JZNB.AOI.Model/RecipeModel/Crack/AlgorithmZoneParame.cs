using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera.ROI;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel.Crack
{
    /// <summary>
    /// 算法Zone参数 - 对应原Cognex的AlgorithmZoneParame
    /// 管理Zone的算法配置：检测算法、AI模型、缺陷类型等
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public partial class AlgorithmZoneParame : ObservableObject, IDisposable
    {
        #region 基本属性

        /// <summary>
        /// 区域名称 - 这个算法配置对应哪个区域
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private string zoneName = "zone";

        /// <summary>
        /// 目标缺陷类型 - 要检测什么缺陷？如"划痕"、"脏污"、"裂纹"
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private string targetMainClass = string.Empty;

        /// <summary>
        /// 当前AI模型 - 用哪个AI模型做检测
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private string curAIModel = "None";

        /// <summary>
        /// 主AI类型 - AI模型的分类
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private EAIModelType mainAIModelType = EAIModelType.GrayWaferStreet;

        /// <summary>
        /// 复检模型 - 二次确认用的AI模型
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private string curReviewModel = "None";

        /// <summary>
        /// 复检AI的分类
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private EAIModelType reviewAIModel = EAIModelType.GrayWaferStreet;

        #endregion

        #region Halcon图像对象

        /// <summary>
        /// 模板区域ROI
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private RoiItem patternRegion;

        /// <summary>
        /// 单区域集合 - 用户画的各种形状
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private ObservableCollection<RoiItem> allRegion = new ObservableCollection<RoiItem>();

        /// <summary>
        /// 遮罩图 - 定义哪些区域需要检测
        /// </summary>
        [ObservableProperty]
        [property: XmlIgnore]
        private HObject maskImage;

        /// <summary>
        /// 二值图像
        /// </summary>
        [ObservableProperty]
        [property: XmlIgnore]
        private HObject binaryImage;

        /// <summary>
        /// Zone区域图 - 最终结果：二值分布图
        /// </summary>
        [ObservableProperty]
        [property: XmlIgnore]
        private HObject zoneImage;

        /// <summary>
        /// 检测结果图 - 原图+检测标记的最终显示
        /// </summary>
        [ObservableProperty]
        [property: XmlIgnore]
        private HObject inspectedZoneImage;

        #endregion


        #region 屏蔽区域

        /// <summary>
        /// 屏蔽区域列表 - 定义不需要检测的区域
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private ObservableCollection<ShieldedArea> shieldedAreaList = new ObservableCollection<ShieldedArea>();

        /// <summary>
        /// 屏蔽区域图形集合
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private ObservableCollection<RoiItem> allShieldedArea = new ObservableCollection<RoiItem>();

        #endregion


        #region 算法参数

        /// <summary>
        /// 算法参数配置
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private MethodFunction regionParame;

        /// <summary>
        /// 形状模板ID
        /// </summary>
        [XmlIgnore]
        public HTuple ShapeModelID { get; set; }

        #endregion

        #region 预处理

        /// <summary>
        /// 预处理算法列表 - 在主检测之前对图像进行处理
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private ObservableCollection<AlgorithmZoneParame> preprocessAlgList = new ObservableCollection<AlgorithmZoneParame>();

        /// <summary>
        /// 当前选中的预处理算法
        /// </summary>
        [ObservableProperty]
        [property: XmlIgnore]
        private AlgorithmZoneParame selectedPreProcessAlg;

        /// <summary>
        /// 选中的预处理算法索引
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private int selectedPreprocessAlgIndex = 0;

        /// <summary>
        /// 选中的预处理函数名称
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        private string selectedPreprocessFuntion;

        #endregion

        #region 方法

        /// <summary>
        /// 绘制屏蔽区域
        /// </summary>
        public bool DrawShieldedArea()
        {
            try
            {
                AllShieldedArea.Clear();
                foreach (var area in ShieldedAreaList)
                {
                    if (area.RegionRoi != null)
                    {
                        area.RegionRoi.DrawColor = "yellow";
                        area.RegionRoi.LineWidth = 2;
                        area.RegionRoi.IsVisible = true;
                        AllShieldedArea.Add(area.RegionRoi);
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 深拷贝
        /// </summary>
        public AlgorithmZoneParame Clone()
        {
            var clone = new AlgorithmZoneParame
            {
                ZoneName = this.ZoneName,
                TargetMainClass = this.TargetMainClass,
                CurAIModel = this.CurAIModel,
                MainAIModelType = this.MainAIModelType,
                CurReviewModel = this.CurReviewModel,
                ReviewAIModel = this.ReviewAIModel,
                PatternRegion = this.PatternRegion?.Clone(),
                RegionParame = this.RegionParame?.Clone(),
                SelectedPreprocessAlgIndex = this.SelectedPreprocessAlgIndex,
                SelectedPreprocessFuntion = this.SelectedPreprocessFuntion
            };

            // 复制ROI集合
            foreach (var roi in AllRegion)
            {
                clone.AllRegion.Add(roi.Clone());
            }

            // 复制屏蔽区域
            foreach (var area in ShieldedAreaList)
            {
                clone.ShieldedAreaList.Add(area.Clone());
            }

            // 复制预处理算法
            foreach (var alg in PreprocessAlgList)
            {
                clone.PreprocessAlgList.Add(alg.Clone());
            }

            // 复制Halcon图像对象
            if (MaskImage != null && MaskImage.IsInitialized())
                HOperatorSet.CopyObj(MaskImage, out clone.maskImage, 1, -1);

            if (BinaryImage != null && BinaryImage.IsInitialized())
                HOperatorSet.CopyObj(BinaryImage, out clone.binaryImage, 1, -1);

            if (ZoneImage != null && ZoneImage.IsInitialized())
                HOperatorSet.CopyObj(ZoneImage, out clone.zoneImage, 1, -1);

            return clone;
        }

        public void Dispose()
        {
            PatternRegion?.Dispose();
            MaskImage?.Dispose();
            BinaryImage?.Dispose();
            ZoneImage?.Dispose();
            InspectedZoneImage?.Dispose();
            ShapeModelID?.Dispose();

            foreach (var roi in AllRegion)
            {
                roi?.Dispose();
            }
            AllRegion.Clear();

            foreach (var area in ShieldedAreaList)
            {
                area?.Dispose();
            }
            ShieldedAreaList.Clear();

            foreach (var alg in PreprocessAlgList)
            {
                alg?.Dispose();
            }
            PreprocessAlgList.Clear();
        }

        #endregion
    }
}
