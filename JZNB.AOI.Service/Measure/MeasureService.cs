using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.EAP;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Recipe;
using Microsoft.Extensions.DependencyInjection;
using OpenCvSharp;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using static OpenCvSharp.FileStorage;

namespace JZNB.AOI.Service.Measure
{
    public enum eMeasureFlow
    {

        Init,
        CheckFlowState,
        ThetaAlignment,
        OffsetAlignment,
        DieShift,
        Crack,
        Warpage,
        DieGap,
        Quit

    }
    public class MeasureService : IMeasureService
    {
        public string ModuleName { get; set; } = "Measure";

        IRecipeService? thetaService;
        IRecipeService? offsetService;
        IRecipeService? crackService;
        IRecipeService? dieShiftService;
        IRecipeService? warpageService;
        IRecipeService? dieGapService;
        public MeasureService()
        {
            thetaService = NavService.Services!.GetKeyedService<IRecipeService>("Theta");
            offsetService = NavService.Services!.GetKeyedService<IRecipeService>("Offset");
            crackService = NavService.Services!.GetKeyedService<IRecipeService>("Crack");
            dieShiftService = NavService.Services!.GetKeyedService<IRecipeService>("DieShift");
            warpageService = NavService.Services!.GetKeyedService<IRecipeService>("Warpage");
            dieGapService = NavService.Services!.GetKeyedService<IRecipeService>("DieGap");
        }
        private Queue<eMeasureFlow> measureQueue = new Queue<eMeasureFlow>();

        private void FillMeausreQueue()
        {
            measureQueue.Enqueue(eMeasureFlow.CheckFlowState);
            measureQueue.Enqueue(eMeasureFlow.ThetaAlignment);
            measureQueue.Enqueue(eMeasureFlow.CheckFlowState);
            measureQueue.Enqueue(eMeasureFlow.OffsetAlignment);
            measureQueue.Enqueue(eMeasureFlow.CheckFlowState);
            measureQueue.Enqueue(eMeasureFlow.DieShift);
            measureQueue.Enqueue(eMeasureFlow.CheckFlowState);
            measureQueue.Enqueue(eMeasureFlow.Crack);
            measureQueue.Enqueue(eMeasureFlow.CheckFlowState);
            measureQueue.Enqueue(eMeasureFlow.Warpage);
            measureQueue.Enqueue(eMeasureFlow.CheckFlowState);
            measureQueue.Enqueue(eMeasureFlow.DieGap);

            measureQueue.Enqueue(eMeasureFlow.Quit);

        }

        public bool RunMeasure(MeasureRecipe recipe)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

            CancellationTokenSource recipeCTS = new CancellationTokenSource();

            measureQueue.Enqueue(eMeasureFlow.Init);
            while (true)
            {
                var state = measureQueue.Dequeue();
                if (state == eMeasureFlow.Quit)
                {
                    break;
                }
                switch (state)
                {
                    case eMeasureFlow.Init:
                        FillMeausreQueue();
                        break;

                    case eMeasureFlow.CheckFlowState:
                        if (GlobalData.EmergencyStop || GlobalData.AbortCurrentJob || GlobalData.AbortAllJob)
                        {
                            recipeCTS.Cancel();
                            return false;
                        }
                        GlobalData.JobEvent.WaitOne();
                        break;
                    case eMeasureFlow.ThetaAlignment:
                        if (!thetaService!.Run(recipe, recipeCTS))
                        {
                            return false;
                        }
                        break;
                    case eMeasureFlow.OffsetAlignment:
                        if (!offsetService!.Run(recipe, recipeCTS))
                        {
                            return false;
                        }
                        break;
                    case eMeasureFlow.DieShift:
                        if (!dieShiftService!.Run(recipe, recipeCTS))
                        {
                            return false;
                        }
                        break;
                    case eMeasureFlow.Crack:
                        if (!crackService!.Run(recipe, recipeCTS))
                        {
                            return false;
                        }
                        break;
                    case eMeasureFlow.Warpage:
                        if (!warpageService!.Run(recipe, recipeCTS))
                        {
                            return false;
                        }
                        break;
                    case eMeasureFlow.DieGap:
                        if (!dieGapService!.Run(recipe, recipeCTS))
                        {
                            return false;
                        }
                        break;
                    default:
                        break;
                }
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }
    }
}
