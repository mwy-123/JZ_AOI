using Cognex.VisionPro;
using Cognex.VisionPro.PMAlign;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using Emgu.CV.Dnn;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.WindowsFormControls;
using Microsoft.Extensions.DependencyInjection;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;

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

        private string selectedCamera;

        private List<string> Cameras = new List<string>();



        public WaferThetaAlignmentByMarkEditViewModel()
        {
            Title = "Theta Alignment By Mark";
            _cameraService = NavService.Services?.GetService<ICameraService>() as CameraService;
            Cameras = _cameraService.GetCameraKeys();
            camera = _cameraService.GetCamera(selectedCamera);
            camera.FrameArrived += Camera_FrameArrived;
        }
        private void Camera_FrameArrived(object sender, FrameData e)
        {
            BitmapData bit = new BitmapData();

            // Stop grabbing
            camera.StopGrabbing();
        }

        //将stage当前位置设置为waferThetaAlignmentByMark的leftPosition
        [RelayCommand]
        private void SetLeftPosition(object imageView)
        {
            var n = imageView.toString();
            //采集当前图片作为模板，在模板上绘制ROI并且确认



            //保存当前位置作为左mark点位置
            Position letfMark = new Position();


            _waferThetaAlignmentByMark.LeftPosition = letfMark;
            //测试识别，保存当前位置为左mark点图像识别位置
            




        }

        //将stage当前位置设置为waferThetaAlignmentByMark的rightPosition
        [RelayCommand]
        private void SetRightPosition()
        {


        }
        [RelayCommand]
        private void CreatePattern()
        {
            if (null == CogImage) return;
            if (AlignTool.Pattern.TrainRegion == null || !(AlignTool.Pattern.TrainRegion is CogRectangleAffine))
            {
                AlignTool.Pattern.TrainRegion = new CogRectangleAffine();
            }
            CogRectangleAffine rect = AlignTool.Pattern.TrainRegion as CogRectangleAffine;
            (AlignTool.Pattern.TrainRegion as CogRectangleAffine).GraphicDOFEnable = CogRectangleAffineDOFConstants.Position | CogRectangleAffineDOFConstants.Size |
                CogRectangleAffineDOFConstants.Rotation | CogRectangleAffineDOFConstants.Scale;
            if (null == AlignTool.Pattern.TrainImage)//即没有训练过的时候重新添加和适应图像大小
            {
                AlignTool.Pattern.TrainRegion.FitToImage(CogImage, 0.2, 0.2);
            }
           PatternRegion = null;
           PatternRegion = AlignTool.Pattern.TrainRegion;
        }

        [RelayCommand]
        private void CreateMask()
        {
            if (null == AlignTool || CogImage == null) return;
            if (mImageMaskEditor != null)
            {
                mImageMaskEditor.Activate();
                return;
            }
            AlignTool.Pattern.TrainImage = CogImage;
            mImageMaskEditor = new CogPMAlignIMEForm();
            mImageMaskEditor.Apply += mImageMaskEditor_Apply;
            mImageMaskEditor.Closed += mImageMaskEditor_Closed;
            mImageMaskEditor.SetSubjectAndInitialize(AlignTool);
            mImageMaskEditor.Show();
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
        [RelayCommand]
        private void TestRecognize()
        {
            if (null == CogImage || null == PatternRegion) return;
            //Task.Run(()=>
            //{
            if (AlignTool.Pattern.Trained)
            {
                AlignTool.InputImage = AlignTool.Pattern.TrainImage = CogImage;
                CogRectangleAffine rectangleAffine = (CogRectangleAffine)PatternRegion;
                AlignTool.Pattern.Origin.TranslationX = rectangleAffine.CenterX;
                AlignTool.Pattern.Origin.TranslationY = rectangleAffine.CenterY;
                AlignTool.Pattern.Train();
            }
            AlignTool.InputImage = CogImage;
            AlignTool.RunParams.ZoneAngle.Configuration = CogPMAlignZoneConstants.LowHigh;
            AlignTool.Run();
            if (AlignTool.RunStatus.Result == CogToolResultConstants.Error || AlignTool.Results == null || AlignTool.Results.Count < 1)
            {
                MessageBox.Show($"模板匹配失败:{AlignTool.RunStatus.Message}",  "Information", MessageBoxButton.OKCancel);

                return;
            }
            PatternScore = AlignTool.Results[0].Score;
            PatternRecord = AlignTool.CreateLastRunRecord().SubRecords[0];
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
