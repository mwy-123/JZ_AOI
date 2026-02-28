using JZNB.AOI.Algo.Structs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel.Crack.AlgData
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


        /// <summary>
        /// Zone名称
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Zone;

        /// <summary>
        /// 缺陷的形状描述
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Shape;

        /// <summary>
        /// 被检出的算法名
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string MethodFuncName;

        /// <summary>
        /// 缺陷强度（不同情况不同定义）
        /// </summary>
        public double strength;

        /// <summary>
        /// 偏移位置
        /// </summary>
        public Point2I offset;

        /// <summary>
        /// 以下标记均为在图像上的位置，标记方法视defectShape而定，不一定都有值
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 20)]
        public Point2I[] Pos;

        /// <summary>
        /// 矩形的位置
        /// </summary>
        public Point2I RectPos;


        /// <summary>
        /// 矩形缺陷的宽度
        /// </summary>
        public double Width;


        /// <summary>
        /// 矩形缺陷的高度
        /// </summary>
        public double Height;


        /// <summary>
        /// 缺陷圆形的圆心
        /// </summary>
        public Point2I Center;


        /// <summary>
        /// 缺陷圆形的半径
        /// </summary>
        public double Radius;


        /// <summary>
        /// 最小外接矩形宽
        /// </summary>
        public double MinRectWidth;

        /// <summary>
        /// 最小外接矩形长
        /// </summary>
        public double MinRectLengh;

        /// <summary>
        /// 长宽比
        /// </summary>
        public double DLRatio;

        /// <summary>
        /// 填充度
        /// </summary>
        public double DFilling;

        /// <summary>
        /// 平均灰度
        /// </summary>
        public double AvgGray;

        /// <summary>
        /// 最低灰度
        /// </summary>
        public double MinGray;


        /// <summary>
        /// 最高灰度
        /// </summary>
        public double MaxGray;

        /// <summary>
        /// 轮廓数量。一个缺陷区域可能包含多个独立轮廓
        /// </summary>
        public int Contours;

        /// <summary>
        /// 缺陷面积（像素数）。缺陷占了多少个像素
        /// </summary>
        public double Area;


        //保留字段
        double reserved1;
        double reserved2;
        double reserved3;

        /// <summary>
        /// 空指针
        /// </summary>
        public IntPtr Image;

    }
}
