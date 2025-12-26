using HalconDotNet;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System.Drawing;
using System.Drawing.Imaging;
using System.Xml.Serialization;


namespace JZNB.AOI.Model
{
    public class MarkPosition: Position
    {
        public MarkPosition(string name)
        {
            Name = name;
        }
        public MarkPosition()
        {

        }
        public int Index { get; set; }
        public string Name { get; set; }
        //坐标系相对相机
        public string CameraKey { get; set; }

        public int LightValue { get; set; }

        public string LightKey { get; set; }

        public string LensKey { get; set; }

        public RowColumn UnitRowColumn { get; set; }

        public RowColumn DieRowColumn { get; set; }


        public double VisionThreshold { get; set;}

        
        public CaliperSave CaliperInfo { get; set;}

        //模板中心在原图图像中的像素位置
        public Position2D TemplatePos { get; set; } = new Position2D();

        public string TemplatePath = "";

        public void SaveTemplate(string path)
        {
            
        }

        public void SaveTemplate(HTuple model)
        {
            try
            {

            }
            catch(Exception e)
            {
                Logging.LogService.Instance.Error(e.ToString(), "TemplateModule");
            }
        }

        public void LoadTemplate()
        {
            if (TemplatePath != "" || TemplatePath != string.Empty)
            {
               // Template = LoadJZMatFromFile(TemplatePath);
            }
            else
            {
               // Template = new JZMat();
            }
        }
        /// <summary>
        /// 将指定路径的图像文件转换为JZMat对象
        /// </summary>
        /// <param name="path">图像文件的路径</param>
        /// <returns>包含图像数据的JZMat对象</returns>
        public static JZMat LoadJZMatFromFile(string path)
        {

            Bitmap bmp = new Bitmap(path);
            // 锁定位图的像素数据到内存中，以便直接访问
            BitmapData bmpData = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadWrite, bmp.PixelFormat);
            IntPtr ptrBmp = bmpData.Scan0;
            JZMat mat = new JZMat { Width = bmp.Width, Height = bmp.Height };
            int depth = 1;
            var pixelFormat = bmp.PixelFormat;
            // 根据像素格式确定图像深度
            if (bmp.PixelFormat == PixelFormat.Format16bppGrayScale) depth = 2;
            else if (bmp.PixelFormat == PixelFormat.Format24bppRgb) depth = 3;
            mat.RawData = ptrBmp;
            // 解锁位图数据，释放资源
            bmp.UnlockBits(bmpData);
            if (bmp.PixelFormat == PixelFormat.Format16bppGrayScale) depth = 2;
            mat.Depth = depth;
            return mat;
        }
    }
}
