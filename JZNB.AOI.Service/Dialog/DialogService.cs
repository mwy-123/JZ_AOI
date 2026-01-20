using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.NavContainer;
using log4net;
using Microsoft.Extensions.DependencyInjection;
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

    public class DialogService : IDialogService
    {
        public delegate void DialogClosedDelegate(ButtonResult buttonResult, object parameter = null);

        public bool? ShowKeyedDialog<T>(string key, bool isShowBtn = true) where T : IUserControl
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase(isShowBtn);
            if (owner != null)
            {
                dialogBase.Owner = owner;
                var dialog = NavService.Services!.GetKeyedService<T>(key);
                if (dialog == null)
                {
                    var str = Utils.TryFindResource("CannotFindStr", "Can not Find");
                    LogService.Instance.Error($"{str} {key}");
                    return false;
                }
                dialogBase.DialogContent = dialog!;

            }

            return dialogBase.ShowDialog();
        }

      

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
        public bool? ShowCustomDialog<T>() where T : UserControl
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase();

            if (owner != null)
            {
                dialogBase.Owner = owner;
                var dialog = NavService.Services!.GetRequiredService<T>();

                dialogBase.DialogContent = dialog;

            }

            return dialogBase.ShowDialog();
        }
        /// <summary>
        /// 显示自定义Dialog
        /// </summary>
        public bool? ShowCustomDialog<T, T2>(object parameter, DialogClosedDelegate callback = null)
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase();
            if (owner != null)
            {
                dialogBase.Owner = owner;
                try
                {
                    var dialog = NavService.Services!.GetRequiredService<T>() as UserControl;
                    // 尝试按两种接口获取 VM：DialogViewModelBase 或 IDialogAware
                    var dialogVMObj = NavService.Services!.GetRequiredService<T2>();
                    DialogViewModelBase dialogVMAsBase = dialogVMObj as DialogViewModelBase;
                    IDialogAware dialogVMAware = dialogVMObj as IDialogAware;

                    dialogVMAware?.SetDialogWindow(dialogBase);
                    // 将参数赋值到 DialogViewModelBase.DialogParameter（如果可用）
                    if (dialogVMAsBase != null)
                    {
                        dialogVMAsBase.DialogParameter = parameter;
                    }

                    // 绑定 DataContext
                    dialog.DataContext = dialogVMObj;

                    // 设置 DialogBase 标题（如果 ViewModel 有 Title 属性）
                    var titleProp = dialogVMObj?.GetType().GetProperty("Title");
                    if (titleProp != null)
                    {
                        try
                        {
                            var titleVal = titleProp.GetValue(dialogVMObj) as string;
                            if (!string.IsNullOrEmpty(titleVal))
                                dialogBase.Title = titleVal;
                        }
                        catch { }
                    }

                    // Loaded -> 通知 ViewModel 打开（带参数优先）
                    dialogBase.Loaded += (s, e) =>
                    {
                        try
                        {
                            if (dialogVMAware != null)
                            {
                                dialogVMAsBase.OnDialogOpened(parameter);
                            }
                        }
                        catch (Exception ex)
                        {
                            ILog log = LogManager.GetLogger(typeof(DialogService));
                            log.Error("OnDialogOpened error: " + ex.Message);
                        }
                    };

                    // Closing -> 通知 ViewModel 即将关闭
                    dialogBase.Closing += (s, e) =>
                    {
                        try
                        {
                            dialogVMAsBase?.OnDialogClosing(dialogBase.ButtonResult);
                        }
                        catch (Exception ex)
                        {
                            ILog log = LogManager.GetLogger(typeof(DialogService));
                            log.Error("OnDialogClosing error: " + ex.Message);
                        }
                    };

                    // Closed -> 通知 ViewModel 已关闭，并执行回调（传入 ButtonResult 与 ViewModel 返回值）
                    dialogBase.Closed += (s, e) =>
                    {
                        try
                        {
                            dialogVMAsBase?.OnDialogClosed(dialogBase.ButtonResult);
                            object vmResult = null;
                            var vm = dialog.DataContext;
                            if (vm != null)
                            {
                                // 约定查找常用属性名来获取 ViewModel 返回值
                                var prop = vm.GetType().GetProperty("DialogResultParameter")
                                           ?? vm.GetType().GetProperty("DialogResult")
                                           ?? vm.GetType().GetProperty("Result")
                                           ?? vm.GetType().GetProperty("ReturnValue")
                                           ?? vm.GetType().GetProperty("DialogReturnValue");
                                if (prop != null)
                                {
                                    vmResult = prop.GetValue(vm);
                                }
                                else
                                {
                                    // 若没有明确的返回属性，可尝试查找名为 "GetResult" 的方法
                                    var method = vm.GetType().GetMethod("GetResult", System.Type.EmptyTypes);
                                    if (method != null)
                                    {
                                        vmResult = method.Invoke(vm, null);
                                    }
                                }
                            }

                            try
                            {
                                callback?.Invoke(dialogBase.ButtonResult, vmResult);
                            }
                            catch (Exception cbEx)
                            {
                                ILog log = LogManager.GetLogger(typeof(DialogService));
                                log.Error("Dialog closed callback error: " + cbEx.Message);
                            }
                        }
                        catch (Exception ex)
                        {
                            ILog log = LogManager.GetLogger(typeof(DialogService));
                            log.Error("Dialog Closed handler error: " + ex.Message);
                        }
                    };

                    dialogBase.DialogContent = dialog;
                }
                catch (Exception ex)
                {
                    ILog log = LogManager.GetLogger(typeof(DialogService));
                    log.Error("ShowCustomDialog Error: " + ex.Message);
                    return false;
                }


            }

            return dialogBase.ShowDialog();
        }

        public bool? ShowCustomDialog<T, T2>(object parameter, bool isShowBtn = true, DialogClosedDelegate callback = null)
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase(isShowBtn);
            if (owner != null)
            {
                dialogBase.Owner = owner;
                try
                {
                    var dialog = NavService.Services!.GetRequiredService<T>() as UserControl;
                    // 尝试按两种接口获取 VM：DialogViewModelBase 或 IDialogAware
                    var dialogVMObj = NavService.Services!.GetRequiredService<T2>();
                    DialogViewModelBase dialogVMAsBase = dialogVMObj as DialogViewModelBase;
                    IDialogAware dialogVMAware = dialogVMObj as IDialogAware;

                    dialogVMAware?.SetDialogWindow(dialogBase);
                    // 将参数赋值到 DialogViewModelBase.DialogParameter（如果可用）
                    if (dialogVMAsBase != null)
                    {
                        dialogVMAsBase.DialogParameter = parameter;
                    }

                    // 绑定 DataContext
                    dialog.DataContext = dialogVMObj;

                    // 设置 DialogBase 标题（如果 ViewModel 有 Title 属性）
                    var titleProp = dialogVMObj?.GetType().GetProperty("Title");
                    if (titleProp != null)
                    {
                        try
                        {
                            var titleVal = titleProp.GetValue(dialogVMObj) as string;
                            if (!string.IsNullOrEmpty(titleVal))
                                dialogBase.Title = titleVal;
                        }
                        catch { }
                    }

                    // Loaded -> 通知 ViewModel 打开（带参数优先）
                    dialogBase.Loaded += (s, e) =>
                    {
                        try
                        {
                            if (dialogVMAware != null)
                            {
                                dialogVMAsBase.OnDialogOpened(parameter);
                            }
                        }
                        catch (Exception ex)
                        {
                            ILog log = LogManager.GetLogger(typeof(DialogService));
                            log.Error("OnDialogOpened error: " + ex.Message);
                        }
                    };

                    // Closing -> 通知 ViewModel 即将关闭
                    dialogBase.Closing += (s, e) =>
                    {
                        try
                        {
                            dialogVMAsBase?.OnDialogClosing(dialogBase.ButtonResult);
                        }
                        catch (Exception ex)
                        {
                            ILog log = LogManager.GetLogger(typeof(DialogService));
                            log.Error("OnDialogClosing error: " + ex.Message);
                        }
                    };

                    // Closed -> 通知 ViewModel 已关闭，并执行回调（传入 ButtonResult 与 ViewModel 返回值）
                    dialogBase.Closed += (s, e) =>
                    {
                        try
                        {
                            dialogVMAsBase?.OnDialogClosed(dialogBase.ButtonResult);
                            object vmResult = null;
                            var vm = dialog.DataContext;

                            try
                            {
                                callback?.Invoke(dialogBase.ButtonResult, dialogBase.Paramer);
                            }
                            catch (Exception cbEx)
                            {
                                ILog log = LogManager.GetLogger(typeof(DialogService));
                                log.Error("Dialog closed callback error: " + cbEx.Message);
                            }
                        }
                        catch (Exception ex)
                        {
                            ILog log = LogManager.GetLogger(typeof(DialogService));
                            log.Error("Dialog Closed handler error: " + ex.Message);
                        }
                    };

                    dialogBase.DialogContent = dialog;
                }
                catch (Exception ex)
                {
                    ILog log = LogManager.GetLogger(typeof(DialogService));
                    log.Error("ShowCustomDialog Error: " + ex.Message);
                    return false;
                }


            }

            return dialogBase.ShowDialog();
        }

        /// <summary>
        /// 显示自定义Dialog(有参传递) 且 显示 窗口按钮
        /// </summary>
        public bool? ShowCustomDialog<T, T2>(object parameter)
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase();
            if (owner != null)
            {
                dialogBase.Owner = owner;
                var dialog = NavService.Services!.GetRequiredService<T>() as UserControl;
                IDialogAware dialogVM = NavService.Services!.GetRequiredService<T2>() as IDialogAware;
                dialog.DataContext = dialogVM;
                dialogBase.Loaded += (s, e) =>
                {
                    dialogVM.OnDialogOpened(parameter);
                };
                dialogBase.Closing += (s, e) =>
                {
                    dialogVM.OnDialogClosing();
                };
                dialogBase.Closed += (s, e) =>
                {
                    dialogVM.OnDialogClosed();
                };
                dialogBase.DialogContent = dialog;
            }

            return dialogBase.ShowDialog();
        }

        /// <summary>
        /// 显示自定义Dialog(有参传递) 且 不显示 窗口按钮
        /// </summary>
        /// <typeparam name="T">View</typeparam>
        /// <typeparam name="T2">View Model</typeparam>
        /// <param name="parameter">传入参数</param>
        /// <param name="isShowBtn">是否显示 DialogBase 窗口按钮</param>
        /// <returns></returns>
        public bool? ShowCustomDialog<T, T2>(object parameter = null, bool isShowBtn = true)
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase(isShowBtn);
            if (owner != null)
            {
                dialogBase.Owner = owner;
                var dialog = NavService.Services!.GetRequiredService<T>() as UserControl;
                IDialogAware dialogVM = NavService.Services!.GetRequiredService<T2>() as IDialogAware;
                dialogVM?.SetDialogWindow(dialogBase);
                dialog.DataContext = dialogVM;
                dialogBase.Loaded += (s, e) =>
                {
                    dialogVM.OnDialogOpened(parameter);
                };
                dialogBase.Closing += (s, e) =>
                {
                    dialogVM.OnDialogClosing();
                };
                dialogBase.Closed += (s, e) =>
                {
                    dialogVM.OnDialogClosed();
                };
                dialogBase.DialogContent = dialog;
            }

            return dialogBase.ShowDialog();
        }

        /// <summary>
        /// 显示自定义Dialog(无参传递)
        /// </summary>
        public bool? ShowCustomDialog<T, T2>()
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase();
            if (owner != null)
            {
                dialogBase.Owner = owner;
                var dialog = NavService.Services!.GetRequiredService<T>() as UserControl;
                IDialogAware dialogVM = NavService.Services!.GetRequiredService<T2>() as IDialogAware;
                dialog.DataContext = dialogVM;
                dialogBase.Loaded += (s, e) =>
                {
                    dialogVM.OnDialogOpened();
                };
                dialogBase.Closing += (s, e) =>
                {
                    dialogVM.OnDialogClosing();
                };
                dialogBase.Closed += (s, e) =>
                {
                    dialogVM.OnDialogClosed();
                };
                dialogBase.DialogContent = dialog;
            }

            return dialogBase.ShowDialog();
        }


        /// <summary>
        /// 异步显示自定义Dialog
        /// </summary>
        public async Task<bool?> ShowCustomDialogAsync<T>() where T : UserControl
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase();
            if (owner != null)
            {
                dialogBase.Owner = owner;
                var dialog = NavService.Services!.GetRequiredService<T>();
                dialogBase.DialogContent = dialog;
            }

            // 在UI线程上显示Dialog
            return await Application.Current.Dispatcher.InvokeAsync(() => dialogBase.ShowDialog());
        }

        /// <summary>
        /// 异步显示自定义Dialog
        /// </summary>
        public async Task<bool?> ShowCustomDialogAsync<T, T2>() where T : UserControl, T2 where T2 : IDialogAware
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase();
            if (owner != null)
            {
                dialogBase.Owner = owner;
                var dialog = NavService.Services!.GetRequiredService<T>();
                IDialogAware dialogVM = NavService.Services!.GetRequiredService<T2>();
                dialog.DataContext = dialogVM;
                dialogBase.Loaded += (s, e) =>
                {
                    dialogVM.OnDialogOpened();
                };
                dialogBase.Closing += (s, e) =>
                {
                    dialogVM.OnDialogClosing();
                };
                dialogBase.Closed += (s, e) =>
                {
                    dialogVM.OnDialogClosed();
                };
                dialogBase.DialogContent = dialog;
            }

            // 在UI线程上显示Dialog
            return await Application.Current.Dispatcher.InvokeAsync(() => dialogBase.ShowDialog());
        }

        /// <summary>
        /// 异步显示自定义Dialog
        /// </summary>
        public async Task<bool?> ShowCustomDialogAsync<T, T2>(object parameter) where T : UserControl, T2 where T2 : IDialogAware
        {
            var owner = GetActiveWindow();
            DialogBase dialogBase = new DialogBase();
            if (owner != null)
            {
                dialogBase.Owner = owner;
                var dialog = NavService.Services!.GetRequiredService<T>();
                IDialogAware dialogVM = NavService.Services!.GetRequiredService<T2>();
                dialog.DataContext = dialogVM;
                dialogBase.Loaded += (s, e) =>
                {
                    dialogVM.OnDialogOpened(parameter);
                };
                dialogBase.Closing += (s, e) =>
                {
                    dialogVM.OnDialogClosing();
                };
                dialogBase.Closed += (s, e) =>
                {
                    dialogVM.OnDialogClosed();
                };
                dialogBase.DialogContent = dialog;
            }

            // 在UI线程上显示Dialog
            return await Application.Current.Dispatcher.InvokeAsync(() => dialogBase.ShowDialog());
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
    public class DialogResultParameter
    {
        public Dictionary<string, object> Parameters { get; set; } = new Dictionary<string, object>();
    }
}
