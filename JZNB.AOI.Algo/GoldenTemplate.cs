using JZNB.AOI.Algo.Structs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Algo
{
    public class GoldenTemplate
    {
        public static string GenerateImageName(int x, int y)
        {
            if (y % 2 == 0)
            {
                return (y).ToString() + "\\" + (x + y * 51).ToString() + ".bmp";
            }
            else
            {
                return (y).ToString() + "\\" + ((51 - x) + y * 51).ToString() + ".bmp";
            }
        }



        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GenerateVecForGoldenDie(IntPtr gt, int offsetX, int offsetY, string imageName, JZMat srcImg);

        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr GoldenTemplate_Create();

        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GoldenTemplate_Delete(IntPtr gt);

        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GoldenTemplate_SetRoughDie(IntPtr gt, JZMat roughDie);

        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GoldenTemplate_SetGoldThresh(IntPtr gt, double thresh);


        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GoldenTemplate_SetPosZone(IntPtr gt, JZMat roughZone);

        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern JZMat GoldenTemplate_GenerateGoldenDie(IntPtr gt);

        /// <summary>
        ///  mode =1:     形状匹配法   mode = 2    形状匹配法;      mode = 3    优先使用形状匹配法，当分数较低时使用平移变化法
        /// </summary>
        /// <param name="gt"></param>
        /// <param name="offsetX"></param>
        /// <param name="offsetY"></param>
        /// <param name="srcImg"></param>
        /// <param name="mode"></param>
        /// <returns></returns>
        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GoldenTemplate_PushRoughDie(IntPtr gt, int offsetX, int offsetY, JZMat srcImg, int mode);

        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GoldenTemplate_GenerateRoughDie(IntPtr gt, int width, int height, out JZMat srcImg);



        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int InitializeVecForGoldenDie(IntPtr gt);

        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int InitilizeGoldenDieVecSomeDie(IntPtr gt, int dieNum, int padNm, double highGddRatio, double lowGddRatio);




        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern JZMat GoldenTemplate_GenerateLargeGoldenDie(IntPtr gt);

        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GenerateVecForLargeGoldenDie(IntPtr gt, int offsetX, int offsetY, string imageName, JZMat srcImg);



        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int AxisXBlur(JZMat srcImg, int kernelSize, out JZMat img);

        [DllImport("GoldenTemplate.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int AxisYBlur(JZMat srcImg, int kernelSize, out JZMat img);

    }
}
