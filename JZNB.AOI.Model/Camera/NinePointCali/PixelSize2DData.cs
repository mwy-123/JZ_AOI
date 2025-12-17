using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera
{
    /// <summary>
    /// 2D像素尺寸数据（用于DataGrid显示）
    /// </summary>
    public partial class PixelSize2DData : ObservableObject
    {
        /// <summary>
        /// 倍率枚举值
        /// </summary>
        [ObservableProperty]
        private Magnification magnificationEnum;

        /// <summary>
        /// 像素尺寸X (mm/pixel)
        /// </summary>
        [ObservableProperty]
        private double pixelSizeX;

        /// <summary>
        /// 像素尺寸Y (mm/pixel)
        /// </summary>
        [ObservableProperty]
        private double pixelSizeY;

        /// <summary>
        /// 是否已标定
        /// </summary>
        [ObservableProperty]
        private bool isCalibrated;

        /// <summary>
        /// RMS误差
        /// </summary>
        [ObservableProperty]
        private double rmsError;
    }
}
