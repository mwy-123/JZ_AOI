using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.EAP;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.RecipeService;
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
    public class MeasureService : IMeasureService
    {
        public string ModuleName { get; set; } = "Measure";

        WaferThetaAlignmentByMarkService? thetaService;
        public MeasureService(WaferThetaAlignmentByMarkService service)
        {
            this.thetaService = service;
        }

        public bool RunMeasure(MeasureRecipe recipe)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

            var result = thetaService!.Run(recipe);

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}");
            return result;
        }
    }
}
