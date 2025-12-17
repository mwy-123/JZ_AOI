using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using Emgu.CV.XFeatures2D;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Recipe.Model.RecipeModel;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using LiveCharts.Wpf;
using Microsoft.Extensions.DependencyInjection;
using SharpVectors.Scripting;
using System.Drawing;
using System.Windows;
using Point = System.Windows.Point;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferMapInfoEditViewModel: RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private WaferMapInfo _waferMapInfo;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        [ObservableProperty]
        private int _mapRow;
        [ObservableProperty]
        private int _mapColumn;

        [ObservableProperty]
        private Position2D _startPosition;

        [ObservableProperty]
        private Position2D _unitSize;

        [ObservableProperty]
        private FrameData _curImageSource;

        [ObservableProperty]
        private ICamera _selectedCamera;

        [ObservableProperty]
        private int _brightFieldValue;

        [ObservableProperty]
        private string _teachButtonContent = "Next";

        [ObservableProperty]
        private string _tipsText;

        [ObservableProperty]
        private Visibility _tipsVisibility = Visibility.Hidden;

        [ObservableProperty]
        private string _tipsHeader;

        [ObservableProperty]
        private int _overlap;

        [ObservableProperty]
        private UnitInfo _selectedUnit;

        
        [ObservableProperty]
        private int _jumpDistance;




        private ICameraService _cameraService;
        private IMotionService _motionService;
        private OpenCVAlgService _openCVAlgService;

        private MarkPosition _template;

        private MotionAxis _axisX;
        private MotionAxis _axisY;
        private MotionAxis _axisZ;
        private MotionAxis _axisR;

        //opencv 视觉工具指针
        private IntPtr _algTool;
        public WaferMapInfoEditViewModel()
        {
            Title = "Wafer Map Info Edit";
            Init();
        }

        [RelayCommand]
        private void GetWaferMap()
        {
       
            if(_template.Template.RawData == IntPtr.Zero)
            {

                var res = MessageBox.Show("请先创建Unit模板","Tips:",MessageBoxButton.OK);
                return;
            }
            //调用拍wafer的方法
        }

        [RelayCommand]
        private void CancelGetWaferMap()
        {
            //取消拍wafer的线程和流程
        }

        [RelayCommand]
        private void ImportWaferMap()
        {

        }
    
        [RelayCommand]
        private void ExportWaferMap()
        {

        }

        [RelayCommand]
        private void SetUnitRoi()
        {
            /*var messageResult = MessageBox.Show("确认偏移量校正mark点前请先创建mark点模板", "Tips:", MessageBoxButton.OKCancel);
            if (messageResult != MessageBoxResult.OK)
            {
                return;
            }*/
            SendCreateROIMessage(CreateUnitROIMessage);
        }

        [RelayCommand]
        private void GetUnitSize()
        {
            var messageResult = MessageBox.Show("按照操作步骤", "Tips:", MessageBoxButton.OKCancel);
            if (messageResult != MessageBoxResult.OK)
            {
                return;
            }
            TipsText = GetResource("FindUnitLeftTopTips");
            TipsHeader = GetResource("GetUnitSizeTips");
            TipsVisibility = Visibility.Visible;

        }

        Position2D _unitleftTop = new Position2D();
        Position2D _unitRightBottom = new Position2D();

        [RelayCommand]
        private void TeachNext()
        {
            if(TeachButtonContent == "Next")
            {
                _unitleftTop.X = _axisX.GetPosition();
                _unitleftTop.Y = _axisY.GetPosition();
                TeachButtonContent = "OK";
            }
            else if(TeachButtonContent == "OK")
            {
                _unitRightBottom.X = _axisX.GetPosition();
                _unitRightBottom.Y = _axisY.GetPosition();
                Position2D unitSize = new Position2D();
                unitSize.X = Math.Abs(_unitRightBottom.X - _unitleftTop.X); 
                unitSize.Y = Math.Abs(_unitRightBottom.Y - _unitleftTop.Y);
                UnitSize = unitSize;
                TeachButtonContent = "Next";
                TipsVisibility = Visibility.Hidden;
            }
           
        }

        [RelayCommand]
        private void TeachCancel()
        {

        }

        private void Init()
        {

        }

        private const string CreateUnitROIMessage = "CreateUnitROI";

        private void SendCreateROIMessage(string roiName)
        {
            // Stop grabbing
            _cameraService.StopGrabbingAll();

            if (SelectedCamera.GetKey() != string.Empty)
            {
                CurImageSource = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());
            }
            else
            {
                LogService.Error("WaferMapInfoEditViewModel SendCreateROIMessage Error: Camera is not selected","RecipeModule");
                return;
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
        private void ResloveRoi(object recipient, RoiDrawCompletedMessage message)
        {
            if (message.Value.RequestId.ToString() == CreateUnitROIMessage)
            {
           
            }
            else
            {
                //无关的消息
                return;
            }
            if (!message.Value.Success)
            {
                return;
            }
            RoiItem roi = message.Value.RoiItem;
            JZMat img = CurImageSource.ToJZMat();
            EveryDieNoMat everyDieNoMat = new EveryDieNoMat();
            JZRect rect = roi.GetRectROI();
            
            ModePara modelpara = new ModePara
            {
                lowthre = 50,
                highthre = 150,
                dis = 100,
                levels = 360,
                dp = 2,
                maxBufferSize = 1000,
            };
            JZMat tempelate = new JZMat();
            OpenCVAlgService.CreateTemplate(_algTool, everyDieNoMat, img, rect, modelpara, out tempelate);

            double imgPosx = 0, imgPosy = 0;
            int res = OpenCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, img, tempelate, out imgPosx, out imgPosy);
            if(res != 0)
            {
                LogService.Error("WaferMapInfoEditViewModel ResloveRoi Error: FindTemplateOne failed", "RecipeModule");
                return;
            }
            MarkPosition markPosition = _template;

            markPosition.CameraKey = SelectedCamera.GetKey();
            markPosition.LensKey = "";
            //markPosition.VisionThreshold = VisionThreshold;
            markPosition.LightValue = BrightFieldValue;

            markPosition.X = _axisX.GetPosition();
            markPosition.Y = _axisY.GetPosition();
            markPosition.Z = _axisZ.GetPosition();
            markPosition.Theta = _axisR.GetPosition();

            markPosition.Template = tempelate;
            markPosition.TemplatePos.X = imgPosx;
            markPosition.TemplatePos.Y = imgPosy;

        }


        [RelayCommand]
        private void MoveToSeletedUnit()
        {
            if(SelectedUnit != null)
            {
                double x = SelectedUnit.StagePosition.X;
                double y = SelectedUnit.StagePosition.Y;
                var pos = new Position();
                pos.X = x;
                pos.Y = y;

                _motionService.GoToPosition(pos);
                //double x = SelectedUnit.X;
                //double y = SelectedUnit.Y;
               // _axisX.SetPosition(x);
            }
        }

        [RelayCommand]
        private void SaveUnitImage()
        {

        }

        [RelayCommand]
        private void LoadUnitImage()
        { 
            var img = new Bitmap(_waferMapInfo.UnitImagePath);
            var frameData =  FrameData.FromBitmap(img);
        
        }
        Position2D _startPos = new Position2D();
        [RelayCommand]
        private void MoveToStartPos()
        {
            var startPos = GetUnitMapStartPos();
            var pos = new Position();
            pos.X = startPos.X;
            pos.Y = startPos.Y;
            _motionService.GoToPosition(pos);
        }

        private Position2D GetUnitMapStartPos()
        {
            Position2D startPos = new Position2D();
            //获取像素当量 um
            double sacle = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), "");
            
            double jump = JumpDistance * sacle /1000;
            //获取选择Unit的坐标
            var stagePos = SelectedUnit.StagePosition;

            startPos.X = stagePos.X - jump;
            startPos.Y = stagePos.Y - jump;
            return startPos;
        }

        Bitmap _unitImage;

        [RelayCommand]
        private void GetUnitMap()
        {
            //获取像素当量 um
            double sacle = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), "");

            //获取相机视野大小 mm
            double cameraWidth = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), "") * sacle/1000;
            double cameraHeight = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), "")* sacle / 1000;

            var jump = JumpDistance * sacle / 1000;

            //获取重复像素
            double repeat = Overlap * sacle / 1000;
            
            //获取waferMapInfo的UnitSize
            var size = _waferMapInfo.UnitSize;

            //获取waferMapInfo的起始位置
            var startPos = GetUnitMapStartPos();

            List<Position3D> positions = new List<Position3D>();
            positions.Add(new Position3D(startPos.X,startPos.Y));

            double nextY = startPos.Y;
            double endY = nextY - repeat;

            while (endY < size.Y)
            {
                double nextX = startPos.X;
                double endX = nextX - repeat;
                while (endX < size.X)
                {
                    
                    nextX = endX + cameraWidth;
                    positions.Add(new Position3D() { X = nextX, Y = nextY });
                }
                nextY = endY + cameraHeight;
            }
            ;

            //测高
            foreach (var position in positions)
            {
                double heightMeasureXOffset = 0;
                double heightMeasureYOffset = 0;
                Position2D position2D = new Position2D(position.X, position.Y);
                position2D.X = position2D.X + heightMeasureXOffset;
                position2D.Y = position2D.Y + heightMeasureYOffset;

                _motionService.GoToPosition(new Position(position2D.X, position2D.Y));

                double zOffset = 0;
                double height = 0;
                position.Z = position.Z + height + zOffset;
            }
            List<JZMat> images = new List<JZMat>();
            //拍照
            foreach (var position in positions)
            {
                _motionService.GoToPosition(new Position(position.X, position.Y, position.Z));
                var frameData = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());
                var jzMat = frameData.ToJZMat();
                images.Add(jzMat);
            }
            //调用算法接口合成大图
            //OpenCVAlgService.MeasureAB1_CalBigImgAndAllRowsCols(_algTool, images);
            

        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferMapInfo = recipeModule as WaferMapInfo;
            if (_waferMapInfo == null || recipe == null)
                return;

            if (recipe.WaferMapInfo == _waferMapInfo)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            if (_waferMapInfo.UnitSize == null)
            {
                _waferMapInfo.UnitSize = new Position2D();
            }

            UnitSize = _waferMapInfo.UnitSize;

            _template = _waferMapInfo.GetMarkByKey("TemplateMark");
            if (_template == null) 
            {
                _template = new MarkPosition();
                _waferMapInfo.AddMark("TemplateMark", _template);

            }
            if(_waferMapInfo.StartPosition == null)
            {
                _waferMapInfo.StartPosition = new Position3D();
            }
            _startPosition = StartPosition;
            MapRow =  _waferMapInfo.MapRow;
            MapColumn = _waferMapInfo.MapColumn;

            _cameraService = NavContainer.NavService.Services?.GetService<ICameraService>();
            _motionService = NavContainer.NavService.Services?.GetService<IMotionService>();
            _axisX = _motionService?.AxisX;
            _axisY = _motionService?.AxisY;
            _axisZ = _motionService?.AxisZ;
            _axisR = _motionService?.AxisR;

            if (_algTool == IntPtr.Zero)
            {
                _algTool = OpenCVAlgService.CreateMeasuerTool();
            }
            WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage>(this, ResloveRoi);


        }

        public bool SaveRecipeData()
        {
            try
            {
                //保存非引用类型数据
                _waferMapInfo.MapRow = MapRow;
                _waferMapInfo.MapColumn = MapColumn;
            }
            catch (Exception ex)
            {
                LogService.Error("WaferMapInfoEditViewModel SaveRecipeData Error:" + ex.ToString());
                return false;
            }
            if(_currentRecipe==null)
            {
                LogService.Error("WaferMapInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }

        public bool RunTeach()
        {
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();
        }

   
    }
}
