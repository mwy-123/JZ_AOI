using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class WaferMapTestViewModel:ViewModelBase
    {
        [ObservableProperty]
        private double _jump = 100;
        [ObservableProperty]
        private double _overlap = 5;
        [ObservableProperty]
        private double _waferR = 150;

        [ObservableProperty]
        private double _chuckX;
        [ObservableProperty]
        private double _chuckY;
        [ObservableProperty]
        private bool _isSelectedWaferCenter = true;

        [ObservableProperty]
        private double _waferX;
        [ObservableProperty]
        private double _waferY;

        [ObservableProperty]
        private bool _canMove = true;

        //um-px
        private double _cameraScale = 0.689;
        //px
        private double _cameraWidth = 2448;
        //px
        private double _cameraHeight = 2048;

        private IMotionService _motionService;

        private ICameraService _cameraService;
        public WaferMapTestViewModel() 
        {
            _motionService = NavService.Services?.GetService<IMotionService>();
            _cameraService = NavService.Services?.GetService<ICameraService>();

        }

        [RelayCommand]
        private void GetChuckCenter()
        {

        }

        [RelayCommand]
        private void GetWaferCenter()
        {

        }
        [RelayCommand]
        private void GoToStart()
        {
            double centerX = 0;
            double centerY = 0;
            if(_isSelectedWaferCenter)
            {
                centerX = WaferX;
                centerY = WaferY;
            }
            else
            {
                centerX = ChuckX;
                centerY = ChuckY;
            }
            //计算跃程mm
            double jumpMM = Jump * _cameraScale / 1000;

            double startX = centerX - WaferR -  jumpMM;
            double startY = centerY - WaferR - jumpMM;

            _motionService.GoToPosition(new Position() { X = startX, Y = startY});
            _canNext = true;
        }
        [RelayCommand]
        private void GoToEnd()
        {
            double centerX = 0;
            double centerY = 0;
            if (_isSelectedWaferCenter)
            {
                centerX = WaferX;
                centerY = WaferY;
            }
            else
            {
                centerX = ChuckX;
                centerY = ChuckY;
            }
            //计算跃程mm
            double jumpMM = Jump * _cameraScale / 1000;

            double endX = centerX + WaferR + jumpMM;
            double endY = centerY + WaferR + jumpMM;

            _motionService.GoToPosition(new Position() { X = endX, Y = endY });
            _canNext = false;

        }
        bool _canNext = false;
        [RelayCommand]
        private void GoToNext()
        {
            if(!_canNext)
            {
                return;
            }
        }
        [ObservableProperty]
        bool _isCancel = false;
        [RelayCommand]
        private void Cancel()
        {
            _isCancel = true;
        }

        [RelayCommand]
        private  void GetWaferMap()
        {
            IsCancel = false;
            _canMove = false;
            Task.Run(() => {
                string dirPath = "D:\\AB1Config\\Templates";
                if (!System.IO.Directory.Exists(dirPath))
                {
                    System.IO.Directory.CreateDirectory(dirPath);
                }
                string newDirPath = dirPath + "\\" + DateTime.Now.ToString("yyyyMMddHHmmss");
                if (!System.IO.Directory.Exists(newDirPath))
                {
                    System.IO.Directory.CreateDirectory(newDirPath);
                }
                string dataFileName = "PuzzlePoints.txt";


                var poss = GetWaferMapPos();
                ;
                int count = 0;
                foreach (var pos in poss)
                {
                    if (IsCancel)
                    {
                        _canMove = true;
                        return;
                    }
                    try
                    {

                        _motionService.AxesAbsMove3D(new Position() { X = pos.X, Y = pos.Y,Z =-33.19});
                        var img = _cameraService.GetImageByCameraKey("WhiteLightCamera");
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

                    /*          using (StreamWriter outputFile = new StreamWriter(Path.Combine(newDirPath, dataFileName), true))
                              {
                                  outputFile.WriteLine(text);
                              }*/
                    count++;
                }
                _canMove = true;
            });
            
        }

        [RelayCommand]
        private void FlyWaferMap()
        {
            _dieMarkImages.Dispose();
            _dieMarkImages  = new BlockingCollection<MarkImageInfo>();
            var camera = _cameraService.GetCamera("RedLightCamera");
            camera.StartIOGrab();
            camera.IndexedFrameArrived -= Camera_IndexedFrameArrived;
            camera.IndexedFrameArrived += Camera_IndexedFrameArrived; 
            var grabPos = new List<List<Position3D>>() ;
            var pos1 = new List<Position3D>() { new Position3D(187, 242, -33) , new Position3D(185, 242, -33) , new Position3D(183, 242, -33) };

            grabPos.Add(pos1);
            if (!_motionService.InterpolationMoveDirX(grabPos))
            {
               
            }
            camera.IndexedFrameArrived -= Camera_IndexedFrameArrived;

            var d =  _dieMarkImages.Count;
            var xpos = _motionService.GetXYZRStagePos();
        }
        private void Camera_IndexedFrameArrived(object? sender, KeyValuePair<ulong, FrameData> e)
        {
            if (e.Key == null || e.Value == null)
            {
                LogService.Error($"Camera_IndexedFrameArrived:{e.Key},{e.Value} is NULL!", "DieShiftService");
                _dieMarkImages.Dispose();
                return;
            }
            var key = e.Key;
            var image = e.Value;
            var markImageInfo = new MarkImageInfo((int)key, image);

            _dieMarkImages.TryAdd(markImageInfo);
        }
        //线程安全队列存储采集的图片
        BlockingCollection<MarkImageInfo> _dieMarkImages = new BlockingCollection<MarkImageInfo>();
        private List<Position2D> GetWaferMapPos()
        {
           

            double overlap = Overlap / 100;
            double centerX = 0;
            double centerY = 0;
            if (_isSelectedWaferCenter)
            {
                centerX = WaferX;
                centerY = WaferY;
            }
            else
            {
                centerX = ChuckX;
                centerY = ChuckY;
            }
            //计算跃程mm
            double jumpMM = Jump * _cameraScale / 1000;

            double endX = centerX + WaferR + jumpMM;
            double endY = centerY + WaferR + jumpMM;

            double startX = centerX - WaferR - jumpMM;
            double startY = centerY - WaferR - jumpMM;

            double widthMM = endX - startX;
            double heightMM = endY - startY;

            double cameraWidthMM = _cameraWidth * _cameraScale/1000 * (1 - overlap);
            double cameraHeightMM = _cameraHeight * _cameraScale/1000 * (1 - overlap);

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
    }
}
