using System;
using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{
    /// <summary>
    /// C++导出的缺陷信息
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComVisible(true)]
    public struct DefectInforStru
    {
        /// <summary>
        /// 缺陷
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Type;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Zone;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Shape;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string MethodFuncName;

        public double strength;

        public Point2I offset;

        //以下标记均为在图像上的位置，标记方法视defectShape而定，不一定都有值
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 20)]
        public Point2I[] Pos;
        public Point2I RectPos;
        public double Width;
        public double Height;
        public Point2I Center;
        public double Radius;

        double dRect2Width;         //最小外接矩形的宽
        double dRect2Lengh;         //最小外接矩形的长
        double dLwRatio;            //长宽比
        double dFilling;            //填充度(缺陷面积/最小外接矩形面积)
        double dAvgGray;            //平均灰度
        int nContours;              //缺陷轮廓点个数

        public double Area;
        public double Reserved1;
        public double Reserved2;
        public double Reserved3;


        public IntPtr Image;      //缺陷小图
    }
}
