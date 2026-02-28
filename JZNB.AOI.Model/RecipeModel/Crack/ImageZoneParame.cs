using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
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
    /// 图像Zone参数 - 对应原Cognex的ImageZoneParame
    /// 管理Zone的图像相关属性：掩膜、二值图、合并图等
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public partial class ImageZoneParame : ObservableObject, IDisposable
    {
        #region 基本属性

        /// <summary>
        /// 区域名称 - 默认是"POSITIONING"（定位区）
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public string zoneName = "POSITIONING";

        /// <summary>
        /// Zone区域的宽度（像素）
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int zoneSizeWidth = 512;

        /// <summary>
        /// Zone区域的高度（像素）
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int zoneSizeHeight = 512;

        /// <summary>
        /// 缩放倍数
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int zoom = 1;

        /// <summary>
        /// 窗口X方向偏移量
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int windowShiftX = 256;

        /// <summary>
        /// 窗口Y方向偏移量
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int windowShiftY = 256;

        /// <summary>
        /// Site在X方向的步进距离
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int siteShiftX = 256;

        /// <summary>
        /// Site在Y方向的步进距离
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int siteShiftY = 256;

        /// <summary>
        /// Zone图像X方向偏移
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int zoneImageOffsetX = 0;

        /// <summary>
        /// Zone图像Y方向偏移
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int zoneImageOffsetY = 0;

        /// <summary>
        /// 每次偏移的步长
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public int zoneImageOffsetStep = 100;
        #endregion

        #region Halcon图像对象

        /// <summary>
        /// 区域掩膜图 - 标记"哪些地方需要检测"的黑白图
        /// 白色=检测，黑色=忽略
        /// </summary>
        [XmlIgnore]
        public HObject RegionsImage { get; set; }

        /// <summary>
        /// 区域合成图像 - 遮罩图 + 二值图 + Golden图 合并图像
        /// </summary>
        [XmlIgnore]
        public HObject ZoneImage { get; set; }

        /// <summary>
        /// 偏移图像 - ZoneImage移动后的版本
        /// </summary>
        [XmlIgnore]
        public HObject OffsetImage;

        /// <summary>
        /// 二值图像 - 只有黑白两色
        /// 白色=检测区域，黑色=忽略区域
        /// </summary>
        [XmlIgnore]
        public HObject BinaryImage { get; set; }

        /// <summary>
        /// 遮罩图 - 定义哪些区域需要检测
        /// </summary>
        [XmlIgnore]
        public HObject MaskImage;

        /// <summary>
        /// 合并显示图 - 原图+区域标记的叠加，给用户看的最终效果
        /// </summary>
        [XmlIgnore]
        public HObject MergedImage;

        /// <summary>
        /// 模板区域ROI - 定义模板匹配的范围
        /// </summary>
        [JsonProperty]
        public RoiItem PatternRegion;

        #endregion


        #region ROI集合

        /// <summary>
        /// 单个区域集合 - 可交互的图形集合
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public ObservableCollection<RoiItem> allRegion = new ObservableCollection<RoiItem>();

        /// <summary>
        /// 全区域集合 - 自动+手动区域的合集
        /// </summary>
        [ObservableProperty]
        [JsonProperty]
        public ObservableCollection<RoiItem> allRegions = new ObservableCollection<RoiItem>();

        #endregion

        #region 模板匹配相关

        /// <summary>
        /// 形状模板ID - Halcon的形状匹配模板
        /// </summary>
        [XmlIgnore]
        public HTuple ShapeModelID { get; set; }

        /// <summary>
        /// 模板匹配参数
        /// </summary>
        [JsonProperty]
        public ShapeModelFindArg MatchParams { get; set; } = new ShapeModelFindArg();

        #endregion

        #region 方法

        /// <summary>
        /// 深拷贝
        /// </summary>
        public ImageZoneParame Clone()
        {
            var clone = new ImageZoneParame
            {
                ZoneName = this.ZoneName,
                ZoneSizeWidth = this.ZoneSizeWidth,
                ZoneSizeHeight = this.ZoneSizeHeight,
                Zoom = this.Zoom,
                WindowShiftX = this.WindowShiftX,
                WindowShiftY = this.WindowShiftY,
                SiteShiftX = this.SiteShiftX,
                SiteShiftY = this.SiteShiftY,
                ZoneImageOffsetX = this.ZoneImageOffsetX,
                ZoneImageOffsetY = this.ZoneImageOffsetY,
                ZoneImageOffsetStep = this.ZoneImageOffsetStep,
                PatternRegion = this.PatternRegion?.Clone(),
                MatchParams = this.MatchParams?.Clone()
            };

            // 复制ROI集合
            foreach (var roi in AllRegion)
            {
                clone.AllRegion.Add(roi.Clone());
            }

            foreach (var roi in AllRegions)
            {
                clone.AllRegions.Add(roi.Clone());
            }

            // 复制Halcon图像对象
            if (RegionsImage != null && RegionsImage.IsInitialized())
            {
                HObject regionImg = new HObject();
                HOperatorSet.CopyObj(RegionsImage, out regionImg, 1, -1);
                clone.RegionsImage = regionImg.Clone();
                regionImg?.Dispose();
            }
            if (ZoneImage != null && ZoneImage.IsInitialized())
            {
                HObject zoneImage = new HObject();
                HOperatorSet.CopyObj(RegionsImage, out zoneImage, 1, -1);
                clone.ZoneImage = zoneImage.Clone();
                zoneImage?.Dispose();
            }

            if (BinaryImage != null && BinaryImage.IsInitialized())
            {
                HObject binaryImage = new HObject();
                HOperatorSet.CopyObj(RegionsImage, out binaryImage, 1, -1);
                clone.BinaryImage = binaryImage.Clone();
                binaryImage?.Dispose();
            }


            if (MaskImage != null && MaskImage.IsInitialized())
            {
                HObject maskImage = new HObject();
                HOperatorSet.CopyObj(RegionsImage, out maskImage, 1, -1);
                clone.MaskImage = maskImage.Clone();
                maskImage?.Dispose();
            }
            return clone;
        }

        public void Dispose()
        {
            RegionsImage?.Dispose();
            ZoneImage?.Dispose();
            OffsetImage?.Dispose();
            BinaryImage?.Dispose();
            MaskImage?.Dispose();
            MergedImage?.Dispose();
            PatternRegion?.Dispose();
            ShapeModelID?.Dispose();

            foreach (var roi in AllRegion)
            {
                roi?.Dispose();
            }
            AllRegion.Clear();

            foreach (var roi in AllRegions)
            {
                roi?.Dispose();
            }
            AllRegions.Clear();
        }

        #endregion
    }
}
