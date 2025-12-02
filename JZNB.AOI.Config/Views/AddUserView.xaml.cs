using JZNB.AOI.Config.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace JZNB.AOI.Config.Views
{
    /// <summary>
    /// AddUserView.xaml 的交互逻辑
    /// </summary>
    public partial class AddUserView : UserControl
    {
        public AddUserView()
        {
            InitializeComponent();

            // 注册 PasswordChanged 事件
            PasswordBox.PasswordChanged += PasswordBox_PasswordChanged;
            ConfirmPasswordBox.PasswordChanged += ConfirmPasswordBox_PasswordChanged;

            // 当 DataContext 改变时，同步密码到界面
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is ViewModels.AddUserViewModel vm)
            {
                // 如果 ViewModel 中有初始密码，同步到界面
                if (!string.IsNullOrEmpty(vm.PassWord))
                    PasswordBox.Password = vm.PassWord;

                if (!string.IsNullOrEmpty(vm.ConfirmPassWord))
                    ConfirmPasswordBox.Password = vm.ConfirmPassWord;
            }
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.AddUserViewModel vm)
            {
                vm.PassWord = PasswordBox.Password;
            }
        }

        private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.AddUserViewModel vm)
            {
                vm.ConfirmPassWord = ConfirmPasswordBox.Password;
            }
        }
    }
}
