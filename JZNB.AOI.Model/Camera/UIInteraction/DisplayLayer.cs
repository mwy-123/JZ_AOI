using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.UIInteraction
{
    /// <summary>
    /// 图层基类
    /// </summary>
    public class DisplayLayer : ObservableObject,IDisposable
    {
        /// <summary>
        /// 图层类型
        /// </summary>
        public DisplayLayerType LayerType { get; set; }


        /// <summary>
        /// 渲染优先级（越小越先渲染）
        /// </summary>
        public int ZOrder => (int)LayerType;

        /// <summary>
        /// 是否可见
        /// </summary>
        public bool IsVisible { get; set; } = true;

        /// <summary>
        /// 是否需要重绘（脏标记）
        /// </summary>
        public bool IsDirty { get; set; } = true;

        /// <summary>
        /// 图层锁定（锁定时不响应交互）
        /// </summary>
        public bool IsLocked { get; set; } = false;

        /// <summary>
        /// 图层透明度 (0.0-1.0)
        /// </summary>
        public double Opacity { get; set; } = 1.0;


        /// <summary>
        /// 图层内容变化事件
        /// </summary>
        public event EventHandler? LayerContentChanged;

        /// <summary>
        /// 触发图层变化通知
        /// </summary>
        protected virtual void OnLayerContentChanged()
        {
            MarkDirty();
            LayerContentChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="layerType"></param>
        public DisplayLayer(DisplayLayerType layerType)
        {
            LayerType = layerType;
        }

        /// <summary>
        /// 标记为需要重绘
        /// </summary>
        public void MarkDirty()
        {
            IsDirty = true;
        }


        /// <summary>
        /// 标记为已重绘
        /// </summary>
        public void MarkClean()
        {
            IsDirty = false;
        }

        public void Clear()
        { }

        public void Dispose()
        {
            // 子类实现具体清理逻辑
        }
    }


    /// <summary>
    /// 渲染上下文 - 传递给显示控件用于渲染
    /// </summary>
    public class RenderContext
    {
        /// <summary>
        /// 需要渲染的图层列表（已按ZOrder排序）
        /// </summary>
        public List<DisplayLayer> Layers { get; set; } = new();

        /// <summary>
        /// 是否全部刷新
        /// </summary>
        public bool FullRefresh { get; set; }

        /// <summary>
        /// 图像尺寸
        /// </summary>
        public int ImageWidth { get; set; }
        public int ImageHeight { get; set; }
    }
}
