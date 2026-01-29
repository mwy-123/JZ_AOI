using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel;
using JZNB.AOI.Model.DbModel.Job;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Job
{
    public partial class JobMonitorViewModel : ViewModelBase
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
            WeakReferenceMessenger.Default.Register<ControlJob, string>(this, Commons.TOKEN_ADD_MONITOR_JOB, (obj, message) =>
            {
                var cj = message as ControlJob;
                if (cj != null)
                {
                    AddMonitorJob(cj);
                }

            });

            WeakReferenceMessenger.Default.Register<Tuple<Guid, Guid, string>, string>(this, Commons.TOKEN_UPDATE_MONITOR_PROCESS_JOB, (obj, tuple) =>
            {
                UpdateProcessJob(tuple);
            });

            WeakReferenceMessenger.Default.Register<Tuple<Guid, string>, string>(this, Commons.TOKEN_UPDATE_MONITOR_CONTROL_JOB, (obj, tuple) =>
            {
                UpdateControlJob(tuple);
            });
        }

        /// <summary>
        /// 更新ControlJob状态
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void UpdateControlJob(Tuple<Guid, string> tuple)
        {
            var list = MonitorJobs.ToList();
            var cjGuid = tuple.Item1;
            var state = tuple.Item2;
            var jobs = list.Where(m => m.CJGuid == cjGuid).ToList();
            if (jobs != null)
            {
                jobs.ForEach(m =>m.ControlJobState = state);
            }
        }


        /// <summary>
        /// 更新ProcessJob状态
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void UpdateProcessJob(Tuple<Guid, Guid, string> tuple)
        {
            var list = MonitorJobs.ToList();
            var cjGuid = tuple.Item1;
            var pjGuid = tuple.Item2;
            var state = tuple.Item3;
            var job = list.FirstOrDefault(m => m.CJGuid == cjGuid && m.PJGuid == pjGuid);
            if (job != null)
            {
                job.ProcessJobState = state;
            }
        }

        /// <summary>
        /// 更新UI
        /// </summary>
        private void AddMonitorJob(ControlJob cj)
        {
            Utils.InvokeOnUIThread(() =>
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                foreach (var pj in cj.PJList!)
                {
                    MonitorJobs!.Add(new MonitorJob()
                    {
                        CJGuid = cj.CJGuid,
                        PJGuid = pj.PJGuid,
                        ControlJobName = cj.CJName,
                        ProcessJobName = pj.PJName,
                        LoadPort = cj.LoadPort,
                        RecipeName = pj.RecipeName,
                        Slots = pj!.Lot!.Slots,
                        ControlJobState = cj.State,
                        ProcessJobState = pj.State,
                    });
                }


                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            });
            

        }
    }
}
