using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.Model.RecipeModel.Crack.VMConfig;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using ScottPlot;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Crack.Interface
{
    /// <summary>
    /// 子ViewModel访问父级共享资源的上下文接口
    /// 避免子ViewModel直接依赖父类具体实现
    /// </summary>
    public interface ICrackContext
    {
        #region 配方相关
        MeasureRecipe CurrentRecipe { get; }
        CrackInfo CrackInfo { get; set; }
        #endregion

        #region 服务
        IMotionService MotionService { get;}
        ICameraService CameraService { get; }
        IImageDisplayInterface ImageDisplayService { get; }
        IHeightMeasureSensorService? SensorService { get; }
        #endregion

        #region 硬件
        ICamera SelectedCamera { get; }
        LensConfig SelectLens { get; }
        #endregion

        #region 显示
        FrameData CurrentFrameData { get; set; }
        ROILayer ROILayers { get; }

        HWindow HWindowHandle { get; }
        #endregion


    }
}
