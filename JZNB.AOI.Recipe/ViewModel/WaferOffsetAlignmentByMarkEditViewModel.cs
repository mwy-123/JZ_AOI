using Cognex.VisionPro.PMAlign;
using Cognex.VisionPro;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV.Dnn;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Model;
using JZNB.AOI.Recipe.Model;
using JZNB.AOI.WindowsFormControls;


using System.Windows;
using JZNB.AOI.Recipe.Model.RecipeModel;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferOffsetAlignmentByMarkEditViewModel : ViewModelBase, IRecipeEditViewModel
    {
        private WaferOffsetAlignmentByMark _waferOffsetAlignmentByMark;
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




        //右mask点在图片的像素位置
        [ObservableProperty]
        private Position _rightImgPosition;

        //模板匹配的分数
        [ObservableProperty]
        private double _patternScore;

        //校正的角度
        [ObservableProperty]
        private double _angle;

        public WaferOffsetAlignmentByMarkEditViewModel()
        {
            Title = "Wafer Offset Alignment By Mark";
        }

        //将stage当前位置设置为waferThetaAlignmentByMark的leftPosition
        [RelayCommand]
        private void SetLeftPosition()
        {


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
            PatternRegion = new CogRectangle()
            {
                GraphicDOFEnable = CogRectangleDOFConstants.Position | CogRectangleDOFConstants.Size |
                 CogRectangleDOFConstants.Scale,
                Interactive = true,
                X = CogImage.Width / 2 - CogImage.Width / 8,
                Y = CogImage.Height / 2 - CogImage.Height / 8,
                Width = CogImage.Width / 4,
                Height = CogImage.Height / 4,
            };

            if (null == AlignTool.Pattern.TrainImage)
            {
                PatternRegion.FitToImage(CogImage, 0.2, 0.2);
            }
        }


        [RelayCommand]
        private void TestRecognize()
        {
            if (null == CogImage || null == PatternRegion)
            {
                MessageBox.Show($"请先采集图像并选择区域！", "Confirm", MessageBoxButton.OK);
                return;
            }
            if (!TestRecognizeA())
            {
                Application.Current.Dispatcher.Invoke(new Action(() =>
                {
                    MessageBox.Show($"ERROR！", "Confirm", MessageBoxButton.OK);

                }));
            }
        }
        bool UseCognexMatch;
        public bool TestRecognizeA()
        {
            if (UseCognexMatch)
            {
                AlignTool.Pattern.TrainImage = CogImage;
                var rect = (CogRectangle)PatternRegion;
                AlignTool.Pattern.TrainRegion = rect;
                AlignTool.Pattern.Origin.TranslationX = rect.CenterX;
                AlignTool.Pattern.Origin.TranslationY = rect.CenterY;
                AlignTool.Pattern.Train();
                AlignTool.InputImage = CogImage;
                AlignTool.Run();
                if (AlignTool.RunStatus.Result == CogToolResultConstants.Error || AlignTool.Results == null || AlignTool.Results.Count < 1)
                {
                    //报错
                    
                    return false;
                }
                PatternScore = AlignTool.Results[0].Score;
                PatternRecord = AlignTool.CreateLastRunRecord().SubRecords[0];
                return true;
            }
           /* else if (useTemplateMatch)
            {
                var rect = (CogRectangle)PatternRegion;
                var oldMarkImg = CogImage.Cut(rect);
                JZMat oldMarkMat = oldMarkImg.CogImageToMat();
                JZMat curMarkFovMat = CogImage.CogImageToMat();
                //使用视野图去和小图匹配，得到mark真实位置
                var callRes = InspectAlgCV.MatchTemplate(curMarkFovMat, oldMarkMat, out Point2I templateInFov, out double strength);
                oldMarkMat.ClearJZMat();
                curMarkFovMat.ClearJZMat();
                (oldMarkImg as IDisposable)?.Dispose();


                //显示匹配图
                PatternRegion = new CogRectangle()
                {
                    GraphicDOFEnable = CogRectangleDOFConstants.Scale,
                    Interactive = true,
                    X = templateInFov.X,
                    Y = templateInFov.Y,
                    Width = (int)rect.Width,
                    Height = (int)rect.Height,
                    Color = CogColorConstants.Green,
                };
                PatternScore = strength;

                if (callRes != 0)
                {
                    StatuResult.Message = JobAlarm.ExeRegi4;
                    StatuResult.Status = StatusType.Fail;
                    return false;
                }
                if (strength > LimitStrength)
                {
                    StatuResult.Message = JobAlarm.ExeRegi5;
                    StatuResult.Status = StatusType.Fail;
                    return false;
                }
                return true;
            }*/

            //StatuResult.Message = JobAlarm.ExeRegi6;
            //StatuResult.Status = StatusType.Fail;
            return false;
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferOffsetAlignmentByMark = recipeModule as WaferOffsetAlignmentByMark;
            if (_waferOffsetAlignmentByMark == null || recipe == null)
                return;

            if (recipe.WaferOffsetAlignmentByMark == _waferOffsetAlignmentByMark)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferOffsetAlignmentByMarkEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            //LetfPosition = _waferThetaAlignmentByMark.LeftPosition;
           // RightPosition = _waferThetaAlignmentByMark.RightPosition;
           // AlignTool = WaferThetaAlignmentService.GetAlignTool(_waferThetaAlignmentByMark.TemplateFullPath);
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

  


}
