using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using static JZNB.AOI.Service.Dialog.DialogService;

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
        /// 显示对话框
        /// </summary>
        /// <typeparam name="T">IUserControl类型</typeparam>
        /// <param name="key">注册的Key</param>
        /// <returns></returns>
        public bool? ShowKeyedDialog<T>(string key, bool isShowBtn = true) where T : IUserControl;

        /// <summary>
        /// 显示自定义Dialog
        /// </summary>
        /// <typeparam name="T">Dialog类型</typeparam>
        /// <param name="dialog">Dialog实例</param>
        /// <returns>Dialog结果</returns>
       bool? ShowCustomDialog<T>() where T : UserControl;

        /// <summary>
        /// 调用有参显示界面
        /// </summary>
        /// <typeparam name="T">View</typeparam>
        /// <typeparam name="T2">ViewModel</typeparam>
        /// <param name="parameter">传递的参数</param>
        /// <returns></returns>
        bool? ShowCustomDialog<T, T2>(object parameter);

        bool? ShowCustomDialog<T, T2>(object parameter, bool isShowBtn = true, DialogClosedDelegate callback = null);

        /// <summary>
        /// 显示自定义Dialog(有参传递) 且 不显示 窗口按钮
        /// </summary>
        /// <typeparam name="T">View</typeparam>
        /// <typeparam name="T2">View Model</typeparam>
        /// <param name="parameter">传入参数</param>
        /// <param name="isShowBtn">是否显示 DialogBase 窗口按钮</param>
        /// <returns></returns>
        bool? ShowCustomDialog<T, T2>(object parameter, bool isShowBtn);

        /// <summary>
        /// 调用无参显示界面
        /// </summary>
        /// <typeparam name="T">View</typeparam>
        /// <typeparam name="T2">ViewModel</typeparam>
        /// <returns></returns>
        bool? ShowCustomDialog<T, T2>();


        bool? ShowCustomDialog<T, T2>(object parameter, DialogClosedDelegate callback = null);


        /// <summary>
        /// 异步显示自定义Dialog
        /// </summary>
        Task<bool?> ShowCustomDialogAsync<T>() where T : UserControl;

        /// <summary>
        /// 获取当前活动窗口作为所有者
        /// </summary>
        /// <returns>活动窗口</returns>
        Window GetActiveWindow();
    }

}
