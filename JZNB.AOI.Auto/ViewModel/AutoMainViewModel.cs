using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZNB.AOI.Algo;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Job;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.Controls.ViewModels.Warpage;
using JZNB.AOI.Controls.Views.Common;
using JZNB.AOI.Controls.Views.Map;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Alarm;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.EAP;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Measure;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sequence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xaml.Behaviors.Media;
using System;
using System.Collections;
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
using System.Windows.Controls;
using System.Windows.Documents;
using static SkiaSharp.HarfBuzz.SKShaper;

namespace JZNB.AOI.Auto.ViewModel
{
    public partial class AutoMainViewModel : ViewModelBase
    {
        /// <summary>
        /// 当前模块名字，打印log用
        /// </summary>
        public string ModuleName { get; set; } = "Auto";

        /// <summary>
        /// 加载的显示
        /// </summary>
        [ObservableProperty]
        private Visibility loadingVisibility = Visibility.Collapsed;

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
        //private RecipeViewModel? recipeVM;
        private SelectRecipeTreeViewModel? recipeVM;


        /// <summary>
        /// LoadPort的ViewModel
        /// </summary>
        [ObservableProperty]
        private LoadPortViewModel? lPVM;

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
        private bool PauseAbortCanExecute()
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

        ISequenceService? seq;
        IDialogService? dialog;
        BaseEFEMService efem;
        WaferPresenceViewModel? wpVM;
        WarpageViewModel? warpageVM;

        EAPService eap;
        IMotionService motion;
        public AutoMainViewModel(BaseEFEMService efem, ISequenceService seq, IDialogService dialog,
            WaferPresenceViewModel wpvm, EAPService eap, IMotionService motion, WarpageViewModel? warpageVM)
        {
            //RecipeVM = NavService.Services?.GetRequiredService<RecipeViewModel>()!;
            RecipeVM = NavService.Services?.GetRequiredService<SelectRecipeTreeViewModel>()!;
            this.efem = efem;
            this.seq = seq;
            this.dialog = dialog;
            this.wpVM = wpvm;
            this.eap = eap;
            this.motion = motion;
            this.warpageVM = warpageVM;

            this.motion.IOSafetyEvent += Motion_IOSafetyEvent;


            StartRunJobQueueTask();

            WeakReferenceMessenger.Default.Register<string, string>(this, Commons.TOKEN_RUN_JOB_S2F41, (sender, lot) =>
            {
                PrepareJobByS2F41();
                RunJob();
            });
            WeakReferenceMessenger.Default.Register<ControlJob, string>(this, Commons.TOKEN_ADD_JOB_S14F9, (sender, cj) =>
            {
                var str = "";
                if (!InsertControlJobToDb(cj))
                {
                    eap.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                    return;
                }
                str = Utils.TryFindResource("AddJobToMonitorStr", "Add Job To Monitor UI");
                LogService.Instance.Info($"{str}", ModuleName);
                WeakReferenceMessenger.Default.Send<ControlJob, string>(cj, Commons.TOKEN_ADD_MONITOR_JOB);
                foreach (var pj in cj.PJList)
                {
                    pj.CJ = cj;
                }
                GlobalData.CJList.Add(cj);
                GlobalData.JobEvent.Set();
            });
            InitEAPFunc();
            efem.SendGetFoupStateCommand();
            efem.LP1Task.Wait();
            efem.LP2Task.Wait();
            if (GlobalData.IsAllInitOK)
            {
                eap.ReportInitCompletedEvent();
            }

            
        }

        private void Motion_IOSafetyEvent(bool safety)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            if (!safety)
            {
                GlobalData.EmergencyStop = true;
                LogService.Instance.Warn($"GlobalData.EmergencyStop is {GlobalData.EmergencyStop}");
            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        private void InitEAPFunc()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

            EAPEntry.Instance.S1F11_GetSVNameListFunc = eap.S1F11_GetSVNameList;
            EAPEntry.Instance.S1F13_GetSelectedSVItemFunc = eap.S1F13_GetSelectedSVItem;
            EAPEntry.Instance.S1F21_GetDVNameListFunc = eap.S1F21_GetDVNameList;
            EAPEntry.Instance.S1F23_GetCENameListFunc = eap.S1F23_GetCENameList;


            EAPEntry.Instance.S2F13_GetSelectedECItemFunc = eap.S2F13_GetSelectedECItem;
            EAPEntry.Instance.S2F29_GetECNameListFunc = eap.S2F29_GetECNameList;
            EAPEntry.Instance.S2F31_SetDateTimeFunc = eap.S2F31_SetDateTime;
            EAPEntry.Instance.S2F33_DefineReportFunc = eap.S2F33_DefineReport;
            EAPEntry.Instance.S2F35_LinkReportFunc = eap.S2F35_LinkReport;
            EAPEntry.Instance.S2F37_EnableDisableEventFunc = eap.S2F37_EnableDisableEvent;
            EAPEntry.Instance.S2F41_HostCommandSendAction = eap.S2F41_HostCommandSend;
            EAPEntry.Instance.S2F57_GetEnableEventFunc = eap.S2F57_GetEnableEvent;


            EAPEntry.Instance.S3F27_ChangeAccessFunc = eap.S3F27_ChangeAccess;
            EAPEntry.Instance.S3F17_CarrierAction = eap.S3F17_CarrierAction;
            EAPEntry.Instance.S3F27_ChangeAccessFunc = eap.S3F27_ChangeAccess;

            EAPEntry.Instance.S14F9_ControlJobCreateFunc = eap.S14F9_ControlJobCreate;

            EAPEntry.Instance.S16F15_PRJobMultiCreateFunc = eap.S16F15_PRJobMultiCreate;

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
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
                    var str = Utils.TryFindResource("WaitJobEventStr", "Wait Job Event");
                    LogService.Instance.Info($"{str}", ModuleName);
                    GlobalData.JobEvent.WaitOne();
                    if (GlobalData.CJList.TryTake(out ControlJob? cj))
                    {
                        if (cj.State != eControlJobState.QUEUED.ToString())
                        {
                            LogService.Instance.Info($"{cj.CJName}:{cj.State}", ModuleName);
                            continue;
                        }

                        if (cj != null)
                        {
                            cj.State = eControlJobState.SELECTED.ToString();
                            LogService.Instance.Info($"{cj.CJName}:{cj.State}", ModuleName);
                            if (!UpdateControlJobState(cj))
                            {
                                eap.ReportAlarm(AlarmType.ComToDBAlarm);
                                return;
                            }
                            eap.ReportControlJobSelected(cj);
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
                LogService.Instance.Info($"{cj.CJName}:{cj.State}", ModuleName);
                if (!UpdateControlJobState(cj))
                {
                    eap.ReportAlarm(AlarmType.ComToDBAlarm);
                    return false;
                }
                eap.ReportControlJobStart(cj);

                str = Utils.TryFindResource("ControlJobStr", "Control Job");
                LogService.Instance.Info($"{str}:{cj.CJName}", ModuleName);
                var result = true;
                foreach (var pj in cj.PJList!)
                {
                    if (!result)
                    {
                        //当前面的Process Job失败，后续的Process Job全部更新为ABORTED
                        pj.State = eProcessJobState.ABORTED.ToString();
                        LogService.Instance.Error($"{pj.PJName}:{pj.State}", ModuleName);
                        eap.ReportProcessJobAbort(pj);
                    }
                    else
                    {
                        result = RunProcessJob(pj!);
                        if (!result)
                        {
                            pj.State = eProcessJobState.ABORTED.ToString();
                            LogService.Instance.Info($"{pj.PJName}:{pj.State}", ModuleName);
                            eap.ReportProcessJobAbort(pj);
                        }
                        else
                        {
                            pj.State = eProcessJobState.COMPLETED.ToString();
                            LogService.Instance.Info($"{pj.PJName}:{pj.State}", ModuleName);
                            eap.ReportProcessJobComplete(pj);
                        }
                    }

                }

                if (result && !GlobalData.AbortCurrentJob && !GlobalData.AbortAllJob)
                {
                    cj.State = eControlJobState.COMPLETED.ToString();
                    LogService.Instance.Info($"{cj.CJName}:{cj.State}", ModuleName);
                    eap.ReportControlJobCompleted(cj);
                }
                else
                {
                    cj.State = eControlJobState.ABORTED.ToString();
                    LogService.Instance.Info($"{cj.CJName}:{cj.State}", ModuleName);
                    eap.ReportControlJobAborted(cj);
                    if (!eap.IsAlarmHappen)//JOB失败此时如果没有报警，就报警JOBALARM
                    {
                        eap.ReportAlarm(AlarmType.JobAlarm);
                    }
                }


                if (!UpdateControlJobState(cj))
                {
                    eap.ReportAlarm(AlarmType.ComToDBAlarm);
                    return false;
                }

                if (cj.State == eControlJobState.COMPLETED.ToString())
                {
                    eLoadPort loadPort = (eLoadPort)cj.LoadPortNum;
                    if (!efem.CloseLoadPort(loadPort))
                    {
                        eap.ReportAlarm(AlarmType.OpenCloseDoorAlarm);
                        return false;
                    }
                    WeakReferenceMessenger.Default.Send<string, string>("", Commons.TOKEN_UPDATE_LOADPORT_AFTER_CLOSED);
                    if (!Commons.EAPRemote)
                    {
                        if (!efem.Undock(loadPort))
                        {
                            eap.ReportAlarm(AlarmType.DockUndockAlarm);
                            return false;
                        }
                        if (!efem.Unlock(loadPort))
                        {
                            eap.ReportAlarm(AlarmType.LockUnlockAlarm);
                            return false;
                        }

                        eap.ReportReadyToLoad(cj.LoadPortNum);//天车可以取走了
                    }

                }
                GlobalData.AbortCurrentJob = false;
                LogService.Instance.Info($"GlobalData.AbortCurrentJob is {GlobalData.AbortCurrentJob}", ModuleName);
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

                return true;
            }
            catch (Exception ex)
            {
                eap.ReportAlarm(AlarmType.JobAlarm);
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
                return false;
            }
            finally
            {
                GlobalData.CancelCarrier = false;
                LogService.Debug($"GlobalData.CancelCarrier is {GlobalData.CancelCarrier}", ModuleName);
                if (GlobalData.AbortAllJob)
                {
                    LogService.Instance.Debug($"GlobalData.AbortAllJob is {GlobalData.AbortAllJob}");
                    UpdateQueuedJobStateToAbort();
                }

                if (GlobalData.CJList.Count == 0)
                {
                    var str = Utils.TryFindResource("AllJobsCompleteStr", "All jobs completed");
                    LogService.Instance.Info(str, ModuleName);
                    Commons.IsBusy = false;
                    if (cj.State == eControlJobState.COMPLETED.ToString())
                    {
                        eap.ReportControlJobCompleted(cj);
                    }
                    else
                    {
                        eap.ReportControlJobAborted(cj);
                    }

                    if (eap.IsAlarmHappen)
                    {
                        GlobalData.TowerState.Alarm = true;
                        LogService.Instance.Debug($"GlobalData.TowerState.Alarm is {GlobalData.TowerState.Alarm}");
                        eap.ReportAlarm(eap.LatestAlarm, true);
                        LogService.Instance.Debug($"LatestAlarm is {eap.LatestAlarm}");
                    }
                    else
                    {
                        GlobalData.TowerState.Succeed = true;
                        LogService.Instance.Debug($"GlobalData.TowerState.Succeed is {GlobalData.TowerState.Succeed}");
                    }

                    GlobalData.JobEvent.Reset();
                    str = Utils.TryFindResource("ResetJobEventStr", "Set job event");
                    LogService.Instance.Info($"{str}", ModuleName);
                }

            }

        }

        private void UpdateQueuedJobStateToAbort()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            for (int i = 0; i < GlobalData.CJList.Count; i++)
            {
                GlobalData.CJList.TryTake(out ControlJob? job);
                if (job != null && job.State == eControlJobState.QUEUED.ToString())
                {
                    job.State = eControlJobState.ABORTED.ToString();
                    if (!UpdateControlJobState(job))
                    {
                        eap.ReportAlarm(AlarmType.ComToDBAlarm);
                    }
                    foreach (var pj in job.PJList!)
                    {
                        pj.State = eProcessJobState.ABORTED.ToString();
                        if (!UpdateProcessJobState(pj))
                        {
                            eap.ReportAlarm(AlarmType.ComToDBAlarm);
                        }
                    }
                    eap.ReportControlJobAborted(job);

                }
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        /// <summary>
        /// 运行Process Job
        /// </summary>
        /// <param name="pj"></param>
        /// <returns></returns>
        private bool RunProcessJob(ProcessJob pj)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                str = Utils.TryFindResource("ProcessJobStr", "Process Job");
                LogService.Instance.Info($"{str}:{pj.PJName}", ModuleName);


                pj.State = eProcessJobState.SETTINGUP.ToString();
                LogService.Instance.Info($"{pj.PJName}:{pj.State}", ModuleName);
                if (!UpdateProcessJobState(pj))
                {
                    eap.ReportAlarm(AlarmType.ComToDBAlarm);
                    return false;
                }
                eap.ReportProcessJobSettingUp(pj);
                var rules = new List<RuleInfo>();

                //添加到规则中
                var dbPj = JobDBService<ProcessJob>.Instance!.AsQueryable().Where(m => m.PJGuid == pj.PJGuid)
                    .Includes(m => m.CJ)
                    .Includes(m => m.Lot).First();
                if (dbPj == null)
                {
                    eap.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("CannotFindPJInDBStr", "Can not find process job in DB");
                    LogService.Instance.Error($"{str}:{pj.PJGuid},{pj.PJName}", ModuleName);
                    return false;
                }
                if (dbPj!.Lot == null)
                {
                    eap.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("CannotFindLotInDBStr", "Can not find lot information in DB");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return false;
                }
                var slots = dbPj.Lot!.Slots.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
                if (slots.Count == 0)
                {
                    eap.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("CannotFindSlotInDBStr", "Can not find slot information in DB");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return false;
                }
                if (!Enum.TryParse<eLoadPort>(dbPj!.CJ!.LoadPort, out eLoadPort loadPort))
                {
                    eap.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("ConvertLoadPortFailedStr", "Convert LoadPort Failed");
                    LogService.Instance.Error($"{str}", ModuleName);
                    return false;
                }
                str = Utils.TryFindResource("LoadRecipeStr", "Load Recipe");
                LogService.Instance.Info($"{str}-{pj.RecipeName}", ModuleName);
                var recipe = MeasureRecipe.LoadReicipe(pj.RecipeName);


                List<WaferPresence> waferPresences = new List<WaferPresence>();
                slots.ForEach(slot =>
                {
                    rules.Add(new RuleInfo
                    {
                        InSlot = slot.ToString(),
                        OutSlot = slot.ToString(),
                        InLoadPort = loadPort,
                        OutLoadPort = loadPort,
                        Recipe = recipe
                    });
                    waferPresences.Add(new WaferPresence()
                    {
                        InSlot = slot.ToString(),
                        OutSlot = slot.ToString(),
                        InLoadPort = loadPort.ToString(),
                        OutLoadPort = loadPort.ToString(),
                        Position = loadPort.ToString()
                    });
                });
                if (!InsertWaferPresence(waferPresences))
                {
                    eap.ReportAlarm(AlarmType.ComToDBAlarm);
                    return false;
                }
                pj.State = eProcessJobState.PROCESSING.ToString();
                LogService.Instance.Info($"{pj.PJName}:{pj.State}", ModuleName);
                if (!UpdateProcessJobState(pj))
                {
                    eap.ReportAlarm(AlarmType.ComToDBAlarm);
                    return false;
                }
                eap.ReportProcessJobProcessing(pj);

                str = Utils.TryFindResource("StartRunSequenceStr", "Start to run sequence");
                LogService.Instance.Info($"{str}", ModuleName);

                seq!.AlignAngle = recipe.WaferInfo.LoadWaferAngle;
                str = Utils.TryFindResource("AlignAngleIsStr", "Align Angle Is");
                LogService.Instance.Info($"{str}:{seq!.AlignAngle}", ModuleName);

                for (int i = 1; i <= recipe.WaferInfo.CycleCount; i++)
                {
                    str = Utils.TryFindResource("CycleTimeStr", "Cycle Time");
                    LogService.Instance.Info($"{str}:{i}", ModuleName);
                    rules.ForEach(m => m.CycleNumber = i);


                    str = Utils.TryFindResource("UpdateCycleStr", "Update Cycle");
                    LogService.Instance.Info($"{str}", ModuleName);
                    var tuple = new Tuple<int, int>(pj.CJ.LoadPortNum, i);
                    WeakReferenceMessenger.Default.Send<Tuple<int, int>, string>(tuple, Commons.TOKEN_UPDATE_CYCLE);

                    var result = seq!.RunSequence(rules);
                    if (result && !GlobalData.AbortCurrentJob && !GlobalData.AbortAllJob)
                    {
                        str = Utils.TryFindResource("RunSequenceCompletedStr", "Run Sequence Completed");
                        LogService.Instance.Info($"{str}", ModuleName);

                        pj.State = eProcessJobState.COMPLETED.ToString();
                        LogService.Instance.Info($"{pj.PJName}:{pj.State}", ModuleName);
                        eap.ReportProcessJobComplete(pj);
                        if (!UpdateProcessJobState(pj))
                        {
                            eap.ReportAlarm(AlarmType.ComToDBAlarm);
                            return false;
                        }

                    }
                    else
                    {
                        str = Utils.TryFindResource("RunSequenceFailedStr", "Run Sequence Failed");
                        LogService.Instance.Info($"{str}", ModuleName);

                        pj.State = eProcessJobState.ABORTED.ToString();
                        LogService.Instance.Info($"{pj.PJName}:{pj.State}", ModuleName);
                        eap.ReportProcessJobAbort(pj);
                        if (!UpdateProcessJobState(pj))
                        {
                            eap.ReportAlarm(AlarmType.ComToDBAlarm);
                            return false;
                        }
                    }
                }
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

                return true;
            }
            catch (Exception ex)
            {
                eap.ReportAlarm(AlarmType.JobAlarm);
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
                return false;
            }
        }
        private bool InsertWaferPresence(List<WaferPresence> wafers)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (!JobDBService<WaferPresence>.Instance!.Context.DbMaintenance.TruncateTable(nameof(WaferPresence)))
                {
                    str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Error($"{str}:WaferPresence", ModuleName);
                    return false;
                }
                if (JobDBService<WaferPresence>.Instance!.AsInsertable(wafers!).ExecuteCommand() == 0)
                {
                    str = Utils.TryFindResource("InsertWaferPresenceFailedStr", "Insert Wafer Presence Failed");
                    LogService.Error(str, ModuleName);
                    return false;
                }

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
                return false;
            }

        }
        private bool UpdateProcessJobState(ProcessJob pj)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (!JobDBService<ProcessJob>.Instance!.Update(pj))
                {
                    str = Utils.TryFindResource("UpdateProcessJobFailedStr", "Update process job failed");
                    LogService.Instance.Warn(str, ModuleName);
                    return false;
                }
                Tuple<Guid, Guid, string> tuple = new Tuple<Guid, Guid, string>(pj.CJGuid!, pj.PJGuid, pj.State);
                WeakReferenceMessenger.Default.Send<Tuple<Guid, Guid, string>, string>(tuple, Commons.TOKEN_UPDATE_MONITOR_PROCESS_JOB);
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
                return false;
            }

        }

        private bool UpdateControlJobState(ControlJob cj)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (!JobDBService<ControlJob>.Instance!.Update(cj))
                {
                    str = Utils.TryFindResource("UpdateControlJobFailedStr", "Update control job failed");
                    LogService.Instance.Warn(str, ModuleName);
                }
                Tuple<Guid, string> tuple = new Tuple<Guid, string>(cj.CJGuid!, cj.State);
                WeakReferenceMessenger.Default.Send<Tuple<Guid, string>, string>(tuple, Commons.TOKEN_UPDATE_MONITOR_CONTROL_JOB);
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
                return false;
            }

        }


        /// <summary>
        /// RunJobCommand
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void RunJob()
        {
            GlobalData.TowerState.Run = true;
            Commons.IsBusy = true;

            var str = "";
            if (GlobalData.CommonConfig.ACSEnable && GlobalData.StageLoadPosition == null)
            {
                Commons.IsBusy = false;
                GlobalData.JobEvent.Set();
                str = Utils.TryFindResource("CannotFindLoadPositionStr", "Can not Find Load Position");
                LogService.Instance.Warn($"{str}", ModuleName);
                return;
            }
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
            var eapSlots = GlobalData.EAPSlotMaps.Where(m => m.Presence && m.Lot == GlobalData.EAPSelectedLot)
                .Select(m => m.SlotNumber).ToList();

            LotInfo lot = new LotInfo()
            {
                StartTime = DateTime.Now,
                LotGuid = Guid.NewGuid(),//1aeab44d-5bc0-4a2d-868b-a670cdf9fa25
                LotName = GlobalData.EAPSelectedLot,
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
                RecipeName = GlobalData.EAPPPSelectRecipe,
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
                LoadPortNum = GlobalData.EAPOpenedLoadPortNum,
                LoadPort = "LP" + GlobalData.EAPOpenedLoadPortNum.ToString(),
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
                eap.ReportAlarm(AlarmType.JobAlarm);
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
                RecipeName = RecipeVM!.SelectedRecipe!.RecipeFullPath!,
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
                LoadPortNum = (int)LPVM!.LoadPort,
                LoadPort = LPVM!.LoadPort.ToString(),
            };
            cj.PJList = new List<ProcessJob>();
            cj.PJList.Add(pj);
            pj.CJGuid = cj.CJGuid;
            pj.CJ = cj;
            str = Utils.TryFindResource("AddJobToCollectionStr", "Add Job To Collection");
            LogService.Instance.Info($"{str}", ModuleName);
            GlobalData.CJList.Add(cj);
            str = Utils.TryFindResource("AddJobToDBStr", "Add Job To DataBase");
            LogService.Instance.Info($"{str}", ModuleName);
            if (!InsertControlJobToDb(cj))
            {
                eap.ReportAlarm(AlarmType.JobAlarm);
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
                    eap.ReportAlarm(AlarmType.JobAlarm);
                    str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                    return false;
                }
                foreach (var pj in cj.PJList!)
                {
                    if (JobDBService<ProcessJob>.Instance!.AsInsertable(pj).ExecuteCommand() == 0)
                    {
                        eap.ReportAlarm(AlarmType.JobAlarm);
                        str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:ProcessJob", ModuleName);
                        return false;
                    }

                    if (JobDBService<LotInfo>.Instance!.AsInsertable(pj.Lot!).ExecuteCommand() == 0)
                    {
                        eap.ReportAlarm(AlarmType.JobAlarm);
                        str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:LotInfo", ModuleName);
                        return false;
                    }

                    foreach (var cycle in pj.Lot!.CycleList!)
                    {
                        if (JobDBService<CycleInfo>.Instance!.AsInsertable(cycle!).ExecuteCommand() == 0)
                        {
                            eap.ReportAlarm(AlarmType.JobAlarm);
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
                Commons.IsBusy = true;
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

                if (RecipeVM!.SelectedRecipe == null || !RecipeVM!.SelectedRecipe!.RecipeFullPath!.EndsWith("rcp"))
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
                warpageVM!.LoadRecipe(RecipeVM!.SelectedRecipe,"Warpage");
               
                PrepareJob();
                WeakReferenceMessenger.Default.Send<string, string>("", Commons.TOKEN_CLEAR_SELECT);
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
            }
            finally
            {
                Commons.IsBusy = false;
            }

        }


        /// <summary>
        /// PauseJobCommand执行逻辑
        /// </summary>
        [RelayCommand(CanExecute = nameof(PauseAbortCanExecute))]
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
        [RelayCommand(CanExecute = nameof(PauseAbortCanExecute))]
        private void AbortJob()
        {
            dialog!.ShowKeyedDialog<IUserControl>("Abort", false);
        }

        /// <summary>
        /// RecoverCommand执行逻辑，恢复所有的wafer到原位置
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Recover(Window window)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            var result = dialog!.ShowKeyedDialog<IUserControl>("WaferPresence", true);
            if (result.HasValue && result.Value == true)
            {
                var wafers = wpVM!.Wafers;
                if (wafers == null || (wafers != null && wafers.Count == 0))
                {
                    return;
                }
                if (JobDBService<WaferPresence>.Instance!.AsUpdateable(wafers!.ToList()).ExecuteCommand() < 0)
                {
                    str = Utils.TryFindResource("UpdateWaferPresenceFailedStr", "Update Wafer Presence Failed");
                    LogService.Instance.Error(str, ModuleName);
                    return;
                }

                Task.Run(() =>
                {
                    Utils.InvokeOnUIThread(() =>
                    {
                        window.IsEnabled = false;
                        LoadingVisibility = Visibility.Visible;
                    });
                    ClearWafers();

                }).ContinueWith(t =>
                {
                    Utils.InvokeOnUIThread(() =>
                    {
                        window.IsEnabled = true;
                        LoadingVisibility = Visibility.Collapsed;
                    });

                });

            }
        }

        /// <summary>
        /// 清空晶圆
        /// </summary>
        /// <returns></returns>
        private bool ClearWafers()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            try
            {
                if (Commons.IsBusy)
                {
                    str = Utils.TryFindResource("JobIsRunningStr", "Job Is Running,Can not Execute This Operation!");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    return true;
                }
                if (GlobalData.EmergencyStop)
                {
                    str = Utils.TryFindResource("EmergencyHappenedStr", "Emergency Happend,Can not Execute This Operation!");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    return true;
                }
                if (!efem.ClearError())
                {
                    return false;
                }
                if (!efem.TrackState(out bool arm1Present, out bool arm2Present, out bool alignerPresent))
                {
                    return false;
                }
                arm2Present = true;//dxm
                #region CLEAR_WAFER_ARM1
                if (arm1Present)
                {
                    var wp = JobDBService<WaferPresence>.Instance!.AsQueryable().First(s => s.Position == eEFEMDevice.ARM1.ToString());
                    if (wp == null)
                    {

                        str = Utils.TryFindResource("CannotFindWaferPresenceInfoInDBStr", "Can not Find Wafer Presence Information In Database");
                        LogService.Instance.Error($"{str}:ARM1", ModuleName);
                        return false;
                    }
                    eLoadPort loadPort = (eLoadPort)Enum.Parse(typeof(eLoadPort), wp.InLoadPort);
                    if (!efem.OpenLoadPort(loadPort))
                    {
                        return false;
                    }
                    if (!efem.PlaceToLoadPort(eARM.ARM1, loadPort, wp.InSlot))
                    {
                        return false;
                    }
                    wp.Position = loadPort.ToString();
                    if (JobDBService<WaferPresence>.Instance.AsUpdateable(wp).ExecuteCommand() == 0)
                    {
                        return false;
                    }


                }
                #endregion

                #region CLEAR_WAFER_ARM2
                if (arm2Present)
                {
                    var wp = JobDBService<WaferPresence>.Instance!.AsQueryable().First(s => s.Position == eEFEMDevice.ARM2.ToString());
                    if (wp == null)
                    {

                        str = Utils.TryFindResource("CannotFindWaferPresenceInfoInDBStr", "Can not Find Wafer Presence Information In Database");
                        LogService.Instance.Error($"{str}:ARM2", ModuleName);
                        return false;
                    }
                    eLoadPort loadPort = (eLoadPort)Enum.Parse(typeof(eLoadPort), wp.InLoadPort);
                    if (!efem.OpenLoadPort(loadPort))
                    {
                        return false;
                    }
                    if (!efem.PlaceToLoadPort(eARM.ARM1, loadPort, wp.InSlot))
                    {
                        return false;
                    }
                    wp.Position = loadPort.ToString();
                    if (JobDBService<WaferPresence>.Instance.AsUpdateable(wp).ExecuteCommand() == 0)
                    {
                        return false;
                    }


                }
                #endregion

                #region CLEAR_WAFER_ALIGNER
                if (alignerPresent)
                {
                    var wp = JobDBService<WaferPresence>.Instance!.AsQueryable().First(s => s.Position == eEFEMDevice.ALIGNER.ToString());
                    if (wp == null)
                    {

                        str = Utils.TryFindResource("CannotFindWaferPresenceInfoInDBStr", "Can not Find Wafer Presence Information In Database");
                        LogService.Instance.Error($"{str}:ALIGNER", ModuleName);
                        return false;
                    }
                    eLoadPort loadPort = (eLoadPort)Enum.Parse(typeof(eLoadPort), wp.InLoadPort);
                    if (!efem.OpenLoadPort(loadPort))
                    {
                        return false;
                    }
                    if (!efem.PlaceToLoadPort(eARM.ARM1, loadPort, wp.InSlot))
                    {
                        return false;
                    }
                    wp.Position = loadPort.ToString();
                    if (JobDBService<WaferPresence>.Instance.AsUpdateable(wp).ExecuteCommand() == 0)
                    {
                        return false;
                    }


                }
                #endregion

                if (efem.TrackState(out arm1Present, out arm2Present, out alignerPresent))
                {
                    return false;
                }

                if (arm1Present || arm2Present || alignerPresent)
                {
                    return false;
                }


                #region CLEAR_WAFER_STAGE
                //dxm

                #endregion

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex}");
                return false;
            }
        }

        /// <summary>
        /// ResetCommand的执行逻辑，清掉EFEM报警，恢复标志位等
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Reset()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            GlobalData.EmergencyStop = false;
            GlobalData.AbortCurrentJob = false;
            GlobalData.AbortAllJob = false;
            LogService.Instance.Info($"GlobalData.EmergencyStop is {GlobalData.EmergencyStop}", ModuleName);
            LogService.Instance.Info($"GlobalData.AbortCurrentJob is {GlobalData.AbortCurrentJob}", ModuleName);
            LogService.Instance.Info($"GlobalData.AbortAllJob is {GlobalData.AbortAllJob}", ModuleName);
            if (GlobalData.CommonConfig.EFEMEnable)
            {
                efem.SetBuzzer(eBuzzerState.OFF);
            }
            if (GlobalData.CommonConfig.ACSEnable)
            {
                motion.IoControl!.SetFourColorLightBuzzer(false);
            }


            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }


        #region sequence


        #endregion

        #region DieGapData（报表展示用）

        [ObservableProperty]
        private string dieGapReportSummary = "报表：无数据";

        public ObservableCollection<object> DieGapReportRows { get; } = new();

        /// <summary>
        /// 外部（DieGap流程）推送结果到 Auto 界面展示
        /// </summary>
        public void UpdateDieGapReport(IEnumerable<object>? rows, string? summary)
        {
            DieGapReportRows.Clear();
            if (rows != null)
            {
                foreach (var r in rows)
                    DieGapReportRows.Add(r);
            }

            DieGapReportSummary = string.IsNullOrWhiteSpace(summary) ? "报表：无数据" : summary;
        }

        [RelayCommand]
        private void ClearDieGapReport()
        {
            DieGapReportRows.Clear();
            DieGapReportSummary = "报表：无数据";
        }

        #endregion
    }


}
