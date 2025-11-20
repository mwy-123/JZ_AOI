
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using JZNB.AOI.Logging;

namespace JZNB.AOI.Common
{
    public partial class ViewModelBase:ObservableRecipient
    {
        /// <summary>
        /// 备用
        /// </summary>
        [ObservableProperty]
        private string? _Title;


        /// <summary>
        /// 此属性会触发按键Disable
        /// </summary>
        private bool _IsBusy;
        public bool IsBusy
        {
            get { return _IsBusy; }
            set {SetProperty(ref _IsBusy, value);CommandManager.InvalidateRequerySuggested(); }
        }

        public LogService LogService = LogService.Instance;
        //[ObservableProperty]
        //[NotifyCanExecuteChangedFor(nameof(TestCommand))]
        //private bool _IsBusy;

        //[RelayCommand(CanExecute = nameof(IsBusy))]
        //private void Test()
        //{
        //    Debug.WriteLine("Click");
        //}

        [RelayCommand]
        public void Close(Window win)
        {
            win?.Close();
        }


        public ViewModelBase()
        {
            //重新执行各个命令的CanExecute
            CommandManager.RequerySuggested += (s, e) =>
            {
                this.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                  .Where(m => m.PropertyType == typeof(RelayCommand) && m.CanRead)
                  .Select(m => m.GetValue(this) as RelayCommand)
                  .Where(m => m != null)
                  .Cast<RelayCommand>().ToList()
                  .ForEach(m => m.NotifyCanExecuteChanged());
            };
        }
    }

}
