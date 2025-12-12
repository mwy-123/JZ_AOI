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
        /// 请求ID（用于唯一匹配请求-响应，保证唯一性）
        /// </summary>
        public Guid RequestId { get; set; } = Guid.NewGuid();

        /// <summary>
        /// 请求来源标识（用于识别发送者模块，可读性强）
        /// 例如: "CameraViewModel_Main", "TemplateEditor_1", "InspectionModule"
        /// </summary>
        public string SourceId { get; set; } = string.Empty;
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
        /// 请求ID（原样返回，用于匹配请求）
        /// </summary>
        public Guid RequestId { get; set; }

        /// <summary>
        /// 请求来源标识（原样返回，接收方用于判断是否是自己发起的）
        /// </summary>
        public string SourceId { get; set; } = string.Empty;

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


    //public class CrossGridLinesMessage : ValueChangedMessage<CrossGridLinesSend>
    //{
    //    // 构造函数：接收RoiDrawRequest类型的参数，传递给父类构造函数
    //    public CrossGridLinesMessage(CrossGridLinesSend Sendmsg) : base(Sendmsg) { }
    //}

    ///// <summary>
    ///// ROI绘制请求数据
    ///// </summary>
    //public class CrossGridLinesSend
    //{
    //    public bool IsState { get; set; }

    //    /// <summary>
    //    /// 绘制颜色
    //    /// </summary>
    //    public string Color { get; set; } = "red";

    //    /// <summary>
    //    /// 请求ID（用于唯一匹配请求-响应，保证唯一性）
    //    /// </summary>
    //    public Guid RequestId { get; set; } = Guid.NewGuid();

    //    /// <summary>
    //    /// 发送来源标识（用于识别发送者模块，可读性强）
    //    /// 例如: "CameraViewModel_Main", "TemplateEditor_1", "InspectionModule"
    //    /// </summary>
    //    public string SendSource { get; set; } = string.Empty;
    //}
}
