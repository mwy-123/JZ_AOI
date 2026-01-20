using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// DialogBase.xaml 的交互逻辑
    /// </summary>
    public partial class DialogBase : Window
    {
        /// <summary>
        /// 是否需要显示按钮
        /// </summary>
        private bool isShowBtn;

        public bool IsShowBtn
        {
            get { return isShowBtn; }
            set { isShowBtn = value; OnPropertyChanged(); OnPropertyChanged(nameof(isShowBtn)); }
        }

        /// <summary>
        /// 传出参数
        /// </summary>
        private object paramer;

        public object Paramer
        {
            get { return paramer; }
            set { paramer = value; OnPropertyChanged(); OnPropertyChanged(nameof(paramer)); }
        }

        public Visibility BtnPanelVisibility => IsShowBtn ? Visibility.Visible : Visibility.Collapsed;

        public DialogBase(bool isShowBtn = true)
        {
            InitializeComponent();
            DataContext = this;
            Loaded += DialogBase_Loaded;
            IsShowBtn = isShowBtn;
        }

        private void DialogBase_Loaded(object sender, RoutedEventArgs e)
        {
            // 设置窗口位置为屏幕中央
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        public static readonly DependencyProperty DialogContentProperty =
            DependencyProperty.Register("DialogContent", typeof(object), typeof(DialogBase));


        public string Title { get; set; } = "AOI Dialog";



        public ButtonResult ButtonResult { get; set; } = ButtonResult.None;

        public object DialogContent
        {
            get { return GetValue(DialogContentProperty); }
            set { SetValue(DialogContentProperty, value); }
        }
        /// <summary>
        /// Dialog结果改变事件处理
        /// </summary>
        private static void OnDialogResultChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DialogBase window)
            {
                window.DialogResult = e.NewValue as bool?;
            }
        }

        #region INotifyPropertyChanged实现
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public Action<ButtonResult> DialogResultChangedAction { get; set; }
        #endregion
        public ICommand ConfirmCommand => new RelayCommand(() => 
        {
            ButtonResult = ButtonResult.OK;
            this.DialogResult = true;
            try
            {
                Close();
            }
            catch { }
        });
        public ICommand CancelCommand => new RelayCommand(() =>
        {
            ButtonResult = ButtonResult.Cancel;        
            try
            {
                Close();
            }
            catch { }
        });
    }
}
