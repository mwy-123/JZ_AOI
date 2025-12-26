using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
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
using System.Windows.Media;

namespace JZNB.AOI.Recipe.Model
{
    public class RecipeEditViewModelBase : ViewModelBase
    {
        public MeasureRecipe _currentRecipe;

        public IntPtr _algTool = IntPtr.Zero;

        public ICameraService _cameraService;
        public IMotionService _motionService;
        public OpenCVAlgService _openCVAlgService;

        public MotionAxis _axisX;
        public MotionAxis _axisY;
        public MotionAxis _axisZ;
        public MotionAxis _axisR;

        private ICamera _selectedCamera;

        public ICamera SelectedCamera
        {
            get => _selectedCamera;
            set
            {
                if (_selectedCamera != null)
                    _selectedCamera.FrameArrived -= _selectedCamera_FrameArrived;

                if (value == null)
                    return;

                if (SetProperty(ref _selectedCamera, value))
                {
                    UpdateLensList();
                }
                _selectedCamera.FrameArrived += _selectedCamera_FrameArrived;
            }

        }
        private FrameData _curImageSource;
        public FrameData CurImageSource
        {
            get=> _curImageSource;
            set => SetProperty(ref _curImageSource, value);
        }

        private void _selectedCamera_FrameArrived(object? sender, FrameData e)
        {
            CurImageSource = e;
        }

        #region lens

        /// <summary>
        /// 更新镜头列表（从当前选中相机的转塔获取）
        /// </summary>
        private void UpdateLensList()
        {
            try
            {
                Lens.Clear();
                if (SelectedCamera is BopixelCamera bopixelCamera)
                {
                    var turretConfig = bopixelCamera.MFTurret?.TurretConfig;
                    if (turretConfig?.LensList != null)
                    {
                        foreach (var lensConfig in turretConfig.EnabledLensList)
                        {
                            Lens.Add(lensConfig);
                            // 同时更新像素尺寸表格
                            var caliResult = lensConfig.PixelSizeCaliResult;
                        }
                        // 默认选择当前镜头
                        SelectedLens = turretConfig.CurrentLens ?? Lens.FirstOrDefault();
                    }
                }

            }
            catch (Exception ex)
            {
                LogService.Error($"更新镜头列表失败: {ex.Message}", "RecipeMoudel");
            }
        }

        private LensConfig _selectedLens;


        /// <summary>
        /// 镜头列表
        /// </summary>
        private ObservableCollection<LensConfig> _lens = new();

        public ObservableCollection<LensConfig> Lens 
        { 
            get => _lens;
            set => SetProperty(ref _lens,value);
        }


        public LensConfig? SelectedLens
        {
            get => _selectedLens;
            set
            {
                if (SetProperty(ref _selectedLens, value))
                {
                    Changelens();
                }
            }
        }
        private void Changelens()
        {
            //SelectedCamera.MFTurret.MoveDesignateLens(SelectedLens.Magnification);
        }


        #endregion 


        public string GetResource(string key, string defaultValue ="")
        {
            var str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
            return str;
        }

        public void UnLoadedView()
        {
            if(_algTool != IntPtr.Zero)
            {
                OpenCVAlgService.DeleteMeasureAB1(_algTool);
            }
        }
    }
}
