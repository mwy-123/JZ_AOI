
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Logging;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Input;

namespace JZNB.AOI.Common
{
    public partial class ViewModelBase : ObservableRecipient
    {
        /// <summary>
        /// 备用
        /// </summary>
        [ObservableProperty]
        private string? _Title;

        public LogService LogService = LogService.Instance;


        [RelayCommand]
        public void Close(Window win)
        {
            win?.Close();
        }

        /// <summary>
        /// 用于子类更新命令状态的接口
        /// </summary>
        protected virtual void NotifyCanExecute() { }

        public bool CanExecute()
        {
            return !Commons.IsBusy && !Commons.EAPConnected;
        }


  

        public ViewModelBase()
        {
            WeakReferenceMessenger.Default.Register<string, string>(this, Commons.TOKEN_UPDATE_COMMAND, (sender, wafer) =>
            {
                Utils.InvokeOnUIThread(() =>
                {
                    NotifyCanExecute();
                });               
            });
        }

    }

}
