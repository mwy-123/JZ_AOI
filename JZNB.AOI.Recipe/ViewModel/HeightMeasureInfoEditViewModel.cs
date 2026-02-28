using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using HalconDotNet;
using JZNB.AOI.Algo.Model;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Recipe;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Map;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Map;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Numerics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using static Emgu.Util.Platform;
using MessageBox = System.Windows.MessageBox;
using Path = System.IO.Path;
using Point = System.Windows.Point;
using Rect = System.Windows.Rect;


namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class HeightMeasureInfoEditViewModel : RecipeEditViewModelBase , IRecipeEditViewModel
    {
        private HeightMeasureInfo _heightMeasureInfo;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        #region args
        [ObservableProperty]
        private bool _calibrationEnable = true;
        [ObservableProperty]
        private bool _cancelCalibrationEnable = true;
        [ObservableProperty]
        private UserControl _heightCalibrationView;

        [ObservableProperty]
        private DrawWaferMapInfo _drawWaferMapInfo = new DrawWaferMapInfo();

        private UnitInfo _selectedUnit;
        public UnitInfo SelectedUnit
        {
            get => _selectedUnit;
            set
            {
                if (value == _selectedUnit)
                    return;
                _selectedUnit = value;
                OnPropertyChanged();

            }
        }
        [ObservableProperty]
        private double _confidence;
        
        [ObservableProperty]
        private double _heightValue;

        [ObservableProperty]
        private ObservableCollection<HeightMeasureOffsetInfo> _heightMeasureInfos = new ObservableCollection<HeightMeasureOffsetInfo>();
        private IHeightMeasureSensorService _heightMeasureSensorService;
        public HeightMeasureInfoEditViewModel()
        {
            Title = "Height Measure Info Edit";
            Init();
        }

        #endregion
        public ObservableCollection<HeightMeasureOffsetInfo> HeightMeasureOffsetInfos = new ObservableCollection<HeightMeasureOffsetInfo>();
        private Dictionary<Tuple<string,string>, HeightMeasureOffsetInfo> _offsetInfoDic = new Dictionary<Tuple<string, string>, HeightMeasureOffsetInfo>();
        #region func
        [RelayCommand]
        private void HeightMeasure()
        {
            var res = _heightMeasureSensorService.StartOneAcquisition();
            Confidence = res.effectivePercentage;
            HeightValue = res.measureValue;
        }
        [RelayCommand]
        private void TestHeightOffset()
        {
            string cameraKey = SelectedCamera.GetKey();
            string lensKey = SelectLens.Name;
            var key = new Tuple<string, string>(cameraKey, lensKey);
            if(_offsetInfoDic.ContainsKey(key))
            {
                //以当前的位置测高拍照
                var offsetInfo = _offsetInfoDic[key];
                var cameraPos = MotionService.GetXYZStagePos();
                var heightPos = new Position3D(cameraPos.X - offsetInfo.Offset.X, cameraPos.Y - offsetInfo.Offset.Y, offsetInfo.MeasureHeight);
                MotionService.AxesAbsMove3D(heightPos);
                var res = _heightMeasureSensorService.StartOneAcquisition();
                cameraPos.Z = (offsetInfo.BaseValue - res.measureValue) / 1000 + offsetInfo.MeasureHeight + offsetInfo.Offset.Z;
                MotionService.AxesAbsMove3D(cameraPos);
                CurrentFrameData = CameraService.GetImageByCameraKey(cameraKey);

            }
            else
            {
                //不存在
            }
        }
        [RelayCommand]
        private void StartCalibration()
        {
            string tip1 = "请先切换需要标定测高偏移量的镜头并且移到到一个mark点上直至聚焦高度清晰";
            var teachView = new TeachBase(tip1, TeachButton.NextCancel);
            string cameraKey = "";
            string lensKey = "";
            Position3D cameraPos = new Position3D();
            
            Position3D heightPos = new Position3D();
            double heightBaseValue = 0;

            teachView.OnNextClicked+= () =>
            {
                cameraKey = SelectedCamera.GetKey();
                lensKey = SelectLens.Name;
                cameraPos.X = MotionService.AxisX.GetPosition();
                cameraPos.Y = MotionService.AxisY.GetPosition();
                cameraPos.Z = MotionService.AxisZ.GetPosition();
                //移到到测高位置
                var originOffset = SynthesisService.GetOffsetHeighMeasure(cameraKey, lensKey);
                Position3D movePos = new Position3D();
                movePos.X = cameraPos.X - originOffset.X;
                movePos.Y = cameraPos.Y - originOffset.Y;
                movePos.Z = cameraPos.Z;
                MotionService.AxesAbsMove3D(movePos);
                string tip2 = "请移动轴并且测高，直到得到合理的置信度然后点击确认。";
                var teachView2 = new TeachBase(tip2,TeachButton.OKCancel);
                teachView2.OnOkClicked+= () =>
                {
                    try
                    {
                        var heightRES = _heightMeasureSensorService.StartOneAcquisition();
                        if (heightRES.effectivePercentage == 0)
                        {
                            MessageBox.Show("没有检测到有效数据！");
                        }
                        else
                        {
                            heightPos.X = MotionService.AxisX.GetPosition();
                            heightPos.Y = MotionService.AxisY.GetPosition();
                            heightPos.Z = MotionService.AxisZ.GetPosition();
                            heightBaseValue = heightRES.measureValue;
                            var key = new Tuple<string, string>(cameraKey, lensKey);
                            var v = new HeightMeasureOffsetInfo()
                            {
                                CameraKey = cameraKey,
                                LensKey = lensKey,
                                Offset = new Position3D(cameraPos.X - heightPos.X, cameraPos.Y - heightPos.Y, cameraPos.Z - heightPos.Z),
                                BaseValue = heightBaseValue,
                                MeasureHeight = heightPos.Z
                            };
                            if(!_offsetInfoDic.ContainsKey(key))
                            {
                                _offsetInfoDic.Add(key, v);
                            }
                            else
                            {
                                _offsetInfoDic[key] = v;
                            }
                            HeightMeasureInfos.Add(v);
                            SetListInfo();
                            HeightCalibrationView = null;
                        }
                    }
                    catch (Exception ex)
                    {
                        LogService.Error("HeightMeasureInfoEditViewModel StartCalibration Error:" + ex.ToString());
                        return;
                    }
                };
                teachView2.OnCancelClicked+= () =>
                {
                    HeightCalibrationView = null;
                };
                HeightCalibrationView = teachView2;
            };
            teachView.OnCancelClicked+= () =>
            {
                HeightCalibrationView = null;
            };
            HeightCalibrationView = teachView;
        }

        private void SetListInfo()
        {
            HeightMeasureInfos.Clear();
            foreach (var item in _offsetInfoDic)
            {
                HeightMeasureInfos.Add(item.Value);
            }
        }
        private void SetDicInfo(List<HeightMeasureOffsetInfo> heightMeasureInfos)
        {
            _offsetInfoDic.Clear();
            foreach (var item in heightMeasureInfos)
            {
                var key = new Tuple<string, string>(item.CameraKey, item.LensKey);
                _offsetInfoDic.TryAdd(key,item);
            }
        }
        [RelayCommand]
        private void CancelCalibration()
        {
            HeightCalibrationView = null;
        }

        #endregion

        #region base func
        private void Init()
        { 
        }
        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _heightMeasureInfo = recipeModule as HeightMeasureInfo;
            if (_heightMeasureInfo == null || recipe == null)
                return;

            if (recipe.HeightMeasureInfo == _heightMeasureInfo)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("HeightMeasureInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            _heightMeasureSensorService = NavContainer.NavService.Services.GetService<IHeightMeasureSensorService>();
            DrawWaferMapInfo = _currentRecipe.WaferMapInfo.GetDrawWaferInfo();
            SetDicInfo(_heightMeasureInfo.HeightMeasureOffsetInfos);
            SetListInfo();
        }

        public bool SaveRecipeData()
        {
            try
            {
                //保存非引用类型数据
                _heightMeasureInfo.HeightMeasureOffsetInfos = HeightMeasureInfos.ToList();
            }
            catch (Exception ex)
            {
                LogService.Error("HeightMeasureInfoEditViewModel SaveRecipeData Error:" + ex.ToString());
                return false;
            }
            if(_currentRecipe==null)
            {
                LogService.Error("HeightMeasureInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            SaveRecipeDataEvent?.Invoke(_currentRecipe);


            return true;
        }

        public bool RunTeach()
        {
            //检查wafer map参数
            /*if(_waferMapInfo.UnitSize.X == 0 || _waferMapInfo.UnitSize.Y == 0)
            {
                LogService.Error("WaferMapInfo args error: UnitSize is zero！", "RecipeEditModule");
                return false;
            }
            if (_waferMapInfo.UnitStep.X == 0 || _waferMapInfo.UnitStep.Y == 0)
            {
                LogService.Error("WaferMapInfo args error: UnitStep is zero！", "RecipeEditModule");
                return false;
            }
            if(_waferMapInfo.UnitInfos.Count == 0)
            {
                LogService.Error("WaferMapInfo args error: UnitInfos count is zero！", "RecipeEditModule");
                return false;
            }*/
            return true;
        }

        public bool CancelTeach()
        {
            return true;
        }
        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();
        }
        public void LoadedView(object sender, RoutedEventArgs e)
        {

        }
        #endregion
    }

}
