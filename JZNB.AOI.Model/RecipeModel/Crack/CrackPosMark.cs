using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera.ROI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.RecipeModel.Crack
{
    public class CrackPosMark
    {
        /// <summary>
        /// 保存Mark时 的光源值
        /// </summary>
        public int SaveMarkLightValue { get; set; }

        /// <summary>
        /// 使用的相机
        /// </summary>
        public CameraType UseCamera { get; set; }

        /// <summary>
        /// 使用的镜头
        /// </summary>
        [XmlIgnore]
        public Magnification UseLens { get; set; } = Magnification.Lens_10X;

        /// <summary>
        ///原始图像
        /// </summary>
        public HImage SourceImage { get; set; }

        /// <summary>
        /// 标记类型
        /// </summary>
        public CrackPosMarkType CrackPosMarkType { get; set; } = CrackPosMarkType.Counterpoint;

        /// <summary>
        /// 是否 强制跳过算法，就使用当前位置作为这一片上mark所在位置（人眼识别）
        /// </summary>
        public bool ForceSkipAlg { get; set; } = false;

        /// <summary>
        /// Mark在视野中的位置
        /// </summary>
        public RoiItem MarkRegionInFov { get; set; }

        /// <summary>
        /// 克隆
        /// </summary>
        /// <returns></returns>
        public CrackPosMark Clone()
        {
            CrackPosMark newpositionMark = new CrackPosMark();
            newpositionMark.SaveMarkLightValue = this.SaveMarkLightValue;
            newpositionMark.UseCamera = this.UseCamera;
            newpositionMark.UseLens = this.UseLens;
            newpositionMark.SourceImage = this.SourceImage?.Clone();
            newpositionMark.CrackPosMarkType = this.CrackPosMarkType;
            newpositionMark.ForceSkipAlg = this.ForceSkipAlg;
            newpositionMark.MarkRegionInFov = this.MarkRegionInFov?.Clone();
            return newpositionMark;
        }
    }
}
