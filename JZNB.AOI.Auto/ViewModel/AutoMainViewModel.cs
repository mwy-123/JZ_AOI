using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Sequence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xaml.Behaviors.Media;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Threading.Tasks;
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
        public bool IsPaused { get; set; }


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

        protected override void NotifyCanExecute()
        {
            AddJobCommand.NotifyCanExecuteChanged();
            RunJobCommand.NotifyCanExecuteChanged();
        }

        //Sequence服务对象
        ISequenceService seq;
        public AutoMainViewModel(ISequenceService seq)
        {
            RecipeVM = NavService.Services?.GetRequiredService<RecipeViewModel>()!;
            this.seq = seq;
            StartRunJobQueueTask();
        }

        private void StartRunJobQueueTask()
        {
            Task.Run(() =>
            {
                GlobalData.JobEvent.WaitOne();
                while (!GlobalData.StopJob)
                {
                    if (GlobalData.CJList.TryTake(out ControlJob cj))
                    {
                        Task.Run(() =>
                        {
                            RunControlJob(cj);
                        }).ContinueWith(t =>
                        {
                            //IsBusy = false;
                            GlobalData.JobEvent.Reset();
                            var str = Utils.TryFindResource("ResetJobEventStr", "Set job event");
                            LogService.Instance.Info($"{str}", ModuleName);
                        });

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

                var rules = new List<RuleInfo>();

                //添加到规则中
                LPVM!.SelectedSlots.ForEach(slot =>
                {
                    rules.Add(new RuleInfo
                    {
                        InSlot = slot.SlotNumber.ToString(),
                        OutSlot = slot.SlotNumber.ToString(),
                        InLoadPort = LPVM.LoadPort,
                        OutLoadPort = LPVM.LoadPort,
                        //recipe待定
                    });
                });


                str = Utils.TryFindResource("StartRunSequenceStr", "Start to run sequence");
                LogService.Instance.Info($"{str}", ModuleName);
                seq.RunSequence(rules);

                str = Utils.TryFindResource("RunSequenceCompletedStr", "Run sequence completed");
                LogService.Instance.Info($"{str}", ModuleName);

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
            Commons.IsBusy = true;           
            var str = "";
            if (GlobalData.CJList.Count == 0)
            {
                str = Utils.TryFindResource("CannotFindJobStr", "Start");
                LogService.Instance.Warn($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return;
            }
            str = Utils.TryFindResource("SetJobEventStr", "Set job event");
            LogService.Instance.Info($"{str}", ModuleName);
            GlobalData.JobEvent.Set();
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
                LotGuid = Guid.NewGuid(),
                State = eCommonState.Wait.ToString(),
                Slots = string.Join(",", LPVM!.SelectedSlots.ToList().Select(m => m.SlotNumber).ToList())

            };
            cycle.LotGuid = lot.LotGuid;
            lot.CycleList = new List<CycleInfo>();
            lot.CycleList.Add(cycle);

            ProcessJob pj = new ProcessJob
            {
                StartTime = DateTime.Now,
                PJGuid = Guid.NewGuid(),
                Lot = lot,
                PJName = "PJ_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                RecipeName = RecipeVM!.SelectedRecipe!.FullPath!,
                Creator = "LOCAL",

            };
            lot.PJGuid = pj.PJGuid;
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

            if (!InsertControlJobToDb(cj))
            {
                str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                return false;
            }
            GlobalData.CJList.Add(cj);
            WeakReferenceMessenger.Default.Send("", "MonitorJobs");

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
                    str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                    return false;
                }
                foreach (var pj in cj.PJList!)
                {
                    if (JobDBService<ProcessJob>.Instance!.AsInsertable(pj).ExecuteCommand() == 0)
                    {
                        str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:ProcessJob", ModuleName);
                        return false;
                    }

                    if (JobDBService<LotInfo>.Instance!.AsInsertable(pj.Lot!).ExecuteCommand() == 0)
                    {
                        str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:LotInfo", ModuleName);
                        return false;
                    }

                    foreach (var cycle in pj.Lot!.CycleList!)
                    {
                        if (JobDBService<CycleInfo>.Instance!.AsInsertable(cycle!).ExecuteCommand() == 0)
                        {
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
        public bool IsBusy
        {
            get { return Commons.IsBusy; }
        }


        /// <summary>
        /// AddJobCommand
        /// </summary>
        [RelayCommand(CanExecute =nameof(CanExecute))]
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
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
            }

        }

        [RelayCommand(CanExecute = nameof(IsBusy))]
        private void PauseJob()
        {
            IsPaused = true;
        }

        /// <summary>
        /// 绑定到ResumeCommand
        /// </summary>
        /// <returns></returns>
        private bool CanResume()
        {
            return IsPaused;
        }

        [RelayCommand(CanExecute = nameof(CanResume))]
        private void ResumeJob()
        {

        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AbortJob()
        {

        }
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Recover()
        {

        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Reset()
        {

        }

    }


}
