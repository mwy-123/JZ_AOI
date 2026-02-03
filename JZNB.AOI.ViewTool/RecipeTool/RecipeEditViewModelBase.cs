using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using JZNB.AOI.Model.RecipeModel;
using System.Windows.Media;
using JZNB.AOI.Service.Dialog;

namespace JZNB.AOI.ViewTool.RecipeTool
{
    public partial class RecipeEditViewModelBase : CameraViewModelBase
    {
        [ObservableProperty]
        public MeasureRecipe _currentRecipe;
      

        public OpenCVAlgService _openCVAlgService;

        public MotionAxis AxisX;
        public MotionAxis AxisY;
        public MotionAxis AxisZ;
        public MotionAxis AxisR;

        public IDialogService DialogService;
        #region lens

        /// <summary>
        /// 更新镜头列表（从当前选中相机的转塔获取）


        public override string LogSource => "BaseEditView";


        #endregion 


        public string GetResource(string key, string defaultValue ="")
        {
            var str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
            return str;
        }

        public void UnLoadedView()
        {

        }
    }
}
