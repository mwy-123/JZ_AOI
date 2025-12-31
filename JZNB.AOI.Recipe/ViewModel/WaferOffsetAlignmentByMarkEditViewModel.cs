using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Emgu.CV.Dnn;
using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Motion;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Recipe.Model.RecipeModel;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.WindowsFormControls;
using LiveCharts.Wpf;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferOffsetAlignmentByMarkEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private WaferOffsetAlignmentByMark _waferOffsetAlignmentByMark;
        private MeasureRecipe _currentRecipe;

        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        //单位：um 偏移量容差范围
        [ObservableProperty]
        private double _offsetRange;

        [ObservableProperty]
        private MarkPosition _offsetMark = new MarkPosition();

        [ObservableProperty]
        private ObservableCollection<MarkPosition> _checkMarks = new ObservableCollection<MarkPosition>();

        [ObservableProperty]
        private MarkPosition _selectedCheckMark = new MarkPosition();

        [ObservableProperty]
        private double _offsetMarkScore = 0;

        [ObservableProperty]
        private Position2D _offsetMarkImgPos = new Position2D();

        [ObservableProperty]
        private Position2D _offsetValue = new Position2D();

        [ObservableProperty]
        private double _visionThreshold;

        [ObservableProperty]
        private int _brightFieldValue;

        public WaferOffsetAlignmentByMarkEditViewModel()
        {
            Title = "Wafer Offset Alignment By Mark";
            
        }

        private const string CreateOffsetMarkROIMessage = "WaferOffsetAlignmentMarkROI";
        private const string CreateOffsetCheckMarkROIMessage = "WaferOffsetAlignmentCheckMarkROI";

        //将stage当前位置设置为waferThetaAlignmentByMark的leftPosition
        [RelayCommand]
        private void SetOffsetMark()
        {
            var messageResult = MessageBox.Show("确认偏移量校正mark点前请先创建mark点模板", "Tips:", MessageBoxButton.OKCancel);
            if (messageResult != MessageBoxResult.OK)
            {
                return;
            }
            _setOffsetMark = Guid.NewGuid();
            SendCreateROIMessage(_setOffsetMark);
        }
        [RelayCommand]
        private void TestFindOffsetMark()
        {
            if (CurImageSource == null) 
            {
                MessageBox.Show("请先采集图片!","Tips:",MessageBoxButton.OK);
                return;
            }
            var markPosition = _waferOffsetAlignmentByMark.OffsetMark;
            if (markPosition == null)
            {
                MessageBox.Show("请先配置Mark点！", "Tips:", MessageBoxButton.OK);
                return;
            }
            _motionService.AxesAbsMove3D(markPosition);


            var img = _cameraService.GetImageByCameraKey(markPosition.CameraKey);
            var dir = Path.Combine(_currentRecipe.RecipeRunningDirPath,_waferOffsetAlignmentByMark.Name);
            var imgName = $"{markPosition.Name}_{DateTime.Now.ToString("yyyyMMddHHmmss")}.bmp";
           
            img.ToBitmap().Save(Path.Combine(dir, imgName),ImageFormat.Bmp);
            var posRes = new ShapeMatchResult();
            HalconService.TestFindOne(Path.Combine(dir, imgName), markPosition.TemplatePath,out posRes);

            var camera = _cameraService.GetCamera(markPosition.CameraKey);
            var cameraSize = new Position2D(camera.Config.Width,camera.Config.Height);
            var scale = _cameraService.GetPixelEquivalentByCameraAndLens(markPosition.CameraKey, markPosition.LensKey);

            var pos = OpenCVAlgService.GetTemplatePosOfStage(new Position2D(posRes.Column,posRes.Row),new Position2D(markPosition.X,markPosition.Y), (int)cameraSize.X, (int)cameraSize.Y,new Position2D(scale.Y,scale.X));
        }

        [RelayCommand]
        private void TestOffsetAlignment()
        {
            MarkPosition offsetMark = _waferOffsetAlignmentByMark.OffsetMark;
            if (CurImageSource == null)
            {
                MessageBox.Show("请先采集图片!", "Tips:", MessageBoxButton.OK);
                return;
            }
            if (offsetMark == null)
            {
                MessageBox.Show("请先配置Mark点！", "Tips:", MessageBoxButton.OK);
                return;
            }
        
            //移动到目标位置然后采图
            Position positionInfo = new Position();
            positionInfo.X = offsetMark.X;
            positionInfo.Y = offsetMark.Y;
            positionInfo.Z = offsetMark.Z;
            positionInfo.Theta = offsetMark.Theta;
            _motionService.GoToPosition(positionInfo);
            //_cameraService.CaptureImage(SelectedCamera);
            JZMat img = CurImageSource.ToJZMat();
            EveryDieNoMat everyDieNoMat = new EveryDieNoMat();
            double imgPosx = 0, imgPosy = 0;
          
            _offsetMarkImgPos.X = imgPosx;
            _offsetMarkImgPos.Y = imgPosy;


        }

        [RelayCommand]
        private void AddCheckMark()
        {
            var messageResult = MessageBox.Show("设置偏移量检查mark点前请先创建mark点模板", "Tips:", MessageBoxButton.OKCancel);
            if (messageResult != MessageBoxResult.OK)
            {
                return;
            }
            var checkMark = new MarkPosition();
            CheckMarks.Add(checkMark);
            SelectedCheckMark = checkMark;
            SendCreateROIMessage(CreateOffsetCheckMarkROIMessage);
        }
        [RelayCommand]
        private void ResetCheckMark()
        {


        }
        [RelayCommand]
        private void DeleteCheckMark()
        {
            var str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
            var res = MessageBox.Show(str,"Tips:",MessageBoxButton.OKCancel);
            if(res == MessageBoxResult.Cancel)
            {
                return;
            }
            if(CheckMarks.Contains(SelectedCheckMark))
            {
                CheckMarks.Remove(SelectedCheckMark);
            }

        }
        private Guid _setOffsetMark;
        private void SendCreateROIMessage(Guid guid)
        {
            // Stop grabbing
            _cameraService.StopGrabbingAll();
            CurImageSource = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());

            if(SelectedCamera.GetKey() != string.Empty)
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
                RequestId = guid,
                RoiType = RoiType.Rectangle,
                Color = "Red",
            };

            // 发送消息给ImageDisplayView
            WeakReferenceMessenger.Default.Send(new DrawRoiRequestMessage(request), Commons.TOKEN_DRAW_ROI_REQUEST);  // 消息频道
        }

        private bool IsCreateCheckROI = false;
        private void ResloveRoi(object recipient, RoiDrawCompletedMessage message)
        {
            if (!message.Value.Success)
            {
                return;
            }
            if (message.Value.RequestId == _setOffsetMark)
            {
                IsCreateCheckROI = false;
            }
            else if (message.Value.RequestId.ToString() == CreateOffsetCheckMarkROIMessage)
            {
                IsCreateCheckROI = true;
            }
            else
            {
                //无关的消息
                return;
            }
            RoiItem roi = message.Value.RoiItem;
            var rect = roi.GetRectROI().ToRect();


            MarkPosition markPosition =;
            string tempelateSavePath = "";
            string imgPath = "";
            if (IsCreateCheckROI)
            {
                markPosition = _waferOffsetAlignmentByMark.OffsetMark;
                /* markPosition = _waferThetaAlignmentByMark.LeftMark;
                 tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferThetaAlignmentByMark.Name, "LeftMarkModel.shm");
                 imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferThetaAlignmentByMark.Name, "LeftMarkImg.bmp");*/
            }
            else
            {
                markPosition = _waferOffsetAlignmentByMark.OffsetMark;
                tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferOffsetAlignmentByMark.Name, _waferOffsetAlignmentByMark.OffsetMarkSaveName);
                imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferOffsetAlignmentByMark.Name, "OffsetMarkImg.bmp");
            }
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferOffsetAlignmentByMark.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferOffsetAlignmentByMark.Name));
            }
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferOffsetAlignmentByMark.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferOffsetAlignmentByMark.Name));
            }
            CurImageSource.ToBitmap().Save(imgPath, ImageFormat.Bmp);
            HalconService.CreateShapeModel(imgPath, tempelateSavePath, rect);

            markPosition.CameraKey = SelectedCamera.GetKey();
            markPosition.LensKey = SelectedLens.Name;
            markPosition.VisionThreshold = VisionThreshold;
            markPosition.LightValue = BrightFieldValue;

            markPosition.X = _axisX.GetPosition();
            markPosition.Y = _axisY.GetPosition();
            markPosition.Z = _axisZ.GetPosition();
            markPosition.Theta = _axisR.GetPosition();

            markPosition.TemplatePath = tempelateSavePath;
            markPosition.TemplatePos.X = rect.X + rect.Width / 2f;
            markPosition.TemplatePos.Y = rect.Y + rect.Height / 2f;
        }
        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferOffsetAlignmentByMark = recipeModule as WaferOffsetAlignmentByMark;
            if (_waferOffsetAlignmentByMark == null || recipe == null)
            {
                LogService.Error("WaferOffsetAlignmentByMarkEditViewModel LoadRecipeData Error: wafer info dose not match recipe", "RecipeModule");
                return;
            }
            if (recipe.WaferOffsetAlignmentByMark == _waferOffsetAlignmentByMark)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferOffsetAlignmentByMarkEditViewModel LoadRecipeData Error: wafer info dose not match recipe","RecipeModule");
                return;
            }
      
            if(_waferOffsetAlignmentByMark.OffsetMark == null)
            {
                _waferOffsetAlignmentByMark.OffsetMark = new MarkPosition();
            }
      
            OffsetMark = _waferOffsetAlignmentByMark.OffsetMark;
            foreach(var item in _waferOffsetAlignmentByMark.CheckMarks)
            {
                CheckMarks.Add(item);
            }
            OffsetRange = _waferOffsetAlignmentByMark.OffsetRange;

            _cameraService = NavContainer.NavService.Services?.GetService<ICameraService>();
            _motionService = NavContainer.NavService.Services?.GetService<IMotionService>();
            _axisX = _motionService?.AxisX;
            _axisY = _motionService?.AxisY;
            _axisZ = _motionService?.AxisZ;
            _axisR = _motionService?.AxisR;

            if(_algTool == IntPtr.Zero)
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
            if (_currentRecipe == null)
            {
                LogService.Error("WaferInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            _waferOffsetAlignmentByMark.OffsetRange = OffsetRange;
            _waferOffsetAlignmentByMark.CheckMarks = CheckMarks.ToList();
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();

            if (_algTool != IntPtr.Zero)
            {
                var res = OpenCVAlgService.DeleteMeasureAB1(_algTool);
                if(res != 0)
                {
                    LogService.Error($"DeleteMeasureAB1 Error: {res}");
                }
            }
        }
    }

  


}
