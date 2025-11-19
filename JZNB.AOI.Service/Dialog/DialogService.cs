using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace JZNB.AOI.Service.Dialog
{
    /// <summary>
    /// 弹窗服务
    /// </summary>
    public class DialogService:IDialogService
    {  
        /// <summary>
        /// 显示模态对话框
        /// </summary>
        /// <param name="title">标题</param>
        /// <param name="message">内容</param>
        /// <returns></returns>
        public bool? ShowDialog(string title, string message)
        {
            var textBlock = new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(20),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var btnOK = new Button
            {
                Content = "OK",
                Height = 40,
                Width = 80,
                Margin = new Thickness(10,10,10,5),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(textBlock);
            stackPanel.Children.Add(btnOK);

            var window = new Window
            {
                Title = title,
                Content = stackPanel,
                MinHeight = 150,
                MinWidth = 300,
                Background = new SolidColorBrush(Colors.AliceBlue),
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize
            };


            btnOK.Click += (s, e) =>
            {
                window.DialogResult = true;
                window.Close();                
            };

            var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive);
            if (owner != null)
            {
                window.Owner = owner;
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }

            return window.ShowDialog();
        }

        /// <summary>
        /// 显示非模态对话框
        /// </summary>
        /// <param name="title">标题</param>
        /// <param name="message">内容</param>
        public void ShowWindow(string title, string message)
        {
            var textBlock = new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(20),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var btnOK = new Button
            {
                Content = "OK",
                Height = 40,
                Width = 80,
                Margin = new Thickness(10, 10, 10, 5),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(textBlock);
            stackPanel.Children.Add(btnOK);

            var window = new Window
            {
                Title = title,
                Content = stackPanel,
                MinHeight = 150,
                MinWidth = 300,
                Background = new SolidColorBrush(Colors.AliceBlue),
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize
            };


            btnOK.Click += (s, e) =>
            {
                window.DialogResult = true;
                window.Close();
            };

            var owner = Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive);
            if (owner != null)
            {
                window.Owner = owner;
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }

            window.Show();
        }

        /// <summary>
        /// 显示自定义Dialog
        /// </summary>
        public bool? ShowCustomDialog<T>(T dialog) where T : DialogBase
        {
            var owner = GetActiveWindow();

            if (owner != null)
            {
                dialog.Owner = owner;
            }

            return dialog.ShowDialog();
        }
        /// <summary>
        /// 异步显示自定义Dialog
        /// </summary>
        public async Task<bool?> ShowCustomDialogAsync<T>(T dialog) where T : DialogBase
        {
            var owner = GetActiveWindow();

            if (owner != null)
            {
                dialog.Owner = owner;
            }

            // 在UI线程上显示Dialog
            return await Application.Current.Dispatcher.InvokeAsync(() => dialog.ShowDialog());
        }

        /// <summary>
        /// 获取当前活动窗口
        /// </summary>
        public Window GetActiveWindow()
        {
            return Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive) ??
                   Application.Current.MainWindow;
        }
        /// <summary>
        /// 在UI线程上执行操作
        /// </summary>
        private void InvokeOnUIThread(Action action)
        {
            if (Application.Current?.Dispatcher != null)
            {
                Application.Current.Dispatcher.Invoke(action);
            }
            else
            {
                action();
            }
        }
    }
}
