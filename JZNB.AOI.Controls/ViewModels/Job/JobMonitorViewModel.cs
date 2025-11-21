using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Job
{
    public partial class JobMonitorViewModel:ViewModelBase
    {
        /// <summary>
        /// 模块名称，生成log用
        /// </summary>
        public string ModuleName { get; set; } = "MonitorJob";
        /// <summary>
        /// 绑定到UI的数据源
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<MonitorJob> monitorJobs = new ObservableCollection<MonitorJob>();

        public JobMonitorViewModel()
        {
            //接收消息更新UI
            WeakReferenceMessenger.Default.Register<string,string>(this, "MonitorJobs", (message, token) =>
            {
                UpdateMonitorJobs();
            });
        }

        /// <summary>
        /// 更新UI
        /// </summary>
        private void UpdateMonitorJobs()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            var cjList = GlobalData.CJList;

            foreach (var cj in cjList)
            {
                foreach (var pj in cj.PJList!)
                {
                    MonitorJobs!.Add(new MonitorJob()
                    {
                        ControlJobName = cj.CJName,
                        ProcessJobName = pj.PJName,
                        LoadPort = cj.LoadPort,
                        RecipeName = pj.RecipeName,
                        Slots = pj!.Lot!.Slots,
                        State = pj!.State,                       
                    });
                }
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            
        }
    }
}
