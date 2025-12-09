using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Algo.Structs
{
    /// <summary>
    /// C++中函数的输入参数数据结构
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    [ComVisible(true)]
    public struct InspectionMethod
    {
        /// <summary>
        /// 检测函数名称
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string FunctionName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string ZoneName;

        /// <summary>
        /// 参数数量
        /// </summary>
        public int methodParamNum;                //检测参数数量


        /// <summary>
        /// 所有参数的数据
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 20)]
        public MethodParam[] methodParamComment;
    }
    /// <summary>
    /// C++中函数的输入参数数据结构
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    [ComVisible(true)]
    public struct PreprocessMethod
    {
        /// <summary>
        /// 检测函数名称
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string methodFuncName;

        /// <summary>
        /// 参数数量
        /// </summary>
        public int methodParamNum;                //检测参数数量


        /// <summary>
        /// 所有参数的数据
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 20)]
        public MethodParam[] methodParamComment;
    }
}
