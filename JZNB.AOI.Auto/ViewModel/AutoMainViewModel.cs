using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZNB.AOI.Algo;
using JZNB.AOI.Auto.Model;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.DbService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xaml.Behaviors.Media;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Printing;
using System.Reflection;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;

namespace JZNB.AOI.Auto.ViewModel
{
    public partial class AutoMainViewModel : ViewModelBase
    {
        /// <summary>
        /// 当前模块名字，打印log用
        /// </summary>
        public string ModuleName { get; set; } = "Auto";

        /// <summary>
        /// 暂停标志
        /// </summary>
        private bool _IsPaused;

        public bool IsPaused
        {
            get { return _IsPaused; }
            set { SetProperty(ref _IsPaused, value); NotifyCanExecute(); }
        }


        /// <summary>
        /// 存储跑货槽位信息
        /// </summary>
        public List<SlotInfo> RunSlots = new List<SlotInfo>();


        /// <summary>
        /// 对应Recipe选择ViewModel
        /// </summary>
        [ObservableProperty]
        private RecipeViewModel? _RecipeVM;


        /// <summary>
        /// LoadPort的ViewModel
        /// </summary>
        [ObservableProperty]
        private LoadPortViewModel? _LPVM;

        /// <summary>
        /// 更新命令状态
        /// </summary>
        protected override void NotifyCanExecute()
        {
            AddJobCommand.NotifyCanExecuteChanged();
            RunJobCommand.NotifyCanExecuteChanged();
            PauseJobCommand.NotifyCanExecuteChanged();
            ResumeJobCommand.NotifyCanExecuteChanged();
            RecoverCommand.NotifyCanExecuteChanged();
            ResetCommand.NotifyCanExecuteChanged();
            AbortJobCommand.NotifyCanExecuteChanged();
        }

        /// <summary>
        /// 普通的判断是否可以执行
        /// </summary>
        /// <returns></returns>
        private bool CanExecute()
        {
            return !Commons.IsBusy && !Commons.EAPRemote;
        }

        /// <summary>
        /// Pause是否可以执行
        /// </summary>
        /// <returns></returns>
        private bool PauseCanExecute()
        {
            return Commons.IsBusy && !Commons.EAPRemote;
        }


        /// <summary>
        /// Resume是否可以执行
        /// </summary>
        /// <returns></returns>
        private bool ResumeCanExecute()
        {
            return IsPaused;
        }

        //Sequence服务对象
        ISequence seq;
        IMeasure measure;
        public AutoMainViewModel(ISequence seq, IMeasure measure)
        {
            RecipeVM = NavService.Services?.GetRequiredService<RecipeViewModel>()!;
            this.seq = seq;
            this.measure = measure;
            StartRunJobQueueTask();

            WeakReferenceMessenger.Default.Register<string, string>(this, Commons.TOKEN_RUN_JOB_S2F41, (sender, lot) =>
            {
                PrepareJobByS2F41();
                RunJob();
            });


        }

        /// <summary>
        /// 开始运行任务队列
        /// </summary>
        private void StartRunJobQueueTask()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            Task.Run(() =>
            {
                while (!GlobalData.StopJob)
                {                   
                    if (GlobalData.CJList.TryTake(out ControlJob? cj))
                    {
                        var str = Utils.TryFindResource("WaitJobEventStr", "Wait Job Event");
                        LogService.Instance.Info($"{str}", ModuleName);
                        GlobalData.JobEvent.WaitOne();
                        if (cj != null)
                        {
                            cj.State = eControlJobState.SELECTED.ToString();
                            UpdateControlJobState(cj);
                            RunControlJob(cj);
                        }
                    }
                }
            });
        }

        /// <summary>
        /// 运行Control JOB
        /// </summary>
        /// <param name="cj">Control Job</param>
        /// <returns></returns>
        private bool RunControlJob(ControlJob cj)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                cj.State = eControlJobState.EXECUTING.ToString();
                UpdateControlJobState(cj);
                str = Utils.TryFindResource("ControlJobStr", "Control Job");
                LogService.Instance.Info($"{str}:{cj.CJName}", ModuleName);
                foreach (var pj in cj.PJList!)
                {
                    if (RunProcessJob(pj!))
                    {
                        break;
                    }
                }

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                cj.State = eControlJobState.COMPLETED.ToString();
                UpdateControlJobState(cj);
                return true;
            }
            catch (Exception ex)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
                return false;
            }
            finally
            {
                if (GlobalData.CJList.Count == 0)
                {
                    var str = Utils.TryFindResource("AllJobsCompleteStr", "All jobs completed");
                    LogService.Instance.Info(str, ModuleName);
                    Commons.IsBusy = false;
                    GlobalData.TowerState.Idle = true;
                    GlobalData.JobEvent.Reset();
                    str = Utils.TryFindResource("ResetJobEventStr", "Set job event");
                    LogService.Instance.Info($"{str}", ModuleName);
                }

            }

        }


        private bool RunProcessJob(ProcessJob pj)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                str = Utils.TryFindResource("ProcessJobStr", "Process Job");
                LogService.Instance.Info($"{str}:{pj.PJName}", ModuleName);

                pj.State = eProcessJobState.SETTINGUP.ToString();
                UpdateProcessJobState(pj);
                var rules = new List<RuleInfo>();

                //添加到规则中
                var dbPj = JobDBService<ProcessJob>.Instance!.AsQueryable().Where(m => m.PJGuid == pj.PJGuid)
                    .Includes(m => m.CJ)
                    .Includes(m => m.Lot).First();
                if (dbPj == null)
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("CannotFindPJInDBStr", "Can not find process job in DB");
                    LogService.Instance.Error($"{str}:{pj.PJGuid},{pj.PJName}", ModuleName);
                    return false;
                }
                if (dbPj!.Lot == null)
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("CannotFindLotInDBStr", "Can not find lot information in DB");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return false;
                }
                var slots = dbPj.Lot!.Slots.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
                if (slots.Count == 0)
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("CannotFindSlotInDBStr", "Can not find slot information in DB");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return false;
                }
                if (!Enum.TryParse<eLoadPort>(dbPj!.CJ!.LoadPort, out eLoadPort loadPort))
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("ConvertLoadPortFailedStr", "Convert LoadPort Failed");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return false;
                }

                slots.ForEach(slot =>
                {
                    rules.Add(new RuleInfo
                    {
                        InSlot = slot.ToString(),
                        OutSlot = slot.ToString(),
                        InLoadPort = loadPort,
                        OutLoadPort = loadPort,
                        //recipe待定
                    });
                });
                pj.State = eProcessJobState.PROCESSING.ToString();
                UpdateProcessJobState(pj);

                str = Utils.TryFindResource("StartRunSequenceStr", "Start to run sequence");
                LogService.Instance.Info($"{str}", ModuleName);


                var users = BaseDBService<UserInfo>.Instance!.AsQueryable().Includes(m => m.RoleInfo).ToList();
                seq.RunSequence(rules);

                str = Utils.TryFindResource("RunSequenceCompletedStr", "Run sequence completed");
                LogService.Instance.Info($"{str}", ModuleName);

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                pj.State = eProcessJobState.COMPLETED.ToString();
                UpdateProcessJobState(pj);
                return true;
            }
            catch (Exception ex)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
                return false;
            }
        }

        private void UpdateProcessJobState(ProcessJob pj)
        {
            if (!JobDBService<ProcessJob>.Instance!.Update(pj))
            {
                var str = Utils.TryFindResource("UpdateProcessJobFailedStr", "Update process job failed");
                LogService.Instance.Warn(str, ModuleName);
            }
            Tuple<Guid, Guid, string> tuple = new Tuple<Guid, Guid, string>(pj.CJGuid!, pj.PJGuid, pj.State);
            WeakReferenceMessenger.Default.Send<Tuple<Guid, Guid, string>, string>(tuple, Commons.TOKEN_UPDATE_MONITOR_PROCESS_JOB);
        }

        private void UpdateControlJobState(ControlJob cj)
        {
            if (!JobDBService<ControlJob>.Instance!.Update(cj))
            {
                var str = Utils.TryFindResource("UpdateControlJobFailedStr", "Update control job failed");
                LogService.Instance.Warn(str, ModuleName);
            }
            Tuple<Guid, string> tuple = new Tuple<Guid, string>(cj.CJGuid!, cj.State);
            WeakReferenceMessenger.Default.Send<Tuple<Guid, string>, string>(tuple, Commons.TOKEN_UPDATE_MONITOR_CONTROL_JOB);
        }


        /// <summary>
        /// RunJobCommand
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void RunJob()
        {

            //测试ACS,采集图像和算法   
            //measure.RunMeasure();

            GlobalData.TowerState.Run = true;
            Commons.IsBusy = true;


            var str = "";
            if (GlobalData.CJList.Count == 0)
            {
                Commons.IsBusy = false;
                GlobalData.JobEvent.Set();
                str = Utils.TryFindResource("CannotFindJobStr", "Start");
                LogService.Instance.Warn($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return;
            }
            str = Utils.TryFindResource("SetJobEventStr", "Set job event");
            LogService.Instance.Info($"{str}", ModuleName);
            GlobalData.JobEvent.Set();


        }

        /// <summary>
        /// 将EAP S2F41输入信息存到ControlJOb中
        /// </summary>
        /// <returns></returns>
        private bool PrepareJobByS2F41()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            CycleInfo cycle = new CycleInfo()
            {
                StartTime = DateTime.Now,
                CycleGuid = Guid.NewGuid(),
                CycleName = "CYCLE_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                CycleTime = 1,
                State = eCommonState.Wait.ToString(),
            };
            var eapSlots = GlobalData.EAPSlotMaps.Where(m => m.Presence && m.Lot == GlobalData.EAPLot)
                .Select(m => m.SlotNumber).ToList();

            LotInfo lot = new LotInfo()
            {
                StartTime = DateTime.Now,
                LotGuid = Guid.NewGuid(),//1aeab44d-5bc0-4a2d-868b-a670cdf9fa25
                LotName = GlobalData.EAPLot,
                State = eCommonState.Wait.ToString(),
                Slots = string.Join(",", eapSlots)

            };
            cycle.LotGuid = lot.LotGuid;
            lot.CycleList = new List<CycleInfo>();
            lot.CycleList.Add(cycle);

            ProcessJob pj = new ProcessJob
            {
                StartTime = DateTime.Now,
                PJGuid = Guid.NewGuid(),//62c428dd-0f8c-493f-aec6-93a35fccd4a5
                PJName = "PJ_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                RecipeName = GlobalData.EAPRecipe,
                Creator = "EAP",
                Lot = lot,
                LotGuid = lot.LotGuid
            };

            ControlJob cj = new ControlJob()
            {
                StartTime = DateTime.Now,
                AutoStart = true,
                CJName = "CJ_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                Creator = "EAP",
                CJGuid = Guid.NewGuid(),
                State = eControlJobState.QUEUED.ToString(),
                LoadPort = "LP" + GlobalData.EAPLoadPortNum.ToString(),
            };
            cj.PJList = new List<ProcessJob>();
            cj.PJList.Add(pj);
            pj.CJGuid = cj.CJGuid;
            str = Utils.TryFindResource("AddJobToCollectionStr", "Add Job To Collection");
            LogService.Instance.Info($"{str}", ModuleName);
            GlobalData.CJList.Add(cj);
            str = Utils.TryFindResource("AddJobToDBStr", "Add Job To DataBase");
            LogService.Instance.Info($"{str}", ModuleName);
            if (!InsertControlJobToDb(cj))
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                return false;
            }
            str = Utils.TryFindResource("AddJobToMonitorStr", "Add Job To Monitor UI");
            LogService.Instance.Info($"{str}", ModuleName);
            WeakReferenceMessenger.Default.Send<ControlJob, string>(cj, Commons.TOKEN_ADD_MONITOR_JOB);


            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;

        }

        /// <summary>
        /// 将输入信息存到ControlJOb中
        /// </summary>
        /// <returns></returns>
        private bool PrepareJob()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            CycleInfo cycle = new CycleInfo()
            {
                StartTime = DateTime.Now,
                CycleGuid = Guid.NewGuid(),
                CycleName = "CYCLE_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                CycleTime = 1,
                State = eCommonState.Wait.ToString(),
            };

            LotInfo lot = new LotInfo()
            {
                StartTime = DateTime.Now,
                LotGuid = Guid.NewGuid(),//1aeab44d-5bc0-4a2d-868b-a670cdf9fa25
                LotName = "LOT_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                State = eCommonState.Wait.ToString(),
                Slots = string.Join(",", LPVM!.SelectedSlots.ToList().Select(m => m.SlotNumber).ToList())

            };
            cycle.LotGuid = lot.LotGuid;
            lot.CycleList = new List<CycleInfo>();
            lot.CycleList.Add(cycle);

            ProcessJob pj = new ProcessJob
            {
                StartTime = DateTime.Now,
                PJGuid = Guid.NewGuid(),//62c428dd-0f8c-493f-aec6-93a35fccd4a5
                PJName = "PJ_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                RecipeName = RecipeVM!.SelectedRecipe!.FullPath!,
                Creator = "LOCAL",
                Lot = lot,
                LotGuid = lot.LotGuid
            };

            ControlJob cj = new ControlJob()
            {
                StartTime = DateTime.Now,
                AutoStart = true,
                CJName = "CJ_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                Creator = GlobalData.CurrentUser!.UserName,
                CJGuid = Guid.NewGuid(),
                State = eControlJobState.QUEUED.ToString(),
                LoadPort = LPVM!.LoadPort.ToString(),
            };
            cj.PJList = new List<ProcessJob>();
            cj.PJList.Add(pj);
            pj.CJGuid = cj.CJGuid;
            str = Utils.TryFindResource("AddJobToCollectionStr", "Add Job To Collection");
            LogService.Instance.Info($"{str}", ModuleName);
            GlobalData.CJList.Add(cj);
            str = Utils.TryFindResource("AddJobToDBStr", "Add Job To DataBase");
            LogService.Instance.Info($"{str}", ModuleName);
            if (!InsertControlJobToDb(cj))
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                return false;
            }
            str = Utils.TryFindResource("AddJobToMonitorStr", "Add Job To Monitor UI");
            LogService.Instance.Info($"{str}", ModuleName);
            WeakReferenceMessenger.Default.Send<ControlJob, string>(cj, Commons.TOKEN_ADD_MONITOR_JOB);


            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;

        }

        /// <summary>
        /// 将ControlJob相关信息存到数据库中
        /// </summary>
        /// <param name="cj">Control Job</param>
        /// <returns></returns>
        private bool InsertControlJobToDb(ControlJob cj)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                JobDBService<ControlJob>.Instance!.Context.Ado.BeginTran();
                if (JobDBService<ControlJob>.Instance!.AsInsertable(cj).ExecuteCommand() == 0)
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                    return false;
                }
                foreach (var pj in cj.PJList!)
                {
                    if (JobDBService<ProcessJob>.Instance!.AsInsertable(pj).ExecuteCommand() == 0)
                    {
                        EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                        str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:ProcessJob", ModuleName);
                        return false;
                    }

                    if (JobDBService<LotInfo>.Instance!.AsInsertable(pj.Lot!).ExecuteCommand() == 0)
                    {
                        EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                        str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:LotInfo", ModuleName);
                        return false;
                    }

                    foreach (var cycle in pj.Lot!.CycleList!)
                    {
                        if (JobDBService<CycleInfo>.Instance!.AsInsertable(cycle!).ExecuteCommand() == 0)
                        {
                            EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                            str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                            LogService.Instance.Error($"{str}:Cycle", ModuleName);
                            return false;
                        }
                    }
                }
                JobDBService<ControlJob>.Instance!.Context.Ado.CommitTran();
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            }
            catch (Exception ex)
            {
                JobDBService<ControlJob>.Instance!.Context.Ado.RollbackTran();
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
            }

            return true;
        }


        /// <summary>
        /// AddJobCommand
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AddJob()
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

                if (RecipeVM!.SelectedRecipe == null || !RecipeVM!.SelectedRecipe!.FullPath!.EndsWith("rcp"))
                {
                    str = Utils.TryFindResource("SelectRecipeStr", "Please select recipe");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    return;
                }
                if (LPVM!.SelectedSlots.Count == 0)
                {
                    str = Utils.TryFindResource("SelectSlotStr", "Please select slot");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    return;
                }

                PrepareJob();
                WeakReferenceMessenger.Default.Send<string, string>("", Commons.TOKEN_CLEAR_SELECT);
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
            }

        }


        /// <summary>
        /// PauseJobCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(PauseCanExecute))]
        private void PauseJob()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            IsPaused = true;
            GlobalData.JobEvent.Reset();
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        /// <summary>
        /// ResumeCommand执行逻辑
        /// </summary>
        /// <returns></returns>     
        [RelayCommand(CanExecute = nameof(ResumeCanExecute))]
        private void ResumeJob()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            IsPaused = false;
            GlobalData.JobEvent.Set();
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        /// <summary>
        /// AbortJobCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AbortJob()
        {
            GlobalData.AbortCurrentJob = true;
            GlobalData.AbortAllJob = true;
        }

        /// <summary>
        /// RecoverCommand执行逻辑，恢复所有的wafer到原位置
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Recover()
        {

        }


        /// <summary>
        /// ResetCommand的执行逻辑，清掉EFEM报警，恢复标志位等
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Reset()
        {
            GlobalData.AbortCurrentJob = false;
            GlobalData.AbortAllJob = false;
        }


        #region sequence


        #endregion

    }


}
