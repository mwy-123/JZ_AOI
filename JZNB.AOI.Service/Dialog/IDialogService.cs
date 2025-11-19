using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using JZNB.AOI.Common;

namespace JZNB.AOI.Service.Dialog
{
    /// <summary>
    /// 弹窗服务接口
    /// </summary>
    public interface IDialogService
    {
        /// <summary>
        /// 显示模态对话框
        /// </summary>
        /// <param name="title">对话框标题</param>
        /// <param name="message">对话框内容</param>
        /// <returns></returns>
        public bool? ShowDialog(string title, string message);

        /// <summary>
        /// 显示非模态对话框
        /// </summary>
        /// <param name="title">对话框标题</param>
        /// <param name="message">对话框内容</param>
        public void ShowWindow(string title, string message);

        /// <summary>
        /// 显示自定义Dialog
        /// </summary>
        /// <typeparam name="T">Dialog类型</typeparam>
        /// <param name="dialog">Dialog实例</param>
        /// <returns>Dialog结果</returns>
        bool? ShowCustomDialog<T>(T dialog) where T : DialogBase;

        /// <summary>
        /// 异步显示自定义Dialog
        /// </summary>
        Task<bool?> ShowCustomDialogAsync<T>(T dialog) where T : DialogBase;

        /// <summary>
        /// 获取当前活动窗口作为所有者
        /// </summary>
        /// <returns>活动窗口</returns>
        Window GetActiveWindow();
    }

}
