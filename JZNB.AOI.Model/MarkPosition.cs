using JZ.AOI.Common;
using JZNB.AOI.Algo.Structs;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model
{
    public class MarkPosition: Position
    {
        //坐标系相对相机
        public string CameraKey { get; set; }

        #region 光源视觉
        public int LightValue { get; set; }

        public string LightKey { get; set; }

        public string LensKey { get; set; }


        #endregion
        public bool IsCreatedPattern { get; set; }

        public string ImagePath { get; set; }

        public Tuple<int, int> UnitRowColumn;

        public Tuple<int, int> DieRowColumn ;

        RectROI rectROI;
        JZMat ImageJz;

        /// <summary>
        /// 将指定路径的图像文件转换为JZMat对象
        /// </summary>
        /// <param name="path">图像文件的路径</param>
        /// <returns>包含图像数据的JZMat对象</returns>
        public JZMat LoadJZMatFromFile(string path)
        {

            Bitmap bmp = new Bitmap(path);
            // 锁定位图的像素数据到内存中，以便直接访问
            BitmapData bmpData = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadWrite, bmp.PixelFormat);
            IntPtr ptrBmp = bmpData.Scan0;
            JZMat mat = new JZMat { Width = bmp.Width, Height = bmp.Height };
            int depth = 1;
            var pixelFormat = bmp.PixelFormat;
            // 根据像素格式确定图像深度
            if (bmp.PixelFormat == System.Drawing.Imaging.PixelFormat.Format16bppGrayScale) depth = 2;
            else if (bmp.PixelFormat == System.Drawing.Imaging.PixelFormat.Format24bppRgb) depth = 3;
            mat.RawData = ptrBmp;
            // 解锁位图数据，释放资源
            bmp.UnlockBits(bmpData);
            if (bmp.PixelFormat == System.Drawing.Imaging.PixelFormat.Format16bppGrayScale) depth = 2;
            mat.Depth = depth;
            return mat;
        }
        public bool SetPattern()
        {

            return true;
        }
    }

    public struct RectROI
    {
        public Tuple<int,int> LeftTop;

        public int Width;
        public int Height;
        public RectROI(int left,int top,int width,int height)
        {
            LeftTop = new Tuple<int, int>(left, top);
            Width = width;
            Height = height;
        }

    }
}
