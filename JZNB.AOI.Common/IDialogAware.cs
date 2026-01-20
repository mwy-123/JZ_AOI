using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Navigation;

namespace JZNB.AOI.Common
{
    public interface IDialogAware
    {
        /// <summary>
        /// 设置Dialog窗口引用
        /// </summary>
        /// <param name="window"></param>
        void SetDialogWindow(DialogBase window);

        /// <summary>
        /// Dialog打开时调用
        /// </summary>
        void OnDialogOpened();


        /// <summary>
        /// Dialog打开时调用
        /// </summary>
        void OnDialogOpened(object parameter);

        /// <summary>
        /// Dialog关闭时调用
        /// </summary>
        void OnDialogClosing(ButtonResult buttonResult = ButtonResult.None);

        /// <summary>
        /// Dialog关闭后调用
        /// </summary>
        void OnDialogClosed(ButtonResult buttonResult = ButtonResult.None);

        /// <summary>
        /// 关闭Dialog
        /// </summary>
        /// <param name="dialogResult">Dialog结果</param>
        void CloseDialog(ButtonResult buttonResult);

    }
    /// <summary>
    /// Dialog ViewModel基类
    /// </summary>
    public abstract class DialogViewModelBase : ViewModelBase, IDialogAware
    {
        public string Title { get; set; } = "AOI Dialog";
        private bool _isBusy;
        private string _busyMessage;
        private DialogBase _dialogWindow;

        public object DialogParameter { get; set; }
        /// <summary>
        /// 设置Dialog窗口引用
        /// </summary>
        public void SetDialogWindow(DialogBase window)
        {
            _dialogWindow = window;
        }

        /// <summary>
        /// Dialog打开时调用
        /// </summary>
        public virtual void OnDialogOpened()
        {
            // 子类可以重写此方法处理打开逻辑
        }
        /// <summary>
        /// Dialog打开时调用
        /// </summary>
        public virtual void OnDialogOpened(object parameter)
        {
            // 子类可以重写此方法处理打开逻辑
        }
        /// <summary>
        /// Dialog关闭时调用
        /// </summary>
        public virtual void OnDialogClosing(ButtonResult buttonResult= ButtonResult.None)
        {
            // 子类可以重写此方法处理关闭逻辑
        }

        /// <summary>
        /// Dialog关闭后调用
        /// </summary>
        public virtual void OnDialogClosed(ButtonResult buttonResult = ButtonResult.None)
        {
            // 子类可以重写此方法处理关闭后逻辑
        }

        /// <summary>
        /// 关闭Dialog
        /// </summary>
        public virtual void CloseDialog(ButtonResult buttonResult = ButtonResult.Cancel)
        {
            if (_dialogWindow != null)
            {
                _dialogWindow.ButtonResult = buttonResult;
                _dialogWindow.Close();
            }
        }

        public virtual void CloseDialog(ButtonResult buttonResult = ButtonResult.Cancel,object parameter = null)
        {
            if (_dialogWindow != null)
            {
                _dialogWindow.ButtonResult = buttonResult;
                _dialogWindow.Paramer = parameter;
                _dialogWindow.Close();
            }
        }

        #region INotifyPropertyChanged实现
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion
    }

}
