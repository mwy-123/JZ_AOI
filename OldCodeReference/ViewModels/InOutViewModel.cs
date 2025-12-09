using JZNB.AOI.Manual.MotionIO;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace JZNB.AOI.Manual.ViewModels
{
    public class InOutViewModel : INotifyPropertyChanged
    {
        #region 变量
        // 增加字段用于存储上一次的值，避免不必要的更新
        private List<int> _previousInData = new List<int>();
        private List<int> _previousOutData = new List<int>();
        private bool _isProcessing = false; // 防止重入
        #endregion

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private string irTrigger;
        public string IrTrigger
        {
            get => irTrigger;
            set
            {
                irTrigger = value;
                OnPropertyChanged();
            }
        }

        //界面更新
        private DispatcherTimer _timer;

        #region 输入输出
        private ObservableCollection<IoItem> _ioInItems;
        /// <summary>
        /// 输入
        /// </summary>
        public ObservableCollection<IoItem> IoInItems
        {
            get { return _ioInItems; }
            set
            {
                _ioInItems = value;
                OnPropertyChanged();

            }
        }
        private ObservableCollection<IoItem> _ioOutItems;
        /// <summary>
        /// 输出
        /// </summary>
        public ObservableCollection<IoItem> IoOutItems
        {
            get { return _ioOutItems; }
            set
            {
                _ioOutItems = value;
                OnPropertyChanged();
            }
        }
        #endregion
        /// <summary>
        /// 构造函数 初始化数据
        /// </summary>
        public InOutViewModel()
        {
            IoMgr.GetHandler().ReadCfgFromXml();
            IoInItems = new ObservableCollection<IoItem>();
            IoOutItems = new ObservableCollection<IoItem>();
            foreach (var item in IoMgr.GetHandler().m_dicIn)
            {

                IoInItems.Add(new IoItem
                {
                    Name = item.Value + ":" + item.Key,
                    Color = "#FF0AEF38"
                });
            }
            foreach (var item in IoMgr.GetHandler().m_dicOut)
            {
                IoOutItems.Add(new IoItem
                {
                    Name = item.Value + ":" + item.Key,
                    Color = "#FF0AEF38",
                    ButtonClickCommand = new Command(OnItemClicked)
                });
            }
            //InitializeTimer();
        }
        private void InitializeTimer()
        {
            _timer = new DispatcherTimer
            {
                // 设置时间间隔为50ms
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }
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
                    ProcessIOData();
                });

            }
            finally
            {
                _isProcessing = false;
            }
        }
        /// <summary>
        /// 读取全部IO
        /// </summary>
        private void ProcessIOData()
        {
            int nCard = IoMgr.GetHandler().m_listCard.Count;

            // 调整历史数据列表长度（只增不减，避免重建）
            AdjustListLength(_previousInData, nCard);
            AdjustListLength(_previousOutData, nCard);

            // 收集需要更新的颜色（只记录变化项）
            var inUpdates = new Dictionary<int, string>();
            var outUpdates = new Dictionary<int, string>();
            int nIntCount = 0;
            int nOutCount = 0;
            // 处理IO数据（纯计算，不操作UI）
            for (int j = 0; j < nCard; j++)
            {
                #region // 处理输入IO
                var ioctrlIn = IoMgr.GetHandler().m_listCard.ElementAt(j);
                int nDataIn = 0;

                ioctrlIn.ReadIOIn(nDataIn);

                if (nDataIn != _previousInData[j])
                {
                    int nOldData = _previousInData[j];
                    _previousInData[j] = nDataIn;
                    for (int i = 0; i < ioctrlIn.m_strArrayIn.Length; i++)
                    {

                        nIntCount = j * 32 + i;
                        if (string.IsNullOrEmpty(ioctrlIn.m_strArrayIn[i]))
                            continue;
                        int nOld = (nOldData & (1 << i)) != 0 ? 1 : 0;
                        int nNew = (nDataIn & (1 << i)) != 0 ? 1 : 0;
                        if (nOld == nNew)
                            continue;
                        string str = nNew == 0 ? "Gray" : "#FF0AEF38";
                        if (inUpdates.ContainsKey(nIntCount))
                        {
                            if (inUpdates[nIntCount] != str)
                            {
                                inUpdates[nIntCount] = str;
                            }
                        }
                        else
                        {
                            inUpdates.Add(nIntCount, str);
                        }
                    }
                }
                #endregion

                #region // 处理输出IO
                var ioctrlOut = IoMgr.GetHandler().m_listCard.ElementAt(j);
                int nDataOut = 0;
                ioctrlOut.ReadIOOut(nDataOut);

                if (nDataOut != _previousOutData[j])
                {
                    int nOldData = _previousOutData[j];
                    _previousOutData[j] = nDataOut;
                    for (int i = 0; i < ioctrlOut.m_strArrayOut.Length; i++)
                    {
                        nOutCount = j * 32 + i;
                        if (string.IsNullOrEmpty(ioctrlOut.m_strArrayOut[i]))
                            continue;
                        int nOld = (nOldData & (1 << i)) != 0 ? 1 : 0;
                        int nNew = (nDataOut & (1 << i)) != 0 ? 1 : 0;
                        if (nOld == nNew)
                            continue;
                        string str = nNew == 0 ? "Gray" : "#FF0AEF38";
                        if (outUpdates.ContainsKey(nOutCount))
                        {
                            if (outUpdates[nOutCount] != str)
                            {
                                outUpdates[nOutCount] = str;
                            }
                        }
                        else
                            outUpdates.Add(nOutCount, str);

                    }
                }
                #endregion
            }
            //批量更新颜色属性（仅修改属性，不重建UI）
            UpdateColorsInBatch(true, IoInItems, inUpdates);
            UpdateColorsInBatch(false, IoOutItems, outUpdates);

        }
        // 调整列表长度（只增加不减少，避免重建集合）
        private void AdjustListLength(List<int> list, int targetLength)
        {
            if (list.Count < targetLength)
            {
                // 不足则补充-1
                for (int i = list.Count; i < targetLength; i++)
                {
                    list.Add(-1);
                }
            }
        }

        // 批量更新颜色（仅修改属性，触发最小化UI刷新）
        private void UpdateColorsInBatch(bool bIsIn, IEnumerable<IoItem> items, Dictionary<int, string> updates)
        {
            if (updates.Count == 0) return;
            var itemList = items as IList<IoItem> ?? items.ToList();
            foreach (var update in updates)
            {
                int index = update.Key;
                if (index >= 0 && index < itemList.Count)
                {
                    // 仅修改Color属性（触发单个项的UI刷新，而非整个列表）
                    if (bIsIn)
                        IoInItems[index].Color = update.Value;
                    else
                        IoOutItems[index].Color = update.Value;
                }
            }
        }
        // 命令执行方法（处理按钮点击）
        private void OnItemClicked(object parameter)
        {
            // parameter 是当前点击的数据项（IoItem）
            if (parameter is IoItem clickedItem)
            {
                IoItem ioItem = parameter as IoItem;
                // 处理点击逻辑，例如：
                ioItem.Color = ioItem.Color == "#FF0AEF38" ? "Gray" : "#FF0AEF38";
                IoMgr.GetHandler().WriteIoBit(1, 0, 1);
            }
        }

    }
    public class IoItem : INotifyPropertyChanged
    {
        private string _name;
        private string _color;

        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                OnPropertyChanged();
            }
        }
        public string Color
        {
            get => _color;
            set
            {
                if (_color != value) // 避免重复通知
                {
                    _color = value;
                    OnPropertyChanged(); // 触发属性变更事件
                }
            }
        }

        // 实现INotifyPropertyChanged接口
        public event PropertyChangedEventHandler PropertyChanged;

        // 触发属性变更通知的方法
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public ICommand ButtonClickCommand { get; set; }
    }
}
