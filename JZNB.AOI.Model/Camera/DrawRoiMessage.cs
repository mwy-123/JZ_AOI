using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.Messaging.Messages;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera
{
    /// <summary>
    /// ROI绘制请求消息
    /// </summary>
    public class DrawRoiRequestMessage : ValueChangedMessage<RoiDrawRequest>
    {
        // 构造函数：接收RoiDrawRequest类型的参数，传递给父类构造函数
        public DrawRoiRequestMessage(RoiDrawRequest request) : base(request) { }
    }

    /// <summary>
    /// ROI绘制请求数据
    /// </summary>
    public class RoiDrawRequest
    {
        /// <summary>
        /// ROI类型
        /// </summary>
        public RoiType RoiType { get; set; }

        /// <summary>
        /// 绘制颜色
        /// </summary>
        public string Color { get; set; } = "green";

        /// <summary>
        /// 请求ID（用于匹配响应）
        /// </summary>
        public Guid RequestId { get; set; } = Guid.NewGuid();
    }

    /// <summary>
    /// ROI绘制完成消息
    /// </summary>
    public class RoiDrawCompletedMessage : ValueChangedMessage<RoiDrawResult>
    {
        public RoiDrawCompletedMessage(RoiDrawResult result) : base(result) { }
    }

    /// <summary>
    /// ROI绘制结果数据
    /// </summary>
    public class RoiDrawResult
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// 绘制的ROI项
        /// </summary>
        public RoiItem? RoiItem { get; set; }

        /// <summary>
        /// 请求ID
        /// </summary>
        public Guid RequestId { get; set; }

        /// <summary>
        /// 错误消息
        /// </summary>
        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// 刷新ROI显示消息
    /// </summary>
    public class RefreshRoiDisplayMessage
    {
        public static RefreshRoiDisplayMessage Instance { get; } = new();
    }
}
