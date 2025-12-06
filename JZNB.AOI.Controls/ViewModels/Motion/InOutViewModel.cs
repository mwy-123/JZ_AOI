using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Service.Motion;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Printing;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.ViewModels.Motion
{
    public partial class InOutViewModel : ViewModelBase
    {
        #region 变量
        // 增加字段用于存储上一次的值，避免不必要的更新
        private List<int> _previousInData = new List<int>();
        private List<int> _previousOutData = new List<int>();
        private bool _isProcessing = false; // 防止重入
        //界面更新
        private DispatcherTimer _timer;

        /// <summary>
        /// 输入个数
        /// </summary>
        private int inCount = 64;
        /// <summary>
        /// 输出个数
        /// </summary>
        private int outCount = 64;

        private string onColor = "#FF0AEF38";
        private string OffColor = "Gray";

        /// <summary>
        /// 输入信号
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string> _InSignal = new ObservableCollection<string>();

        /// <summary>
        /// 输出信号
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string> _OutSignal = new ObservableCollection<string>();

        #endregion

        IMotionService motion;

        [RelayCommand]
        public void SetOutSignal(string strBit)
        {
            int bit = Convert.ToInt32(strBit);
            bool value = OutSignal[bit] == onColor ? false : true;
            motion.WriteOutputBit(0, bit, true);
        }


        /// <summary>
        /// 构造函数 初始化数据
        /// </summary>
        public InOutViewModel(IMotionService motion)
        {
            this.motion = motion;

            for (int i = 0; i < inCount; i++)
            {
                InSignal.Add(OffColor);
            }
            for (int i = 0; i < outCount; i++)
            {
                OutSignal.Add(OffColor);
            }
            Task.Run(() =>
            {
                while (true)
                {
                    #region 输入
                    if (motion != null)
                    {
                        for (int i = 0; 10 > i; i++)
                        {
                            InSignal[i] = motion.ReadInputBit(0, i) ? onColor : OffColor;
                        }
                    }
                    #endregion

                    #region 输出
                    if (motion != null)
                    {
                        for (int i = 0; 10 > i; i++)
                        {
                            OutSignal[i] = motion.ReadOutputBit(0, i) ? onColor : OffColor;
                        }
                    }
                    #endregion

                    Task.Delay(100).Wait();
                }

            });


        }
        //private void InitializeTimer()
        //{
        //    _timer = new DispatcherTimer
        //    {
        //        // 设置时间间隔为50ms
        //        Interval = TimeSpan.FromMilliseconds(50)
        //    };
        //    _timer.Tick += Timer_Tick;
        //    _timer.Start();
        //}
        /// <summary>
        /// io扫描定时器
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void Timer_Tick(object sender, EventArgs e)
        {
            // 防止重入，避免上一次处理未完成又开始新的处理

            if (_isProcessing)
                return;

            _isProcessing = true;
            try
            {
                await Task.Run(() =>
                {
                    #region 输入
                    if (motion != null)
                    {
                        for (int i = 0; 10 > i; i++)
                        {
                            InSignal[i] = motion.ReadInputBit(0, i) ? onColor : OffColor;
                        }
                    }
                    #endregion

                    #region 输出
                    if (motion != null)
                    {
                        for (int i = 0; 10 > i; i++)
                        {
                            OutSignal[i] = motion.ReadOutputBit(0, i) ? onColor : OffColor;
                        }
                    }
                    #endregion



                });

            }
            catch 
            {
                _timer.Stop();
            }
            finally
            {
                _isProcessing = false;
            }
        }



    }
}
