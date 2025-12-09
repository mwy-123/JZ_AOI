using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using JZNB.AOI.Controls.ViewModels.User;

namespace JZNB.AOI.Controls.Views.User
{
    public partial class EditUserView : UserControl
    {
        private EditUserViewModel _currentVm;

        public EditUserView()
        {
            InitializeComponent();

            // 注册 PasswordChanged 事件（View -> ViewModel）
            PasswordBox.PasswordChanged += PasswordBox_PasswordChanged;
            ConfirmPasswordBox.PasswordChanged += ConfirmPasswordBox_PasswordChanged;

            // 当 DataContext 改变时，建立双向同步
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // 取消订阅旧 ViewModel 的事件
            if (_currentVm != null)
            {
                _currentVm.PropertyChanged -= ViewModel_PropertyChanged;
            }

            // 订阅新 ViewModel 的事件
            if (DataContext is EditUserViewModel vm)
            {
                _currentVm = vm;
                vm.PropertyChanged += ViewModel_PropertyChanged;

                // 初始同步：ViewModel -> View
                SyncPasswordsFromViewModel(vm);
            }
        }

        /// <summary>
        /// 监听 ViewModel 属性变化，同步到 PasswordBox（ViewModel -> View）
        /// </summary>
        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is EditUserViewModel vm)
            {
                switch (e.PropertyName)
                {
                    case nameof(EditUserViewModel.Password):
                        // 避免循环更新：只有值不同时才更新
                        if (PasswordBox.Password != (vm.Password ?? string.Empty))
                        {
                            PasswordBox.Password = vm.Password ?? string.Empty;
                        }
                        break;

                    case nameof(EditUserViewModel.ConfirmPassword):
                        if (ConfirmPasswordBox.Password != (vm.ConfirmPassword ?? string.Empty))
                        {
                            ConfirmPasswordBox.Password = vm.ConfirmPassword ?? string.Empty;
                        }
                        break;
                }
            }
        }

        /// <summary>
        /// 初始同步密码到界面
        /// </summary>
        private void SyncPasswordsFromViewModel(EditUserViewModel vm)
        {
            if (!string.IsNullOrEmpty(vm.Password))
                PasswordBox.Password = vm.Password;

            if (!string.IsNullOrEmpty(vm.ConfirmPassword))
                ConfirmPasswordBox.Password = vm.ConfirmPassword;
        }

        /// <summary>
        /// PasswordBox 变化时同步到 ViewModel（View -> ViewModel）
        /// </summary>
        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is EditUserViewModel vm)
            {
                // 避免循环更新
                if (vm.Password != PasswordBox.Password)
                {
                    vm.Password = PasswordBox.Password;
                }
            }
        }

        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is EditUserViewModel vm)
            {
                if (vm.ConfirmPassword != ConfirmPasswordBox.Password)
                {
                    vm.ConfirmPassword = ConfirmPasswordBox.Password;
                }
            }
        }
    }
}