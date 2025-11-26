using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Manual.TTV;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Manual.ViewModels
{
    public partial class TTVViewModels : INotifyPropertyChanged
    {

        private List<double> _data;
        private bool isContinuity;

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public List<double> Data
        {
            get { return _data; }
            set { _data = value; OnPropertyChanged(); }
        }

        [RelayCommand]
        public void btnInitialize_Click()
        {
            try
            {
                if (!TTVMgr.GetHandler().Open())
                {
                    MessageBox.Show("打开TTV相机失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"初始化失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        [RelayCommand]
        public void btnSingle_Click()
        {
            if (!TTVMgr.GetHandler().SetParameter())
            {
                MessageBox.Show("设置参数失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            if (!TTVMgr.GetHandler().StartAcquisition(true))
            {
                MessageBox.Show("开始采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            Data = TTVMgr.GetHandler().GetData();
        }
        [RelayCommand]
        public void btnContinuity_Click()
        {
            if (!TTVMgr.GetHandler().SetParameter())
            {
                MessageBox.Show("设置参数失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            isContinuity = true;
            Task.Run(() =>
            {
                while (isContinuity)
                {
                    if (!TTVMgr.GetHandler().StartAcquisition(false))
                    {
                        MessageBox.Show("开始采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    var tempData = TTVMgr.GetHandler().GetData();
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        Data = tempData;
                    });
                }
            });
        }
        [RelayCommand]
        public void btnStop_Click()
        {
            if (TTVMgr.GetHandler().StopAcquisition())
                isContinuity = false;
        }
        [RelayCommand]
        public void btnClose_Click()
        {
            if (TTVMgr.GetHandler().Close())
                isContinuity = false;
        }
        
    }
}
