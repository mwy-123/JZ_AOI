using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using JZNB.AOI.Algo.Model;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using JZNB.AOI.Model.RecipeModel;
using System.Windows;
using MessageBox = System.Windows.MessageBox;
using Point = System.Windows.Point;
using Path = System.IO.Path;
using Rect = System.Windows.Rect;
using JZNB.AOI.ViewTool.RecipeTool;


namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferMapInfoEditViewModel : RecipeEditViewModelBase , IRecipeEditViewModel
    {
        private WaferMapInfo _waferMapInfo;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;
        
        #region wafer
        [ObservableProperty]
        private int _mapRow;
        [ObservableProperty]
        private int _mapColumn;

        [ObservableProperty]
        private Position2D _unitSize;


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
        private int _waferJumpDistance = 0;

        [ObservableProperty]
        private int _waferOverlap = 0;

        [ObservableProperty]
        private double _findUnitMinSorce = 0.3;
        [ObservableProperty]
        private int _findUnitCount;

        [ObservableProperty]
        private ObservableCollection<UnitInfo> _unitInfos = new ObservableCollection<UnitInfo>();

        #endregion

        #region waferMap

        [ObservableProperty]
        private int _unitOverlap = 0;

        [ObservableProperty]
        private int _unitJumpDistance = 0;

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

        private ICameraService _cameraService;
        private IMotionService _motionService;


        private MarkPosition _template;

        private MotionAxis _axisX;
        private MotionAxis _axisY;
        private MotionAxis _axisZ;
        private MotionAxis _axisR;

        public WaferMapInfoEditViewModel()
        {
            Title = "Wafer Map Info Edit";
            Init();
        }

        [RelayCommand]
        private void LoadWaferMapImage()
        {
            string iamgePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name, _waferMapInfo.WaferImageSaveName);
            string dir = System.IO.Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            if (File.Exists(iamgePath))
            {
                Bitmap image = new Bitmap(iamgePath);
                _cameraService.StopGrabbingAll();
                CurrentFrameData = FrameData.FromBitmap(image);
            }
        }
        private string newDirPath;
        [RelayCommand]
        private void GetWaferMap()
        {
            /*if(_template.Template.RawData == IntPtr.Zero)
            {

                var res = MessageBox.Show("请先创建Unit模板","Tips:",MessageBoxButton.OK);
                return;
            }*/
            //调用拍wafer的方法
            if (MessageBox.Show("是否以当前相机镜头光源配置拍wafer全图？", "Tips:", MessageBoxButton.OKCancel) == MessageBoxResult.Cancel)
            {
                return;
            }
            _waferMapInfo.CameraKey = SelectedCamera.GetKey();
            _waferMapInfo.LensKey = SelectLens.Name;
            _isCancel = false;
            _canMove = false;
            Task.Run((Action)(() => {
                string dirPath = _currentRecipe.RecipeRunningDirPath;
                if (!System.IO.Directory.Exists(dirPath))
                {
                    System.IO.Directory.CreateDirectory(dirPath);
                }
                newDirPath = Path.Combine(dirPath, _waferMapInfo.Name, "WaferMapSites_" + DateTime.Now.ToString("yyyyMMddHHmmss"));
                if (!System.IO.Directory.Exists(newDirPath))
                {
                    System.IO.Directory.CreateDirectory(newDirPath);
                }
                string dataFileName = "PuzzlePoints.txt";
                var poss = new List<Position2D>();
         
                try
                {
                    // scaleX = SelectedCamera.MFTurret.TurretConfig.CurrentLens.PixelSizeCaliResult.PixelSizeX;
                    // scaleY = SelectedCamera.MFTurret.TurretConfig.CurrentLens.PixelSizeCaliResult.PixelSizeY;

                    var scale = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), SelectLens.Name);

                    var cameraScale = new Position2D(scale.Y, scale.X);
                    var cameraSize = new Position2D(SelectedCamera.Config.Width, SelectedCamera.Config.Height);

                    double waferR = _currentRecipe.WaferInfo.WaferRadius;
    
                    var waferCenter = new Position2D(GlobalData.RotationCenterCaliResult.CenterX, GlobalData.RotationCenterCaliResult.CenterY);
                    waferCenter = MeasureRecipe.WaferCenter;
                    if (waferCenter == null)
                    {
                        return;
                    }
                    string whiteCamera = _cameraService.GetAllCameras().Where(x => x.Config.CameraType == CameraType.WhiteLightCamera).FirstOrDefault().Config.Name;
                    string lensKey = _cameraService.GetCamera(whiteCamera).MFTurret.TurretConfig.LensList.Where(x => x.Magnification == Magnification.Lens_2X).FirstOrDefault().Name;
                    //获取当前相机镜头与标定中心镜头偏移量
                    var waferCenterOffset = SynthesisService.GetOffsetByKey(SelectedCamera.GetKey(), SelectLens.Name, whiteCamera, lensKey);
                    var newWaferCenter = new Position2D();
                    newWaferCenter.X = waferCenter.X - waferCenterOffset.X;
                    newWaferCenter.Y = waferCenter.Y - waferCenterOffset.Y;
                   
                    poss = GetWaferMapPos(waferR, cameraScale, cameraSize, newWaferCenter);
                    ;
                }
                catch
                {
                    _canMove = true;
                    return;
                }

                ;
                int count = 0;
                foreach (var pos in poss)
                {
                    if (this._isCancel)
                    {
                        _canMove = true;
                        return;
                    }
                    try
                    {
                      
                        if (!_motionService.AxesAbsMove2D(pos))
                        {

                        }
                        var img = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());
                        if (img == null)
                        {
                            _canMove = true;
                            return;
                        }
                        string imgName = count.ToString() + ".jpg";
                        var bmp = img.ToBitmap();
                        bmp.Save(Path.Combine(newDirPath, imgName), ImageFormat.Jpeg);
                        string text = count.ToString() + "," + pos.X + "," + pos.Y;

                        // 追加单行文本
                        string filePath = Path.Combine(newDirPath, dataFileName);

                        // 使用追加模式写入文件
                        using (StreamWriter writer = new StreamWriter(filePath, true, Encoding.UTF8))
                        {
                            writer.WriteLine(text);
                        }
                    }
                    catch (Exception ex)
                    {
                        _canMove = true;
                        return;
                    }
                    count++;
                }
                _canMove = true;
                try
                {
                    TilIamge();
                }
                catch (Exception ex)
                {
                    //MessageBox.Show(ex.Message);
                }
            }));
        }
        private bool MoveXY(double x,double y)
        {
            bool res = true;
            if (!_axisX.MoveAbsolute(x) || !_axisY.MoveAbsolute(y))
            {
                res = false;
            }
           

            return  res;
        }
        private List<Position2D> GetWaferMapPos(double waferR,Position2D cameraScale,Position2D cameraSize, Position2D waferCenter)
        {
            double overlap = WaferOverlap / 100.0;
            double centerX = waferCenter.X;
            double centerY = waferCenter.Y;

            //计算跃程mm
            double jumpXMM = WaferJumpDistance * cameraScale.X ;
            double jumpYMM = WaferJumpDistance * cameraScale.Y;

            double endX = centerX + waferR + jumpXMM;
            double endY = centerY + waferR + jumpYMM;

            double startX = centerX - waferR - jumpXMM;
            double startY = centerY - waferR - jumpYMM;

            double widthMM = endX - startX;
            double heightMM = endY - startY;

            double cameraWidthMM = cameraSize.X * cameraScale.X  * (1 - overlap);
            double cameraHeightMM = cameraSize.Y * cameraScale.Y  * (1 - overlap);

            int columns = (int)Math.Ceiling((double)widthMM / cameraWidthMM);
            int rows = (int)Math.Ceiling((double)heightMM / cameraHeightMM);

            double[] posX;
            if (columns % 2 == 0)
            {
                posX = new double[columns];
                for (int i = 0; i < columns; i++)
                {
                    posX[i] = startX + i * cameraWidthMM;
                }
            }
            else
            {
                posX = new double[columns + 1];
                for (int i = 0; i < columns; i++)
                {
                    posX[i] = startX + i * cameraWidthMM;
                }
                posX[columns] = endX;
            }
            ;
            double[] posY;
            if (rows % 2 == 0)
            {
                posY = new double[rows];
                for (int i = 0; i < rows; i++)
                {
                    posY[i] = startY + i * cameraHeightMM;
                }
            }
            else
            {
                posY = new double[rows + 1];

                for (int i = 0; i < rows; i++)
                {
                    posY[i] = startY + i * cameraHeightMM;
                }
                posY[rows] = endY;
            }
            ;
            List<Position2D> waferMapPos = new List<Position2D>();
            for (int i = 0; i < posY.Length; i++)
            {
                for (int j = 0; j < posX.Length; j++)
                {
                    waferMapPos.Add(new Position2D() { X = posX[j], Y = posY[i] });
                }
            }
            return waferMapPos;
        }

        [RelayCommand]
        private void TilIamge()
        {
            string dirPath = _currentRecipe.RecipeRunningDirPath;
            if (!System.IO.Directory.Exists(dirPath))
            {
                System.IO.Directory.CreateDirectory(dirPath);
            }

            if (!System.IO.Directory.Exists(newDirPath))
            {
                return;
            }
            string dataFileName = "PuzzlePoints.txt";
            HTuple affineMat = new HTuple();
            HObject tileImg = new HObject();
            affineMat.Dispose();
            tileImg.Dispose();
      
            double scaleX = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(),SelectLens.Name).X;
            //scaleX = 0.00069;
            var res = TileImg.AB1TileImgs(Path.Combine(newDirPath, dataFileName), 0.05, scaleX*1000, out tileImg, out affineMat);
            if(!res)
            {
                LogService.Error("拼图发生异常，拼图失败！", "RecipeModule");
                return;
            }
            string tileImgPath = Path.Combine(newDirPath, "TileImg.bmp");
            string matPath = Path.Combine(newDirPath, "TileMat.tup");

            string attendDirPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name);

            // 确保目标文件夹存在
            Directory.CreateDirectory(attendDirPath);

            FileInfo fileInfo = new FileInfo(tileImgPath);
            string targetFilePath = Path.Combine(attendDirPath, _waferMapInfo.WaferImageSaveName);
            fileInfo.CopyTo(targetFilePath, true);
            _waferMapInfo.WaferImageFullPath = targetFilePath;

            string targetFilePath1 = Path.Combine(attendDirPath, _waferMapInfo.WaferMatSaveName);
            FileInfo fileInfo1 = new FileInfo(matPath);
            fileInfo1.CopyTo(targetFilePath1, true);
            _waferMapInfo.WaferMatFullPath = targetFilePath1;
        }

        [RelayCommand]
        private void CancelGetWaferMap()
        {
            //取消拍wafer的线程和流程
            _isCancel = true;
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
            /*var messageResult = MessageBox.Show("按照操作步骤", "Tips:", MessageBoxButton.OKCancel);
            if (messageResult != MessageBoxResult.OK)
            {
                return;
            }
            TipsText = GetResource("FindUnitLeftTopTips");
            TipsHeader = GetResource("GetUnitSizeTips");
            TipsVisibility = Visibility.Visible;*/
            UnitSize.X = WaferMapInfo.GetUnitSize().X;
            UnitSize.Y = WaferMapInfo.GetUnitSize().Y;
            UnitStep = WaferMapInfo.GetUnitStep();

        }
        public Position2D UnitStep { get; set; } = new Position2D();
        Position2D _unitleftTop = new Position2D();
        Position2D _unitRightBottom = new Position2D();

        [ObservableProperty]
        private bool _isShapeModel = true;
        [RelayCommand]
        private void TeachCancel()
        {

        }

        private void Init()
        {

        }

        private const string CreateUnitROIMessage = "CreateUnitROI";
        private Guid UnitROIID = Guid.Empty;

        private void SendCreateROIMessage(string roiName)
        {
            
            UnitROIID = Guid.TryParse(roiName, out var guid) ? guid : Guid.NewGuid();
            // 创建请求
            var request = new RoiDrawRequest
            {
                //RequestId = new Guid(roiName),
                RequestId = UnitROIID,
                RoiType = RoiType.Rectangle,
                Color = "Red",
            };
            var id = Guid.NewGuid();
            // 发送消息给ImageDisplayView
            WeakReferenceMessenger.Default.Send(new DrawRoiRequestMessage(request), Commons.TOKEN_DRAW_ROI_REQUEST);  // 消息频道
        }
        private void ResloveRoi(object recipient, RoiDrawCompletedMessage message)
        {
            if (message.Value.RequestId == UnitROIID)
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
            var rect = roi.GetRectROI().ToRect();
            string tempelateSavePath = "";
            string imgPath = "";

            
          
            imgPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name, _waferMapInfo.WaferImageSaveName);
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name));
            }
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferMapInfo.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeRunningDirPath, _waferMapInfo.Name));
            }
            if(!File.Exists(imgPath))
            {
                return;
            }

            if (IsShapeModel)
            {
                tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name, _waferMapInfo.UnitTemplateSaveName + ".shm");
                HalconService.CreateShapeModel(imgPath, tempelateSavePath, rect);
            }
            else
            {
                tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name, _waferMapInfo.UnitTemplateSaveName + ".ncm");
                HalconService.CreateNccModel(imgPath, tempelateSavePath, rect);

            }


            if (_template == null)
                _template = new MarkPosition();
            MarkPosition markPosition = _template;
            if(SelectedCamera!=null)
            {
                markPosition.CameraKey = SelectedCamera.GetKey();
            }

            markPosition.LightValue = BrightFieldValue;
        }
        //临时方案通过unit roi大小获取unit尺寸
        private Rect GetUnitByROI(Rect rect)
        {
            var pos1 = new Position2D(1651,229);
            var pos2 = new Position2D(1753,328);
            HTuple mat = new HTuple();
            string matPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.WaferMatSaveName);
            bool res = HalconService.ReadTupele(matPath, out mat);
            //res= HalconService.TileImgTrans(mat, rect.TopLeft.Y,rect.TopLeft.X,out double y,out double x);
            res = HalconService.TileImgTrans(mat, pos1.Y, pos1.X, out double y, out double x);

            var leftPos = new Position2D(x,y);
            //res = HalconService.TileImgTrans(mat, rect.BottomRight.Y, rect.BottomRight.X, out  y, out  x);
            res = HalconService.TileImgTrans(mat, pos2.Y, pos2.X, out  y, out  x);

            var rightPos = new Position2D(x,y);
            var p1 = new Point(leftPos.X, leftPos.Y);
            var p2 = new Point(rightPos.X, rightPos.Y);
            var rRect = new Rect(p1, p2);
            //  var rectSize = new Size(rightPos.X - leftPos.X, rightPos.Y - leftPos.Y);
            return rRect;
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

                _motionService.AxesAbsMove2D(pos);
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

        [RelayCommand]
        private void SetCameraLens()
        {
            _waferMapInfo.CameraKey = SelectedCamera.GetKey();
            _waferMapInfo.LensKey = SelectLens.Name;
        }

        private Position2D _unitSizeLeftTop = new Position2D();
        [RelayCommand]
        private void SetUnitSizeLeftTop()
        {
            _unitSizeLeftTop.X = _motionService.AxisX.GetPosition();
            _unitSizeLeftTop.Y = _motionService.AxisY.GetPosition();
        }
        [RelayCommand]
        private void SetUnitSizeRightBottom()
        {
            var rightBottomPos = new Position2D();
            rightBottomPos.X = _motionService.AxisX.GetPosition();
            rightBottomPos.Y = _motionService.AxisY.GetPosition();

            UnitSize.X = rightBottomPos.X - _unitSizeLeftTop.X;
            UnitSize.Y = rightBottomPos.Y - _unitSizeLeftTop.Y;
            _waferMapInfo.UnitSize = UnitSize;
          

        }

        private Position2D _unitStepFirst = new Position2D();
        [RelayCommand]
        private void SetStepUnitFirst()
        {
            _unitStepFirst.X = _motionService.AxisX.GetPosition();
            _unitStepFirst.Y = _motionService.AxisY.GetPosition();

        }

        [RelayCommand]
        private void SetStepUnitNext()
        {
            var nextPos = new Position2D();
            nextPos.X = _motionService.AxisX.GetPosition();
            nextPos.Y = _motionService.AxisY.GetPosition();
            UnitStep.X = nextPos.X - _unitStepFirst.X;
            UnitStep.Y = nextPos.Y - _unitStepFirst.Y;
            _waferMapInfo.UnitStep = UnitStep;

        }

        private Position2D GetUnitMapStartPos()
        {
            Position2D startPos = new Position2D();
            //获取像素当量 um
            var sacle = _cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera.GetKey(), "");
            
            double jump = UnitJumpDistance * sacle.X /1000;
            //获取选择Unit的坐标
            var stagePos = SelectedUnit.StagePosition;

            startPos.X = stagePos.X - jump;
            startPos.Y = stagePos.Y - jump;
            return startPos;
        }

        Bitmap _unitImage;


        private bool _isCancel = false;
        private bool _canMove = true;
        [RelayCommand]
        private void GetUnitMap()
        {
            Task.Run((Action)(() =>
            {
                //获取像素当量 mm
                var scalec = SelectedCamera.MFTurret.TurretConfig.CurrentLens.PixelSizeCaliResult.PixelSizeX;
                if(scalec == 0)
                {
                    return;
                }
                Position2D scale = new Position2D(scalec, scalec);
                //获取相机视野大小 mm

                var cameraSize = new Position2D(SelectedCamera.Config.Width, SelectedCamera.Config.Height);
                double cameraWidth = cameraSize.X * scale.X;
                double cameraHeight = cameraSize.Y * scale.Y;
                var camerStageSize = new Position2D(cameraWidth, cameraHeight);
               // Position2D cameraSize = new Position2D(cameraWidth, cameraHeight);
                var pos = GetUnitPos(scale, camerStageSize);
                //先去测高
                Position3D offsetHeightMeasure = new Position3D();
                List<Position3D> pos3Ds = new List<Position3D>();
                foreach (var p2d in pos)
                {
                    Position position = new Position();

                    double x = p2d.X + offsetHeightMeasure.X;
                    double y = p2d.Y + offsetHeightMeasure.Y;

                    position.X = x;
                    position.Y = y;
                    position.Z = 0;
                    position.Theta = _axisR.GetPosition();

                    //获取高度
                    double height = 0;
                    //height = _motionService.GetHeight(position);
                    pos3Ds.Add(new Position3D() { X = x, Y = y, Z = height });
                }

                //拍照
                string dirPath = _currentRecipe.RecipeRunningDirPath;

                string newDirPath = Path.Combine(dirPath, _waferMapInfo.Name, "UnitMapSites_" + DateTime.Now.ToString("yyyyMMddHHmmss"));
                string dataFileName = "PuzzlePoints.txt";
                int count = 0;
                foreach (var pos3d in pos3Ds)
                {
                    if (this._isCancel)
                    {
                        _canMove = true;
                        return;
                    }
                    try
                    {

                        _motionService.AxesAbsMove3D(new Position() { X = pos3d.X, Y = pos3d.Y, Z = pos3d.Z });

                        //红外相机
                        var img = _cameraService.GetImageByCameraKey("WhiteLightCamera");
                        if (img == null)
                        {
                            _canMove = true;
                            return;
                        }
                        string imgName = count.ToString() + ".jpg";
                        var bmp = img.ToBitmap();
                        bmp.Save(Path.Combine(newDirPath, imgName), ImageFormat.Jpeg);
                        string text = count.ToString() + "," + pos3d.X + "," + pos3d.Y;

                        // 追加单行文本
                        string filePath = Path.Combine(newDirPath, dataFileName);


                        // 使用追加模式写入文件
                        using (StreamWriter writer = new StreamWriter(filePath, true, Encoding.UTF8))
                        {
                            writer.WriteLine(text);
                        }
                    }
                    catch (Exception ex)
                    {
                        _canMove = true;
                        return;
                    }
                    count++;
                }
                _canMove = true;
       
                HObject unitImg = new HObject();
                HTuple unitMat = new HTuple();
                TileImg.AB1TileImgs(Path.Combine(newDirPath, dataFileName), 0.1, scale.X,out unitImg,out unitMat);
                //保存两个文件地址
                string tileImgPath = Path.Combine(newDirPath, "TileImg.bmp");
                string matPath = Path.Combine(newDirPath, "TileMat.tup");

                string attendDirPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name);

                // 确保目标文件夹存在
                Directory.CreateDirectory(attendDirPath);

                FileInfo fileInfo = new FileInfo(tileImgPath);
                string targetFilePath = Path.Combine(attendDirPath, _waferMapInfo.UnitMapSaveName);
                fileInfo.CopyTo(targetFilePath, true);

                string targetFilePath1 = Path.Combine(attendDirPath, _waferMapInfo.UnitMatSaveName);
                FileInfo fileInfo1 = new FileInfo(matPath);
                fileInfo1.CopyTo(targetFilePath1, true);
                _waferMapInfo.UnitImagePath = targetFilePath;
            }));
           
        }

        private List<Position2D> GetUnitPos(Position2D sacle,Position2D cameraSize)
        {
            List<Position2D> positions = new List<Position2D>();
            double overlap = UnitOverlap / 100;

            double centerX = SelectedUnit.StagePosition.X;
            double centerY = SelectedUnit.StagePosition.Y;

            //计算跃程mm
            double jumpMM = UnitJumpDistance * sacle.X ;

            double endX = centerX + _selectedUnit.Width/2 + jumpMM;
            double endY = centerY + _selectedUnit.Height / 2 + jumpMM;

            double startX = centerX - _selectedUnit.Width / 2 - jumpMM;
            double startY = centerY - _selectedUnit.Height / 2 - jumpMM;

            double widthMM = endX - startX;
            double heightMM = endY - startY;

            double cameraWidthMM = cameraSize.X * sacle .X / 1000 * (1 - overlap);
            double cameraHeightMM = cameraSize.Y * sacle.Y / 1000 * (1 - overlap);

            int columns = (int)Math.Ceiling((double)widthMM / cameraWidthMM);
            int rows = (int)Math.Ceiling((double)heightMM / cameraHeightMM);

            double[] posX;
            if (columns % 2 == 0)
            {
                posX = new double[columns];
                for (int i = 0; i < columns; i++)
                {
                    posX[i] = startX + i * cameraWidthMM;
                }
            }
            else
            {
                posX = new double[columns + 1];
                for (int i = 0; i < columns; i++)
                {
                    posX[i] = startX + i * cameraWidthMM;
                }
                posX[columns] = endX;
            }
            ;
            double[] posY;
            if (rows % 2 == 0)
            {
                posY = new double[rows];
                for (int i = 0; i < rows; i++)
                {
                    posY[i] = startY + i * cameraHeightMM;
                }
            }
            else
            {
                posY = new double[rows + 1];

                for (int i = 0; i < rows; i++)
                {
                    posY[i] = startY + i * cameraHeightMM;
                }
                posY[rows] = endY;
            }
            ;
            for (int i = 0; i < posY.Length; i++)
            {
                for (int j = 0; j < posX.Length; j++)
                {
                    positions.Add(new Position2D() { X = posX[j], Y = posY[i] });
                }
            }

            return positions;
        }


        [RelayCommand]
        private void TestFindUnit()
        {
            string imagePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.WaferImageSaveName);

            List<ShapeMatchResult> units = new List<ShapeMatchResult>();

            if(IsShapeModel)
            {
                string modelPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.UnitTemplateSaveName+".shm");

                units = HalconService.TestFindAllShape(imagePath, modelPath, FindUnitMinSorce);
                
            }
            else
            {
                string modelPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.UnitTemplateSaveName+".ncm");

                units = HalconService.TestFindAllNCC(imagePath, modelPath, FindUnitMinSorce);
            }

            FindUnitCount = units.Count;
           // List<UnitInfo> unitInfos = new List<UnitInfo>();
            HTuple mat = new HTuple();
            string matPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.WaferMatSaveName);
            bool res = HalconService.ReadTupele(matPath, out mat);
            int i = 0;
            //var rect = GetUnitByROI(new Rect());
            //获取Unit直接的间隔
           
            _arrUnitInfos.Clear();
            foreach (var item in units)
            {
                HalconService.TileImgTrans(mat, item.Row,item.Column,out double posY,out double posX);
                _arrUnitInfos.Add(new UnitInfo()
                {
                    Id = i,
                    StagePosition = new Position2D() { X = posX, Y = posY },
                    Width = UnitSize.X,
                    Height = UnitSize.Y,
                });
                i++;
            }
            mat.Dispose();
            ;
            MapColumn  = (int)(_currentRecipe.WaferInfo.WaferRadius*2 / UnitStep.X);
            MapRow = (int)(_currentRecipe.WaferInfo.WaferRadius * 2 / UnitStep.Y);
            List<Position2D> stagepos = new List<Position2D>();
            foreach (var item in _arrUnitInfos)
            {
                var p = new Position2D();
                p.X = item.StagePosition.X; p.Y = item.StagePosition.Y;
                stagepos.Add(p);
            }
            CreateWaferMap();
           
        }
        private List<UnitInfo> _arrUnitInfos = new List<UnitInfo>();
        [RelayCommand]
        private void CreateWaferMap()
        {
            _waferMapInfo.CameraKey = SelectedCamera.GetKey();
            _waferMapInfo.LensKey = SelectLens.Name;
            string whiteCamera = _cameraService.GetAllCameras().Where(x => x.Config.CameraType == CameraType.WhiteLightCamera).FirstOrDefault().Config.Name;
            string lensKey = _cameraService.GetCamera(whiteCamera).MFTurret.TurretConfig.LensList.Where(x => x.Magnification == Magnification.Lens_2X).FirstOrDefault().Name;

            //获取wafer中心点
            var waferCenter = new Position2D(GlobalData.RotationCenterCaliResult.CenterX, GlobalData.RotationCenterCaliResult.CenterY);
            waferCenter = MeasureRecipe.WaferCenter;
            var waferCenterOffset = SynthesisService.GetOffsetByKey(_waferMapInfo.CameraKey, _waferMapInfo.LensKey, whiteCamera, lensKey);
            var newWaferCenter = new Position2D();
            newWaferCenter.X = waferCenter.X - waferCenterOffset.X;
            newWaferCenter.Y = waferCenter.Y - waferCenterOffset.Y;


           
            //根据unit大小和中心点位置和半径创建wafer map
            var allUnits = new List<UnitInfo>();
            ObservableCollection<UnitInfo> units = new ObservableCollection<UnitInfo>();

            for (int i = 0; i < MapRow; i++)
            {
                for (int j = 0; j < MapColumn; j++)
                {
                    var unit = new UnitInfo()
                    {
                        Id = i * MapColumn + j,
                        StagePosition = new Position2D()
                        {
                            X = newWaferCenter.X + (j - MapColumn / 2) * UnitStep.X,
                            Y = newWaferCenter.Y + (i - MapRow / 2) * UnitStep.Y,
                        },
                        Width = UnitSize.X,
                        Height = UnitSize.Y,
                        Row = i,
                        Column = j
                    };
                    allUnits.Add(unit);
                }
            }
            ;
            foreach (var item in allUnits)
            {
                foreach (var unit in _arrUnitInfos)
                {
                    Rect itemRect  = new Rect(item.StagePosition.X - item.Width/2, item.StagePosition.Y - item.Height / 2, item.Width, item.Height);
                    Position2D pos = new Position2D(unit.StagePosition.X, unit.StagePosition.Y);
                    if(IsPosInRect(itemRect, pos))
                    {
                        item.StagePosition.X = unit.StagePosition.X;
                        item.StagePosition.Y = unit.StagePosition.Y;
                        item.IsActive = true;
                        continue;
                    }
                }
                units.Add(item);
            }
            ;
            List<UnitInfo> activeUnits = allUnits.Where(x => x.IsActive).ToList();
            UnitInfos = units;
            ;
            
        }
        private bool IsPosInRect(Rect rect, Position2D pos)
        {
            return pos.X >= rect.Left && pos.X <= rect.Right && pos.Y >= rect.Top && pos.Y <= rect.Bottom;
        }

        private bool CreateTemplate(string imagePath, Rect roiRect)
        {
            if (imagePath == string.Empty)
            {
                return false;
            }
            if (!File.Exists(imagePath))
            {
                return false;
            }

            // Local iconic variables 

            HObject ho_Image, ho_ROI_0, ho_ImageReduced;

            // Local control variables 

            HTuple hv_ModelID = new HTuple(), hv_isSerializable = new HTuple();
            HTuple hv_SerializedItemHandle = new HTuple(), hv_FileHandle = new HTuple();

            HOperatorSet.GenEmptyObj(out ho_Image);
            HOperatorSet.GenEmptyObj(out ho_ROI_0);
            HOperatorSet.GenEmptyObj(out ho_ImageReduced);



            ho_Image.Dispose();
            HOperatorSet.ReadImage(out ho_Image, imagePath);

            ho_ROI_0.Dispose();
            HOperatorSet.GenRectangle1(out ho_ROI_0, roiRect.TopLeft.Y, roiRect.TopLeft.X, roiRect.BottomRight.Y, roiRect.BottomRight.X);

            ho_ImageReduced.Dispose();
            HOperatorSet.ReduceDomain(ho_Image, ho_ROI_0, out ho_ImageReduced);

            //创建边缘模板(精度高，易漏)
            hv_ModelID.Dispose();
            HOperatorSet.CreateShapeModel(ho_ImageReduced, "auto", -0.39, 0.79, "auto", "auto", "use_polarity", "auto", "auto", out hv_ModelID);



            string modelPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.RecipeMoudelDirectory, _waferMapInfo.UnitTemplateSaveName);
            HOperatorSet.WriteShapeModel(hv_ModelID, modelPath);
            hv_ModelID.Dispose();



            ho_Image.Dispose();
            ho_ROI_0.Dispose();
            ho_ImageReduced.Dispose();


            hv_isSerializable.Dispose();
            hv_SerializedItemHandle.Dispose();
            hv_FileHandle.Dispose();

            return true;
        }
        private void DrawRes(string imgPath, HTuple model, HTuple rows, HTuple cols, HTuple angles)
        {
            HTuple hv_HomMat2D = new HTuple();
            HObject ho_ContoursAffineTrans = new HObject(), image = new HObject(), ho_ImageCopy = new HObject(), hv_Model = new HObject();
            hv_HomMat2D.Dispose();
            hv_Model.Dispose();
            HOperatorSet.GetShapeModelContours(out hv_Model, model, 1);
            //计算从"原始位置"到"匹配位置"的变换矩阵
            HOperatorSet.VectorAngleToRigid(0, 0, 0, rows, cols, angles, out hv_HomMat2D);
            ho_ContoursAffineTrans.Dispose();
            //将模板轮廓按照变换矩阵进行旋转和平移
            HOperatorSet.AffineTransContourXld(hv_Model, out ho_ContoursAffineTrans, hv_HomMat2D);
            image.Dispose();
            HOperatorSet.ReadImage(out image, imgPath);

            HOperatorSet.CopyImage(image, out ho_ImageCopy);
            string LogSource = "CaliService";
            // 创建请求
            var caliData = new CaliData
            {
                Image = ho_ImageCopy,
                ContoursAffineTrans = ho_ContoursAffineTrans,
                SourceId = LogSource,
                Guid = Guid.NewGuid()
            };

            // 发送消息给ImageDisplayView
            WeakReferenceMessenger.Default.Send(
                new ShowCaliRoiMessage(caliData),  // 消息内容
                Commons.TOKEN_CALI_ROI);  // 消息频道
        }




        /// <summary>
        /// 拼图坐标转换接口
        /// </summary>
        /// <param name="AffineMat">平移矩阵</param>
        /// <param name="ImgRow">图像行坐标:Y</param>
        /// <param name="ImgCol">图像列坐标:X</param>
        /// <param name="PlcY">PlcY坐标</param>
        /// <param name="PlcX">PlcX坐标</param>
        /// <returns>成功true，失败返回false</returns>
        public bool TileImgTrans(HTuple AffineMat, double ImgRow, double ImgCol, out double PlcY, out double PlcX)
        {
            PlcY = -1; PlcX = -1;
            try
            {
                HTuple PlcRow, PlcCol;
                HOperatorSet.AffineTransPoint2d(AffineMat, ImgRow, ImgCol, out PlcRow, out PlcCol);
                PlcX = PlcCol.D;
                PlcY = PlcRow.D;
                return true;
            }
            catch (Exception)
            {

                return false;
            }
        }

        #endregion


        #region test

        [ObservableProperty]
        private bool _isCircle = true;
        [ObservableProperty]
        private int _testRow = 0;

        [ObservableProperty]
        private int _testCol = 0;

        [ObservableProperty]
        private double _testUnitSizeWidth = 0;

        [ObservableProperty]
        private double _testUnitSizeHeight = 0;

        [ObservableProperty]
        private double _testUnitStepX = 0;

        [ObservableProperty]
        private double _testUnitStepY = 0;

        [ObservableProperty]
        private double _firstUnitLeftTopX = 0;

        [ObservableProperty]
        private double _firstUnitLeftTopY = 0;

        [ObservableProperty]
        private ObservableCollection<UnitInfo> _testUnits = new ObservableCollection<UnitInfo>();

        [ObservableProperty]
        private UnitInfo _selectedTestUnit = new UnitInfo();

        [RelayCommand]
        private void SetTestWaferMapInfo()
        {
            
            TestUnits.Clear();
            int index = 1;
            MapRow = TestRow;
            MapColumn = TestCol;

            for (int col = 1; col <= TestCol; col++)
            {
                for (int row = 1; row <= TestRow; row ++)
                {
                    UnitInfo unitInfo = new UnitInfo();
                    unitInfo.Row = row;
                    unitInfo.Column = col;
                    unitInfo.Width = TestUnitSizeWidth;
                    unitInfo.Height = TestUnitSizeHeight;
                    unitInfo.IsActive = true;
                    unitInfo.Id = index;

                    TestUnits.Add(unitInfo);
                    index++;
                }
            }
        }

        [RelayCommand]
        private void SetCamera()
        {
            _waferMapInfo.CameraKey = SelectedCamera.GetKey();
            _waferMapInfo.LensKey = SelectLens.Name;
        }
        [RelayCommand]
        private void ConfrimUnit()
        {
            if(SelectedTestUnit != null)
            {
                _waferMapInfo.CameraKey = SelectedCamera.GetKey();
                _waferMapInfo.LensKey = SelectLens.Name;
                Position2D pos = new Position2D(_axisX.GetPosition(), _axisY.GetPosition());
                if (SelectedTestUnit.StagePosition == null)
                    SelectedTestUnit.StagePosition = new Position2D();
                SelectedTestUnit.StagePosition.X = pos.X+ SelectedTestUnit.Width/2;
                SelectedTestUnit.StagePosition.Y = pos.Y+ SelectedTestUnit.Height/2;
                SetAllUnitPos();
                _isCircle = false;
                UnitInfos = TestUnits;
                _waferMapInfo.UnitInfos = _testUnits.ToList();
            }
        }

        private void SetAllUnitPos()
        {
            foreach(UnitInfo unitInfo in TestUnits)
            {
                int delRow = unitInfo.Row - SelectedTestUnit.Row;
                int delCol = unitInfo.Column - SelectedTestUnit.Column ;
                if (unitInfo.StagePosition == null)
                    unitInfo.StagePosition = new Position2D();
                unitInfo.StagePosition.X = delCol * TestUnitStepX + SelectedTestUnit.StagePosition.X;
                unitInfo.StagePosition.Y = delRow * TestUnitStepY + SelectedTestUnit.StagePosition.Y;
            }
        }

        [RelayCommand]
        private void MoveUnit()
        {
            if (SelectedTestUnit != null)
            {
                var leftop = new Position2D(SelectedTestUnit.StagePosition.X - SelectedTestUnit.Width/2, SelectedTestUnit.StagePosition.Y - SelectedTestUnit.Height / 2);
                _motionService.AxesAbsMove2D(leftop);
            }
        }

        #endregion

        #region base func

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
            UnitStep = _waferMapInfo.UnitStep;
            ObservableCollection<UnitInfo> unitInfos = new ObservableCollection<UnitInfo>();

            MapRow = _waferMapInfo.MapRow;
            MapColumn = _waferMapInfo.MapColumn;
            foreach (var unit in _waferMapInfo.UnitInfos)
            {
                unitInfos.Add(unit);
            }
            UnitInfos = unitInfos;
            UnitInfos = unitInfos;
            MapRow = _waferMapInfo.MapRow;
            MapColumn = _waferMapInfo.MapColumn;

            _cameraService = NavContainer.NavService.Services?.GetService<ICameraService>();
            _motionService = NavContainer.NavService.Services?.GetService<IMotionService>();
            _axisX = _motionService?.AxisX;
            _axisY = _motionService?.AxisY;
            _axisZ = _motionService?.AxisZ;
            _axisR = _motionService?.AxisR;

            WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage, string>(this, Commons.TOKEN_DRAW_ROI_COMPLETED, ResloveRoi);


        }

        public bool SaveRecipeData()
        {
            try
            {
                //保存非引用类型数据
                _waferMapInfo.MapRow = MapRow;
                _waferMapInfo.MapColumn = MapColumn;
                _waferMapInfo.UnitInfos = UnitInfos.ToList();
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

        public bool CancelTeach()
        {
            return true;
        }
        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();
        }

        #endregion

    }

}
