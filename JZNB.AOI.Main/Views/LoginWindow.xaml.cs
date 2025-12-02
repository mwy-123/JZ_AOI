using JZNB.AOI.Main.ViewModels;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace JZNB.AOI.Main.Views
{
    /// <summary>
    /// LoginWindow.xaml 的交互逻辑
    /// </summary>
    public partial class LoginWindow : Window
    {
        private readonly LoginWindowViewModel _viewModel;

        public LoginWindow()
        {
            InitializeComponent();
            _viewModel = NavService.Services!.GetRequiredService<LoginWindowViewModel>();
            DataContext = _viewModel;
        }

        /// <summary>
        /// 用于切换用户时刷新用户列表
        /// </summary>
        public void RefreshForSwitchUser()
        {
            _viewModel.IsSwitchUserMode = true;
            _viewModel.RefreshUserList();
        }
    }
}