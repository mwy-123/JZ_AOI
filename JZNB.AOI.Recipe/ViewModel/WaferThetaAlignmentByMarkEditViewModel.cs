using Cognex.VisionPro;
using Cognex.VisionPro.PMAlign;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using Emgu.CV.Dnn;
using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Camera;
using JZNB.AOI.Controls.Views.Motion;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.WindowsFormControls;
using LiveCharts.Wpf;
using Microsoft.Extensions.DependencyInjection;
using OpenCvSharp;
using SqlSugar;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media;
using MessageBox = System.Windows.MessageBox;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferThetaAlignmentByMarkEditViewModel : ViewModelBase, IRecipeEditViewModel
    {
        private WaferThetaAlignmentByMark _waferThetaAlignmentByMark;
        private MeasureRecipe _currentRecipe;

        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        [ObservableProperty]
        private double _visionThreshold = 50;

        //光源亮度
        [ObservableProperty]
        private int _brightFieldValue = 0;

        //右mask点拍照位置
        [ObservableProperty]
        private Position _rightPosition;

        //左mask点拍照位置
        [ObservableProperty]
        private Position _letfPosition;

        //左mask点在图片的像素位置
        [ObservableProperty]
        private Position _letfImgPosition;

        //右mask点在图片的像素位置
        [ObservableProperty]
        private Position _rightImgPosition;

        //模板匹配的分数
        [ObservableProperty]
        private double _patternScore;

        //校正的角度
        [ObservableProperty]
        private double _angle;

        private CameraService _cameraService ;

        private ICamera camera;

        [ObservableProperty]
        private string selectedCamera;

        [ObservableProperty]
        private ObservableCollection<string> _cameras = new ObservableCollection<string>();


        private OpenCVAlgService _openCVAlgService;
        private IMotionService motionService;
        MotionAxis AxisX;
        MotionAxis AxisY;
        MotionAxis AxisZ;
        MotionAxis AxisR;
        public WaferThetaAlignmentByMarkEditViewModel()
        {
            Title = "Theta Alignment By Mark";
            _openCVAlgService = NavService.Services?.GetService<OpenCVAlgService>();
            _cameraService = NavService.Services?.GetService<ICameraService>() as CameraService;
            motionService = NavService.Services?.GetService<IMotionService>();

            //创建算法工具句柄
            if (_algTool == IntPtr.Zero)
            {
                _algTool = _openCVAlgService.CreateMeasuerTool();
            }

            AxisX = motionService.AxisX;
            AxisY = motionService.AxisY;
            AxisZ = motionService.AxisZ;
            AxisR = motionService.AxisR;

            var cameraKeys = _cameraService.GetCameraKeys();
            foreach (var cameraKey in cameraKeys)
            {
                Cameras.Add(cameraKey);
            }
            camera = _cameraService.GetCamera(selectedCamera);
            camera.FrameArrived += Camera_FrameArrived;

            WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage>(this, ResloveRoi);
        }
        [ObservableProperty]
        private FrameData _imageSource;
        private void Camera_FrameArrived(object sender, FrameData e)
        {
            BitmapData bit = new BitmapData();
            _imageSource = e;
        }

        public JZMat LeftTempelate;
        public JZMat RightTempelate;
        ImageDisplayView _view;
        bool IsSetLeft;

        [RelayCommand]
        private void SetLeftMark()
        {
            IsSetLeft = true;
            var messageResult = MessageBox.Show("确认左mark点前请先创建左mark点模板","Tips:", MessageBoxButton.OKCancel );
            if (messageResult != MessageBoxResult.OK)
            {
                return;
            }
            SendCreateROIMessage(LeftMarkROIName);

        }

        [RelayCommand]
        private void SetRightMark()
        {
            IsSetLeft = false;
            var messageResult = MessageBox.Show("确认右mark点前请先创建右mark点模板", "Tips:", MessageBoxButton.OKCancel);
            if (messageResult != MessageBoxResult.OK)
            {
                return;
            }
            SendCreateROIMessage(RightMarkROIName);
        }

        const string LeftMarkROIName = "WaferThetaAlignmentLeftMarkROIName";
        const string RightMarkROIName = "WaferThetaAlignmentRightMarkROIName";

        private void SendCreateROIMessage(string roiName)
        {
            // Stop grabbing
            camera.StopGrabbing();
            if (ImageSource.Data == null)
            {
                return;
            }
            // 创建请求
            var request = new RoiDrawRequest
            {
                RoiType = RoiType.Rectangle,
                Color = "Red",
                RequestId = Guid.NewGuid()
            };

            // 发送消息给ImageDisplayView
            WeakReferenceMessenger.Default.Send( new DrawRoiRequestMessage(request),Commons.TOKEN_DRAW_ROI_REQUEST);  // 消息频道
        }


        //opencv 视觉工具指针
        private IntPtr _algTool;
        private void ResloveRoi(object recipient, RoiDrawCompletedMessage message)
        {
            if (!message.Value.Success)
            {
                return;
            }
            RoiItem roi = message.Value.RoiItem;

            JZMat img = ImageSource.ToJZMat();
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

            JZMat tempelate = new JZMat();
            _openCVAlgService.CreateTemplate(_algTool, everyDieNoMat, img, rect, modelpara, out tempelate);

            Position markStagePos = new Position();
            markStagePos.X = AxisX.GetPosition();
            markStagePos.Y = AxisY.GetPosition();
            markStagePos.Z = AxisZ.GetPosition();

            double imgPosx = 0,imgPosy = 0;
            int res = _openCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, img, LeftTempelate, out imgPosx, out imgPosy);

            MarkPosition markPosition;

            if (IsSetLeft)
            {
                LeftTempelate = tempelate;
                markPosition = _waferThetaAlignmentByMark.LeftMark;
            }
            else
            {
                RightTempelate = tempelate;
                markPosition = _waferThetaAlignmentByMark.RightMark;
            }

            markPosition.CameraKey = SelectedCamera;
            markPosition.LensKey = "";
            markPosition.VisionThreshold = VisionThreshold;
            markPosition.LightValue = BrightFieldValue;

            markPosition.X = markStagePos.X;
            markPosition.Y = markStagePos.Y;
            markPosition.Z = markStagePos.Z;
            markPosition.Theta = markStagePos.Theta;

            markPosition.Tempelate = tempelate;
            markPosition.TempelatePos.X = imgPosx;
            markPosition.TempelatePos.Y = imgPosy;

  
        }

        [RelayCommand]
        public void ThetaAlignment()
        {
            if( 0<Angle && Angle<90)
            {
                //第一象限，顺时针旋转角度

            }

            else if(Angle < 360 && Angle > 270)
            {
                //第四象限，逆时针旋转角度
            }

        }



        //当前图像测试匹配
        [RelayCommand]
        private void TestFindLeftMark()
        {
            JZMat img = ImageSource.ToJZMat();
            EveryDieNoMat everyDieNoMat = new EveryDieNoMat();
            double x =0, y=0;
            int res =  _openCVAlgService.FindTemplateOne(_algTool, everyDieNoMat,img, LeftTempelate,out x,out y);
            if (res == 0)
            { 
                //画出结果
            }
        }
        [RelayCommand]
        private void TestFindRightMark()
        {
            JZMat img = ImageSource.ToJZMat();
            EveryDieNoMat everyDieNoMat = new EveryDieNoMat();
            double x = 0, y = 0;
            int res = _openCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, img, RightTempelate, out x, out y);
            if (res == 0)
            {
                //画出结果
            }
        }

        [RelayCommand]
        private void TestWaferThetaAlignmentCommand()
        {
            PositionInfo leftStagePos = new PositionInfo();
            MarkPosition leftMark = _waferThetaAlignmentByMark.LeftMark;
            MarkPosition rightMark = _waferThetaAlignmentByMark.RightMark;

            leftStagePos.X = _waferThetaAlignmentByMark.LeftMark.X;
            leftStagePos.Y = _waferThetaAlignmentByMark.LeftMark.Y;
            leftStagePos.Z = _waferThetaAlignmentByMark.LeftMark.Z;
            leftStagePos.R = _waferThetaAlignmentByMark.LeftMark.Theta;

            PositionInfo rightStagePos = new PositionInfo();
            rightStagePos.X = _waferThetaAlignmentByMark.RightMark.X;
            rightStagePos.Y = _waferThetaAlignmentByMark.RightMark.Y;
            rightStagePos.Z = _waferThetaAlignmentByMark.RightMark.Z;
            rightStagePos.R = _waferThetaAlignmentByMark.RightMark.Theta;

            motionService.GoToPosition(leftStagePos);
            //wait

            //_cameraService
            JZMat leftIamge = new JZMat();
            JZMat rightIamge = new JZMat();

            Position2D leftIamgePos = new Position2D();
            Position2D rightIamgePos = new Position2D();

            if(_algTool == IntPtr.Zero)
            {
                //报错，返回
                return;
            }
            EveryDieNoMat everyDieNoMat = new EveryDieNoMat();
            everyDieNoMat.index = 0;
            if (_openCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, leftIamge, leftMark.Tempelate,leftIamgePos) != 0)
            {
                //模板匹配失败
            }
            everyDieNoMat.index = 1;
            if (_openCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, rightIamge, rightMark.Tempelate, rightIamgePos) != 0)
            {
                //模板匹配失败
            }
            Position2D scale = new Position2D();
            var leftMarkStage = OpenCVAlgService.GetTemplatePosOfStage(leftIamgePos, leftMark, leftIamge.Width, leftIamge.Height, scale);
            var rightMarkStage = OpenCVAlgService.GetTemplatePosOfStage(rightIamgePos, rightMark, rightIamge.Width, rightIamge.Height, scale);
            // leftMarkStage = _openCVAlgService.GetTemplatePosOfStage(rightIamgePos,);
            Angle = OpenCVAlgService.CalculateAngleRadians2PI(leftMarkStage, rightMarkStage);
        }




        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferThetaAlignmentByMark = recipeModule as WaferThetaAlignmentByMark;
            if (_waferThetaAlignmentByMark == null || recipe == null)
                return;

            if (recipe.WaferThetaAlignmentByMark == _waferThetaAlignmentByMark)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            LetfPosition = _waferThetaAlignmentByMark.LeftMark;
            RightPosition = _waferThetaAlignmentByMark.LeftMark;
          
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
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();
            //销毁算法对象
            if(_algTool != IntPtr.Zero)
            {
                _openCVAlgService.DeleteMeasureAB1(_algTool);
            }
        }
    }

    public class WaferThetaAlignmentService 
    { 
        public static bool AlignWaferByMark(WaferThetaAlignmentByMark waferThetaAlignmentByMark,out double theta)
        {
            //TODO: Theta Alignment
            theta = 0;
         


            return true;
        }

        public static bool AlignWaferByStreet(WaferThetaAlignmentByMark waferThetaAlignmentByMark, out double theta)
        {
            theta = 0;

            return true;
        }

        public static bool SaveAlignTool(string path, CogPMAlignTool alignTool)
        {
            if (alignTool == null)
            {
                return true;
            }
            try
            {
                XmlSerializationHelper.SerializeToXml(alignTool, path);
            }
            catch (Exception ex)
            {
                Logging.LogService.Instance.Error(ex.Message);
                return false;
            }

            return true;
        }

        public static CogPMAlignTool GetAlignTool(string path)
        {
            try
            {
                CogPMAlignTool tool = XmlSerializationHelper.DeserializeFromXml<CogPMAlignTool>(path);
                return tool;
            }
            catch (Exception ex)
            {
                Logging.LogService.Instance.Error(ex.Message);
                return null;
            }

        }

    }


}
