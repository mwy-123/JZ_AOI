using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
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

        private BlockingCollection<ControlJob> CJList = new BlockingCollection<ControlJob>();

        [ObservableProperty]
        private RecipeViewModel? _RecipeVM;

        [ObservableProperty]
        private LoadPortViewModel? _LPVM;
        public AutoMainViewModel()
        {
            RecipeVM = NavService.Services?.GetRequiredService<RecipeViewModel>()!;

           
        }
       
        private bool RunControlJob(ControlJob cj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", "JOB");


            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", "JOB");
            return true;
        }
        [RelayCommand]
        private void RunJob()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", "JOB");

            Task.Run(() =>
            {
                while (!GlobalData.StopJob)
                {
                    if (CJList.TryTake(out ControlJob cj))
                    {
                        RunControlJob(cj);
                    }
                }
            });
        }
        [RelayCommand]
        private void AddJob()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", "JOB");
            if (RecipeVM!.SelectedRecipe == null || !RecipeVM!.SelectedRecipe!.FullPath!.EndsWith("rcp"))
            {
                str = Utils.TryFindResource("SelectRecipeStr", "Please select recipe");
                LogService.Instance.Info($"{str}", "JOB");
                return;
            }
            if (LPVM!.SelectedSlots.Count == 0)
            {
                str = Utils.TryFindResource("SelectSlotStr", "Please select slot");
                LogService.Instance.Info($"{str}", "JOB");
                return;
            }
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
                Cycle = cycle,
            };
            cycle.LotGuid = lot.LotGuid;
            ProcessJob pj = new ProcessJob
            {
                StartTime = DateTime.Now,
                PJGuid = Guid.NewGuid(),
                Lot = lot,
                PJName = "PJ_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                RecipeName = RecipeVM.SelectedRecipe.FullPath,
                Source = "LOCAL",


            };
            lot.PJGuid = pj.PJGuid;
            ControlJob cj = new ControlJob()
            {
                AutoStart = true,
                CJName = "CJ_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                Creator = GlobalData.CurrentUser!.UserName,
                CJGuid = Guid.NewGuid(),
                State = eControlJobState.QUEUED,

            };
            cj.PJList = new List<ProcessJob>();
            cj.PJList.Add(pj);
            pj.CJGuid = cj.CJGuid;
            CJList.Add(cj);

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", "JOB");
        }
    }
}
