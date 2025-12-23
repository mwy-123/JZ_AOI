using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using MessageBox = System.Windows.MessageBox;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferThetaAlignmentByMarkEditViewModel : ViewModelBase, IRecipeEditViewModel
    {
        private WaferThetaAlignmentByMark _waferThetaAlignmentByMark;
        private MeasureRecipe _currentRecipe;

        public event Action<MeasureRecipe> SaveRecipeDataEvent;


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
                        SelectLens = turretConfig.CurrentLens ?? Lens.FirstOrDefault();
                    }
                }
            
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"更新镜头列表失败: {ex.Message}", "RecipeMoudel");
            }
        }

        [ObservableProperty]
        private double _visionThreshold = 50;

        [ObservableProperty]
        private LensConfig _selectedLens;

        //光源亮度
        [ObservableProperty]
        private int _brightFieldValue = 0;

        //右mask点拍照位置
        [ObservableProperty]
        private Common.Position _rightPosition;

        //左mask点拍照位置
        [ObservableProperty]
        private Common.Position _letfPosition;

        //左mask点在图片的像素位置
        [ObservableProperty]
        private Common.Position _letfImgPosition;

        //右mask点在图片的像素位置
        [ObservableProperty]
        private Common.Position _rightImgPosition;

        //模板匹配的分数
        [ObservableProperty]
        private double _patternScore;

    

        //校正的角度
        [ObservableProperty]
        private double _angle;

        #region 视觉
        [ObservableProperty]
        private Visibility continuousGrabVisib = Visibility.Visible;
        [ObservableProperty]
        private Visibility stopContinuousVisib = Visibility.Hidden;

        /// <summary>
        /// 执行实时采集开始命令
        /// </summary>
        [RelayCommand]
        private async Task ContinuousGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            try
            {
                continuousGrabVisib = Visibility.Hidden;
                stopContinuousVisib = Visibility.Visible;
                SelectedCamera.Config.CollectMode = CollectMode.FreeRun;

                // 设置自由运行模式
                switch (SelectedCamera)
                {
                    case BopixelCamera bopixelCamera:
                        if (bopixelCamera.ConfigureFreeRunMode())
                        {
                            bopixelCamera.Config.TriggerSource = TriggerSource.LinkTrigger0;
                        }
                        break;
                }

                bool result = await Task.Run(() => SelectedCamera.StartGrabbing());
   
                if (!result)
                {
                    MessageBox.Show("启动采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                SelectedCamera.Config.CollectMode = CollectMode.None;

                LogService.Instance.Error($"实时采集失败: {ex.Message}", "Camera");
            }
        }






        /// <summary>
        /// 停止采集
        /// </summary>
        [RelayCommand]
        private async Task StopGrabAsync()
        {
            if (SelectedCamera == null ) return;

            try
            {
                bool result = await Task.Run(() => SelectedCamera.StopGrabbing());
                continuousGrabVisib = Visibility.Visible;
                stopContinuousVisib = Visibility.Hidden;
                string isstop = result ? "成功" : "失败";
                LogService.Instance.Info($"{SelectedCamera.Config.Name} 停止采集 {isstop}", "Camera");
            }
            finally
            {
               
            }
        }







        #endregion


        private ICameraService _cameraService ;

        private ICamera _selectedCamera;
        public ICamera SelectedCamera
        {
            get => _selectedCamera;
            set
            {
                if(_selectedCamera != null)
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

        private void _selectedCamera_FrameArrived(object? sender, FrameData e)
        {
            ImageSource = e;
        }

        /// <summary>
        /// 镜头列表
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<LensConfig> lens = new();

        /// <summary>
        /// 选中的镜头
        /// </summary>
        private LensConfig? selectLens;
        public LensConfig? SelectLens
        {
            get => selectLens;
            set
            {
                if (SetProperty(ref selectLens, value))
                {
                    Changelens();
                }
            }
        }
        private void Changelens()
        {
            SelectedCamera.MFTurret.MoveDesignateLens(SelectLens.Magnification);
        }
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
            _cameraService = NavService.Services?.GetService<ICameraService>();
            motionService = NavService.Services?.GetService<IMotionService>();

            AxisX = motionService.AxisX;
            AxisY = motionService.AxisY;
            AxisZ = motionService.AxisZ;
            AxisR = motionService.AxisR;
            WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage, string>(this, Commons.TOKEN_DRAW_ROI_COMPLETED, ResloveRoi);
           
        }

        [ObservableProperty]
        private FrameData _imageSource;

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
            LeftMarkROIName = new Guid();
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
            RightMarkROIName = new Guid();
            SendCreateROIMessage(RightMarkROIName);
        }

        Guid LeftMarkROIName;
        Guid RightMarkROIName;

        private void SendCreateROIMessage(Guid guid)
        {
            // Stop grabbing
            _cameraService.StopGrabbingAll();
            if(SelectedCamera == null)
            {
                return;
            }
            ImageSource =  _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());
            if (ImageSource.Data == null)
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
            if(message.Value.RequestId == LeftMarkROIName)
            {
                IsSetLeft = true; 
            }
            else if(message.Value.RequestId == RightMarkROIName)
            {
                IsSetLeft = false;
            }
            else
            {
                //无关的消息
                return;
            }
            if(SelectedCamera == null)
            {
                LogService.Error("SelectedCamera is null", "RecipeModule");
                return;
            }    
            RoiItem roi = message.Value.RoiItem;
            JZMat img = ImageSource.ToJZMat();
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

            Common.Position markStagePos = new Common.Position();
            markStagePos.X = AxisX.GetPosition();
            markStagePos.Y = AxisY.GetPosition();
            markStagePos.Z = AxisZ.GetPosition();

            double imgPosx = 0,imgPosy = 0;
            int res = OpenCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, img, LeftTempelate, out imgPosx, out imgPosy);

            MarkPosition markPosition;
            string tempelateSavePath = "";  
            if (IsSetLeft)
            {
                LeftTempelate = tempelate;
                markPosition = _waferThetaAlignmentByMark.LeftMark;
                tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath,_waferThetaAlignmentByMark.Name, "LeftMark.bmp");
            }
            else
            {
                RightTempelate = tempelate;
                markPosition = _waferThetaAlignmentByMark.RightMark;
                tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferThetaAlignmentByMark.Name, "RightMark.bmp");

            }

            markPosition.CameraKey = SelectedCamera.GetKey();
            markPosition.LensKey = SelectedLens.Name;
            markPosition.VisionThreshold = VisionThreshold;
            markPosition.LightValue = BrightFieldValue;

            markPosition.X = markStagePos.X;
            markPosition.Y = markStagePos.Y;
            markPosition.Z = markStagePos.Z;
            markPosition.Theta = markStagePos.Theta;

            markPosition.Template = tempelate;
            if(markPosition.Template.RawData != IntPtr.Zero)
            {
                markPosition.TemplatePath = tempelateSavePath;
                markPosition.SaveTemplate(tempelateSavePath);
            }
            markPosition.TemplatePos.X = imgPosx;
            markPosition.TemplatePos.Y = imgPosy;
        }

        [RelayCommand]
        public void ThetaAlignment()
        {
            if( 0<Angle && Angle<90)
            {
                //第一象限，顺时针旋转角度
                motionService.AxisR.MoveRelative(Angle);
            }

            else if(Angle < 360 && Angle > 270)
            {
                motionService.AxisR.MoveRelative(-Angle);

                //第四象限，逆时针旋转角度
            }

        }

        //当前图像测试匹配
        [RelayCommand]
        private void TestFindLeftMark()
        {
            if (ImageSource == null)
            {
                return;
            }
            if(ImageSource.Data == null)
            {
                return;
            }
            JZMat img = ImageSource.ToJZMat();
            EveryDieNoMat everyDieNoMat = new EveryDieNoMat();
            double x =0, y=0;
            int res = OpenCVAlgService.FindTemplateOne(_algTool, everyDieNoMat,img, LeftTempelate,out x,out y);
            if (res == 0)
            {
                //画出结果
                Bitmap bitmap = OpenCVAlgService.DrawRectangle(ImageSource, new Position2D(x, y), new JZRect() { width = LeftTempelate.Width,height = LeftTempelate.Height }, Color.Red);
                ImageSource = FrameData.FromBitmap(bitmap);
            }
        }

        [RelayCommand]
        private void TestFindRightMark()
        {
            JZMat img = ImageSource.ToJZMat();
            EveryDieNoMat everyDieNoMat = new EveryDieNoMat();
            double x = 0, y = 0;
            int res = OpenCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, img, RightTempelate, out x, out y);
            if (res == 0)
            {
                //画出结果
                Bitmap bitmap = OpenCVAlgService.DrawRectangle(ImageSource, new Position2D(x, y), new JZRect() { width = RightTempelate.Width, height = RightTempelate.Height }, Color.Red);
                ImageSource = FrameData.FromBitmap(bitmap);
            }
        }

        [RelayCommand]
        private void TestWaferThetaAlignment()
        {
            Position leftStagePos = new Position();
            MarkPosition leftMark = _waferThetaAlignmentByMark.LeftMark;
            MarkPosition rightMark = _waferThetaAlignmentByMark.RightMark;

      /*      leftStagePos.X = _waferThetaAlignmentByMark.LeftMark.X;
            leftStagePos.Y = _waferThetaAlignmentByMark.LeftMark.Y;
            leftStagePos.Z = _waferThetaAlignmentByMark.LeftMark.Z;
            leftStagePos.Theta = _waferThetaAlignmentByMark.LeftMark.Theta;

            Position rightStagePos = new Position();
            rightStagePos.X = _waferThetaAlignmentByMark.RightMark.X;
            rightStagePos.Y = _waferThetaAlignmentByMark.RightMark.Y;
            rightStagePos.Z = _waferThetaAlignmentByMark.RightMark.Z;
            rightStagePos.Theta = _waferThetaAlignmentByMark.RightMark.Theta;*/

            //motionService.GoToPosition(leftStagePos);

            //wait

            //_cameraService
            JZMat leftIamge = new JZMat();
            JZMat rightIamge = new JZMat();
            if(!MoveMarkPositionAndGetImage(leftMark, out leftIamge))
            {
                return;
            }    

            if(!MoveMarkPositionAndGetImage(rightMark, out rightIamge))
            {
                return;
            }

            Position2D leftIamgePos = new Position2D();
            Position2D rightIamgePos = new Position2D();

            if(_algTool == IntPtr.Zero)
            {
                //报错，返回
                return;
            }
            EveryDieNoMat everyDieNoMat = new EveryDieNoMat();
            everyDieNoMat.index = 0;
            if (OpenCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, leftIamge, leftMark.GetTemplate(),leftIamgePos) != 0)
            {
                //模板匹配失败
            }
            everyDieNoMat.index = 1;
            if (OpenCVAlgService.FindTemplateOne(_algTool, everyDieNoMat, rightIamge, rightMark.GetTemplate(), rightIamgePos) != 0)
            {
                //模板匹配失败
            }
            double ascale =_cameraService.GetPixelEquivalentByCameraAndLens(leftMark.CameraKey, leftMark.LensKey);
            Position2D scale = new Position2D(ascale, ascale);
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
            if (_algTool == IntPtr.Zero)
            {
                _algTool = OpenCVAlgService.CreateMeasuerTool();
            }
            LetfPosition = _waferThetaAlignmentByMark.LeftMark;
            RightPosition = _waferThetaAlignmentByMark.RightMark;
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
                OpenCVAlgService.DeleteMeasureAB1(_algTool);
            }
        }

        private bool MoveMarkPositionAndGetImage( MarkPosition markPosition, out JZMat image)
        {
            image = new JZMat();
            bool res = true;
            string cameraName = markPosition.CameraKey;
            string lensName = markPosition.LensKey;
            try
            {
                ICamera camera = _cameraService.GetCamera(cameraName);
                var lensConfigs = _cameraService.GetLensListByCameraKey(markPosition.CameraKey);
                LensConfig lens = lensConfigs.FirstOrDefault(x => x.Name == lensName);
                //camera.MFTurret.MoveDesignateLens(lens.Magnification);
               // var cameraOffset = _cameraService.GetOffsetByCameraAndLens(cameraName, lensName);

                if(!camera.IsConnected)
                {
                    LogService.Error($"camera:{camera.GetKey()} not Connected!", "ICamera");
                    return false;
                }

                Position stagePos = new Position();
                stagePos.X = markPosition.X ;
                stagePos.Y = markPosition.Y ;
                stagePos.Z = markPosition.Z ;
                stagePos.Theta = markPosition.Theta;
                motionService.AxesAbsMove3D(stagePos);
            }

            catch (Exception ex)
            {
                LogService.Error(ex.toString(), "MoveMarkPosition");
                return false;
            }
            image = _cameraService.GetImageByCameraKey(cameraName).ToJZMat();
            return res;
        }
    }

   


}
