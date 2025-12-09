using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Algo.Structs
{
    /// <summary>
    /// 算法参数，包含类型名称，以及注释
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct MethodParam
    {
        /// <summary>
        /// 参数的类型
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Type;

        /// <summary>
        /// 每个参数的名称
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Name;

        /// <summary>
        /// //每个参数的注释（可显示在界面上帮助设置）
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Comment;
        /// <summary>
        /// //每个参数的值，统统传字符串，后续自行解读
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Value;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string MaxValue;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string MinValue;

    }
}
