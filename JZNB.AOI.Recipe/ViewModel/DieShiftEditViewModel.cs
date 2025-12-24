using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Recipe.Model.RecipeModel;
using JZNB.AOI.Service;
using JZNB.AOI.Service.VisionService;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using static JZNB.AOI.Service.Motion.IMotionService;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class DieShiftEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private DieShift _dieShift;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        [ObservableProperty]
        private ICamera _selectedCamera;
        [ObservableProperty]
        private LensConfig _selectedLens;

        [ObservableProperty]
        private FrameData _curImageSource;

        [ObservableProperty]
        private double _visionThreshold;

        [ObservableProperty]
        private int _brightFieldValue;


/*      [ObservableProperty]
        private ObservableCollection<Position> _dieShiftMarks = new ObservableCollection<Position>();
        [ObservableProperty]
        private ObservableCollection<Position> _referenceMarks = new ObservableCollection<Position>();*/

        [ObservableProperty]
        private ObservableCollection<UnitInfo> _referenceUnit = new ObservableCollection<UnitInfo>();

        [ObservableProperty]
        private UnitInfo _selectedReferenceUnit;

        [ObservableProperty]
        private ObservableCollection<MarkPosition> _referenceUnitMarks = new ObservableCollection<MarkPosition>();

        [ObservableProperty]
        private ObservableCollection<DieInfo> _measureDies = new ObservableCollection<DieInfo>();

        [ObservableProperty]
        private DieInfo _selectedMeasureDie;


        // private MotionService _motionService;
        public DieShiftEditViewModel()
        {
            Title = "Die shift edit";
        }


        [RelayCommand]
        private void AddBenchmark()
        {

        }

        [RelayCommand]
        private void MoveBenchmark()
        {

        }

        [RelayCommand]
        private void DeleteBenchmark()
        {
            
        }


        //添加Mark点必须要先创建模板才能添加
        [RelayCommand]
        private void AddDieMark()
        {
            var messageResult = MessageBox.Show("确认mark点前请先创建mark点模板", "Tips:", MessageBoxButton.OKCancel);
            if (messageResult != MessageBoxResult.OK)
            {
                return;
            }
            SendCreateROIMessage(CreateReferenceMarkROIMessage);

        }

        //创建模板
        private void CreatePattern()
        {
            
        }


        [RelayCommand]
        private void MoveDieMark()
        {
            //
        }

        [RelayCommand]
        private void DeleteDieMark()
        {
            
        }

        private const string CreateReferenceMarkROIMessage = "CreateReferenceMarkROI";

        private void SendCreateROIMessage(string roiName)
        {
            // Stop grabbing
            _cameraService.StopGrabbingAll();
            CurImageSource = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());

            if (SelectedCamera.GetKey() != string.Empty)
            {
                CurImageSource = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());
            }

            if (CurImageSource.Data == null)
            {
                return;
            }
            // 创建请求
            var request = new RoiDrawRequest
            {
                RequestId = new Guid(roiName),
                RoiType = RoiType.Rectangle,
                Color = "Red",
            };

            // 发送消息给ImageDisplayView
            WeakReferenceMessenger.Default.Send(new DrawRoiRequestMessage(request), Commons.TOKEN_DRAW_ROI_REQUEST);  // 消息频道
        }
       private const string CreateRefenceMarkROIMessage = "CreateBenchmarkROI";

        private void ResloveRoi(object recipient, RoiDrawCompletedMessage message)
        {
            if (!message.Value.Success)
            {
                return;
            }
            if (message.Value.RequestId.ToString() != CreateReferenceMarkROIMessage)
            {
                return;
            }

            RoiItem roi = message.Value.RoiItem;
            JZMat img = CurImageSource.ToJZMat();
            EveryDieNoMat everyDieNoMat = new EveryDieNoMat();
            JZRect rect = new JZRect();
            ModePara modelpara = new ModePara
            {
                lowthre = 50,
                highthre = 150,
                dis = 100,
                levels = 360,
                dp = 2,
                maxBufferSize = 1000,
            };
            JZMat tempelate=new JZMat();
            OpenCVAlgService.CreateTemplate(_algTool, everyDieNoMat, img, rect, modelpara,  tempelate);

            double imgPosx = 0, imgPosy = 0;
            int res = OpenCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, img, tempelate, out imgPosx, out imgPosy);

            MarkPosition markPosition = new MarkPosition();

            markPosition.CameraKey = SelectedCamera.GetKey();
            markPosition.LensKey = "";
            markPosition.VisionThreshold = VisionThreshold;
            markPosition.LightValue = BrightFieldValue;

            markPosition.X = _axisX.GetPosition();
            markPosition.Y = _axisY.GetPosition();
            markPosition.Z = _axisZ.GetPosition();
            markPosition.Theta = _axisR.GetPosition();

            markPosition.Template = tempelate;
            markPosition.TemplatePos.X = imgPosx;
            markPosition.TemplatePos.Y = imgPosy;
/*            markPosition.Index = DieShiftMarks.Count;
            DieShiftMarks.Add(markPosition);
            SelectedDieShiftMark = markPosition;*/


        }


        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _dieShift = recipeModule as DieShift;
            if (_dieShift == null || recipe == null)
                return;

            if (recipe.DieShift == _dieShift)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("DieShiftViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }

            if (_algTool == IntPtr.Zero)
            {
                _algTool = OpenCVAlgService.CreateMeasuerTool();
            }
            WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage>(this, ResloveRoi);
        }

        public bool RunTeach()
        {
            return true;
        }

        public bool SaveRecipeData()
        {
           
            

            return true;

        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            base.UnLoadedView();
        }
    }
}
