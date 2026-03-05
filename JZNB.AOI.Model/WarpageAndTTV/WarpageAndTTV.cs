using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZNB.AOI.Common;
using JZNB.AOI.Model.RecipeModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.WarpageAndTTV
{
    /// <summary>
    /// 容差表参数
    /// </summary>
    public partial class AllowanceTable : ViewModelBase
    {
        [ObservableProperty]
        private int _index = 0;
        /// <summary>
        /// 下限
        /// </summary>
        [ObservableProperty]
        private double _lowerLimit = 0;
        /// <summary>
        /// 上限
        /// </summary>
        [ObservableProperty]
        private double _upperLimit = 0;
    }

    /// <summary>
    /// 测量点数据
    /// </summary>
    public partial class MeasureDotInfo : ViewModelBase
    {
        [ObservableProperty]
        private int _index = 0;

        [ObservableProperty]
        private double _x = 0;

        /// <summary>
        /// 图像坐标
        /// </summary>
        [ObservableProperty]
        private System.Windows.Point imagePoint = new System.Windows.Point();

        [ObservableProperty]
        private double _y = 0;

        [ObservableProperty]
        private double _r = 0;

        /// <summary>
        /// 实测值
        /// </summary>
        [ObservableProperty]
        private double _warpageValue = 0;
        /// <summary>
        /// 算法值
        /// </summary>
        [ObservableProperty]
        private double _algValue = 0;

        [ObservableProperty]
        public bool isSelected = true;
    }

    /// <summary>
    /// 热力点数据
    /// </summary>
    public class HeatPointInfo
    {
        public double X { get; set; }
        public double Y { get; set; }

        /// <summary>
        /// 算法值
        /// </summary>
        public double AlgValue { get; set; }
        /// <summary>
        /// 实测值
        /// </summary>
        public double Value { get; set; }
    }

    /// <summary>
    /// 圆信息
    /// </summary>
    public partial class CircleInfo : ViewModelBase
    {
        /// <summary>
        /// 环号
        /// </summary>
        [ObservableProperty]
        private int index = 0;
        /// <summary>
        /// x轴位置
        /// </summary>
        [ObservableProperty]
        private double x = 0;
        /// <summary>
        /// r轴角度间隔
        /// </summary>
        [ObservableProperty]
        private double angle = 0;

        private int count = 0;
        /// <summary>
        /// 一圈点数
        /// </summary>
        public int Count
        {
            get
            {
                count = (int)(360 / Angle);
                return count;
            }
            set { count = value; OnPropertyChanged(); }
        }
    }

    #region 消息定义
    /// <summary>
    /// 通用无参消息基类
    /// </summary>
    public class EmptyMessage : ValueChangedMessage<object?>
    {
        public EmptyMessage() : base(null) { }
    }
    /// <summary>
    /// 更新Warpage点图消息
    /// </summary>
    public class UpdateWarpageDotMapMessage : ValueChangedMessage<MeasureDotInfo>
    {
        public UpdateWarpageDotMapMessage(MeasureDotInfo point) : base(point) { }
    }

    /// <summary>
    /// 更新Warpage晶圆图消息（无参数）
    /// </summary>
    public class UpdateWarpageWaferMapMessage : ValueChangedMessage<MeasureRecipe>
    {
        public UpdateWarpageWaferMapMessage(MeasureRecipe recipe) : base(recipe) { }
    }

    /// <summary>
    /// 更新Warpage热力图消息
    /// </summary>
    public class UpdateWarpageHeatMapMessage : ValueChangedMessage<List<HeatPointInfo>>
    {
        public UpdateWarpageHeatMapMessage(List<HeatPointInfo> heatPoints) : base(heatPoints) { }
    }

    /// <summary>
    /// 清除Warpage所有画布消息
    /// </summary>
    public class ClearWarpageAllCanvasMessage : EmptyMessage { }


    /// <summary>
    /// 更新TTV点图消息
    /// </summary>
    public class UpdateTTVDotMapMessage : ValueChangedMessage<MeasureDotInfo>
    {
        public UpdateTTVDotMapMessage(MeasureDotInfo point) : base(point) { }
    }

    /// <summary>
    /// 更新TTV晶圆图消息
    /// </summary>
    public class UpdateTTVWaferMapMessage : ValueChangedMessage<MeasureRecipe>
    {
        public UpdateTTVWaferMapMessage(MeasureRecipe recipe) : base(recipe) { }
    }

    /// <summary>
    /// 更新TTV热力图消息
    /// </summary>
    public class UpdateTTVHeatMapMessage : ValueChangedMessage<List<HeatPointInfo>>
    {
        public UpdateTTVHeatMapMessage(List<HeatPointInfo> heatPoints) : base(heatPoints) { }
    }

    /// <summary>
    /// 清除TTV所有画布消息
    /// </summary>
    public class ClearTTVAllCanvasMessage : EmptyMessage { }
    #endregion

}
