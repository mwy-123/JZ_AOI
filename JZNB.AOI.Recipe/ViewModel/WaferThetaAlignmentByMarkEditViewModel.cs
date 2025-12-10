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

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferThetaAlignmentByMarkEditViewModel : ViewModelBase, IRecipeEditViewModel
    {
        private WaferThetaAlignmentByMark _waferThetaAlignmentByMark;
        private MeasureRecipe _currentRecipe;

        public event Action<MeasureRecipe> SaveRecipeDataEvent;


        public CogPMAlignTool AlignTool { get; set;}

        public ICogImage CogImage { get; set;}

        public ICogRegion PatternRegion { get; set;}
        public ICogRecord PatternRecord {get; set;}
        private CogPMAlignIMEForm mImageMaskEditor;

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
        //将stage当前位置设置为waferThetaAlignmentByMark的leftPosition
        [RelayCommand]
        private void SetLeftPosition(object imageView)
        {
            IsSetLeft = true;
          /*  if (!(imageView is ImageDisplayView))
            {
                return;

            }

            _view = imageView as ImageDisplayView;
            RoiDrawRequest request = new RoiDrawRequest();
            request.RoiType = RoiType.Rectangle;
            request.Color = "Red";
            _view.OnToCreateEvent(request);*/


            //采集当前图片作为模板，在模板上绘制ROI并且确认
            CreatePattern();
            //保存当前位置作为左mark点位置
          
            //测试识别，保存当前位置为左mark点图像识别位置
            


        }

        //将stage当前位置设置为waferThetaAlignmentByMark的rightPosition
        [RelayCommand]
        private void SetRightPosition(object imageView)
        {
            IsSetLeft = false;


        }
        [RelayCommand]
        private void CreatePattern()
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

            //Logging.LogService.Instance.Info($"发送ROI绘制请求: {roiType}, RequestId: {request.RequestId}", LogSource);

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

            if(_algTool == IntPtr.Zero)
            {
                _algTool = _openCVAlgService.CreateMeasuerTool();
            }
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

            Position letfMark = new Position();
            letfMark.X = AxisX.GetPosition();
            letfMark.Y = AxisY.GetPosition();
            letfMark.Z = AxisZ.GetPosition();

            double x = 0,y = 0;
            int res = _openCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, img, LeftTempelate, out x, out y);

            if (IsSetLeft)
            {
                LeftTempelate = tempelate;
                _waferThetaAlignmentByMark.LeftPosition = letfMark;

            }
            else
            {
                RightTempelate = tempelate;
            }
        }
        private Position2D _leftImagePos = new Position2D();
        private void SetLeft(JZMat tempelate)
        {
            //记录拍照位置
          
          
            //模板匹配，得到结果
            
            
            //记录左mark点模板匹配位置
            _waferThetaAlignmentByMark.LeftImgPos = _leftImagePos;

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




        private void mImageMaskEditor_Closed(object sender, EventArgs e)
        {
            mImageMaskEditor.Apply -= mImageMaskEditor_Apply;
            mImageMaskEditor.Closed -= mImageMaskEditor_Closed;
            mImageMaskEditor.SetSubjectAndInitialize(null);
            mImageMaskEditor.Dispose();
            mImageMaskEditor = null;
        }

        private void mImageMaskEditor_Apply(object sender, EventArgs e)
        {
            CogImage8Grey maskImage = mImageMaskEditor.imeControl.MaskImage;
            mImageMaskEditor.imeControl.GetXYOffsets(out int x, out int y);
            CogPMAlignPattern Pattern = AlignTool.Pattern;
            if (Pattern != null)
            {
                Pattern.TrainImageMask = maskImage;
                Pattern.TrainImageMaskOffsetX = x;
                Pattern.TrainImageMaskOffsetY = y;
            }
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
            LetfPosition = _waferThetaAlignmentByMark.LeftPosition;
            RightPosition = _waferThetaAlignmentByMark.RightPosition;
            AlignTool = WaferThetaAlignmentService.GetAlignTool(_waferThetaAlignmentByMark.TemplateFullPath);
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
        }
    }

    public class WaferThetaAlignmentService 
    { 
        public static bool AlignWaferByMark(WaferThetaAlignmentByMark waferThetaAlignmentByMark,out double theta)
        {
            //TODO: Theta Alignment
            theta = 0;
            CogPMAlignTool tool = GetAlignTool(waferThetaAlignmentByMark.TemplateFullPath);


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
