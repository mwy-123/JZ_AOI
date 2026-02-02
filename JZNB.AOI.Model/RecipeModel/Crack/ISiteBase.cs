using Cognex.VisionPro;
using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel.Crack
{
    /// <summary>
    /// Site基础接口
    /// </summary>
    public interface ISiteBase
    {
        /// <summary>
        /// 是否激活
        /// </summary>
        bool IsActivate { get; set; }

        /// <summary>
        /// 所在的行号
        /// </summary>
        int Row { get; set; }

        /// <summary>
        /// 所在的列号
        /// </summary>
        int Col { get; set; }

        /// <summary>
        /// Site图像
        /// </summary>
        HImage SiteImage { get; set; }

        /// <summary>
        /// 所在的图像拼接X方向偏移量
        /// </summary>
        int StitchImgX { get; set; }

        /// <summary>
        /// 所在的图像拼接Y方向偏移量
        /// </summary>
        int StitchImgY { get; set; }

    }
}
