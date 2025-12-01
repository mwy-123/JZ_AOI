using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Models
{
    /// <summary>
    /// CEasyCapS C++ 类库 封装
    /// </summary>
    public static class Bopixel
    {
        /// <summary>
        /// 参数作用域”的枚举
        /// </summary>
        public enum scap_level
        {
            /// <summary>
            /// 接口层（板卡本身的设置，如链路模式、接口日志、全局资源）
            /// </summary>
            scap_interface,
            /// <summary>
            /// 设备层（相机本身的设置，如图像格式、曝光时间、触发模式）
            /// </summary>
            scap_device,
            /// <summary>
            /// 相机层（相机采集参数 如曝光、增益、像素格式、ROI、图像大小、图像质量）
            /// </summary>
            scap_camera
        }

        /// <summary>
        /// CEasyCapS的日志输出级别
        /// </summary>
        public enum scap_log_level
        {
            scap_stop = 0,          //不写日志
            scap_debug = 1,         //写调试日志
            scap_info = 2,          //写正常日志
            scap_warning = 3,       //只写告警信息
            scap_error = 4,         //只写错误信息
            scap_all = 99           //所有信息都写日志
        }

        /// <summary>
        /// 采集卡/接口层（是“接口（Interface）层”的信息结构，用来描述采集卡接口的基本属性与可用性，配合接口预读取函数使用板卡本身的设置，如链路模式、接口日志、全局资源）
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct gentl_if_info
        {
            //GenTL标准参数，在链接接口前即可获取
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string if_id;
            
            /// <summary>
            /// 采集卡/接口层 友好显示名（厂商/型号等）
            /// </summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string if_display_name;

            /// <summary>
            /// 传输层类型，如 CXP 、 CL 等（长度 32）
            /// </summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string if_tltype;

            //自定义
            public uint IfIndex;               //Pcie识别index号
            public long MaxIfNum;               //最大卡数
            public uint BoardIndex;            //卡硬件拨号号码(预留)
            public byte IsAvailable;        //当前接口是否可用
                                            //
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public byte[] reserve; //64个字节预留
        }

        /// <summary>
        /// 采集卡/设备层（相机本身的设置）
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct gentl_dev_info
        {
            //GenTL标准参数，在链接接口前即可获取
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
            public string DeviceID;                 //设备ID
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceVendorName;         //相机公司名
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceModelName;          //相机型号
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
            public string TlType;                   //相机协议名称
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceDisplayName;        //显示名称
            public uint AccessStatus;             //访问状态
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
            public string DeviceUserID;             //私有信息
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
            public string DeviceSerialNumber;       //产品号
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceVersion;            //版本
            public ulong TsFrequency;

            //自定义
            public uint DevIndex;         //设备索引号
            public long MaxDevNum;         //最大设备数
            public byte IsAvailable;        //当前设备链路是否链接相机
                                            //备用
            public uint CxpLinkConfiguration;//CXP协议当前设备链路的链接模式
            public uint CLLinkConfiguration;//CL协议当前设备链路的链接模式

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public byte[] reserve; //64个字节预留
        }


        /// <summary>
        /// CXP标准特征参数
        /// 承载从相机 GenApi 节点读取到的只读信息和可写配置项，便于统一管理与显示
        /// </summary>
        public struct cxp_std_features
        {
            //相机只读信息，从genapi接口读取
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string device_vendor_name;       //相机公司,如"AAA" 
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string device_model_name;        //相机型号，如"BBB"
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string device_serial_number;     //相机序列号，如"100001"
                                                    //相机可写配置项，从genapi接口读取
            public long width;      //宽	
            public long height;     //高
            public long format;     //图像格式数值
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string format_str;   //图像格式，字符串版（兼容性强），
            public long offset_x;   //ROI OffsetX 偏移
            public long offset_y;   //ROI OffsetY 偏移
                                     //...
        }

        /// <summary>
        /// 数据流状态信息结构 
        /// 描述缓冲区队列与抓流状态，用于判断采集是否稳定、缓冲是否充足
        /// </summary>
        public struct cxp_ds_info
        {
            public ulong num_announced;            //申明缓存数量
            public ulong num_queued;               //当前排队数量
            public ulong payload_size;             //实际出流一帧大小 -> 实际每帧的有效负载大小
            public byte is_grabbing;                //当前是否开启抓流
            public byte defines_payloadsize;        //厂家是否定义了payload_size, true则payload_size由生产者提供
            public ulong announce_min;             //最低需要申明的缓冲数量（小于这个值采集可能不稳定）
        }

        /// <summary>
        /// 描述一帧图像缓冲区的元数据与数据指针
        /// </summary>
        public struct cxp_buf_info
        {
            public long offset_x;  //ROI 左上角的水平偏移，单位像素。用于表示从传感器原点向右偏移了多少像素
            public long offset_y;   //ROI 左上角的垂直偏移，单位像素。用于表示从传感器原点向下偏移了多少像素
            public long width;             //本帧图像的有效宽度	
            public long height;            //本帧图像的有效高度           
            public long format;            //图像格式数值

            //[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            //public string format_str;       //图像格式字符串
            //功能性
            public nint p_base;           //指向该帧图像数据的起始地址（非托管内存指针）。读取时需按 format/width/height 解释字节
            public nint p_private;        //私有指针，供底层库或驱动内部使用
            public ulong buf_size;         //该缓冲承载的有效数据大小（字节数）
            public ulong timestamp;        //该帧的时间戳
            public ulong frame_id;         //该帧的递增编号。便于检测丢帧、乱序或回放顺序控制
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string tl_type;          //tl类型，目前是"CXP"
        }

        //回调控制信息
        public struct cxp_callback_param
        {
            public ulong i_timeout;
            //....
        }

        /// <summary>
        /// 原始像素格式”的枚举
        /// </summary>
        public enum raw_pixelfmt_t
        {
            /// <summary>
            /// 单通道灰度 8 位，每像素 1 字节
            /// </summary>
            r_mono8 = 0x01080001,

            /// <summary>
            /// 单通道灰度 10 位，每像素 2 字节
            /// </summary>
            r_mono10 = 0x01100003,
            /// <summary>
            /// 单通道灰度 12 位，每像素 2 字节
            /// </summary>
            r_mono12 = 0x01100005,

            /// <summary>
            /// Bayer 模式，RG 8 位，每像素 1 字节
            /// </summary>
            r_bayer_rg8 = 0x01080009,
            /// <summary>
            /// Bayer 模式，RG 10 位，每像素 2 字节
            /// </summary>
            r_bayer_rg10 = 0x0110000D,
            /// <summary>
            /// Bayer 模式，RG 12 位，每像素 2 字节
            /// </summary>
            r_bayer_rg12 = 0x01100011,
        }


        /// <summary>
        /// “原始图像数据导出”的目标文件类型
        /// </summary>
        public enum conv_file_type_t
        {
            /// <summary>
            /// 原始数据，不进行任何转换
            /// </summary>
            conv_raw = 0,
            /// <summary>
            /// TIFF 格式
            /// </summary>
            conv_tiff = 1,
            /// <summary>
            /// MIM 格式
            /// </summary>
            conv_mim = 2,
            /// <summary>
            /// OpenCV BMP 格式
            /// </summary>
            conv_opencv_bmp = 3,
        }


        /// <summary>
        /// 相机序列器
        /// 在一次配置中描述序列器工作模式和每个序列集的关键参数
        /// 在项目的采集架构中，它服务于“飞拍/多参数序列采集”场景：
        /// 通过序列器按顺序切换曝光、增益、白平衡等，使相机在运动触发下按预设序列采集不同参数的图像
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct SequencerControlParam
        {
            /// <summary>
            /// 序列器模式 
            /// 取值：通常为 "On" / "Off" 或厂商定义模式字符串，用于启用/禁用序列器
            /// </summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string SequencerMode;

            /// <summary>
            /// 序列集数量
            /// </summary>
            public long SequencerSetCount;
            /// <summary>
            /// 当前选择的序列集索引
            /// </summary>
            public long SequencerSetSelector;
            /// <summary>
            /// 曝光时间
            /// </summary>
            public double SequencerExposureTime;
            /// <summary>
            /// 增益值，单位 dB
            /// </summary>
            public double SequencerGainRaw;

            /// <summary>
            /// 红色通道白平衡比例
            /// </summary>
            public double SequencerBalanceRatio_R;
            /// <summary>
            /// 绿色通道白平衡比例
            /// </summary>
            public double SequencerBalanceRatio_G;
            /// <summary>
            /// 蓝色通道白平衡比例
            /// </summary>
            public double SequencerBalanceRatio_B;
        }

        /// <summary>
        /// 原始图像数据导出参数
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct raw_to_file_param_t
        {
            /// <summary>
            /// 像素格式编码
            /// </summary>
            public uint pixelfmt;

            /// <summary>
            /// 指向原始图像数据内存块的指针
            /// </summary>
            public nint p_data;
            /// <summary>
            /// 图像数据字节数
            /// </summary>
            public ulong data_len;
            /// <summary>
            /// 图像宽度，单位像素
            /// </summary>
            public uint width;
            /// <summary>
            /// 图像高度，单位像素
            /// </summary>
            public uint height;
            /// <summary>
            /// 目标文件类型
            /// </summary>
            public uint conv_file_type;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] reserve; //64个字节预留
        }


        /// <summary>
        /// 初始化采集库，创建全局资源与内部状态。
        /// </summary>
        /// <returns>
        /// <para>返回 <c>true</c> 表示初始化成功；<c>false</c> 表示初始化失败。</para>
        /// </returns>
        /// <remarks>
        /// 在调用任何采集、设备/接口创建、参数设置等函数前必须先调用本方法。对应的清理函数为 <see cref="scap_done"/>。
        /// </remarks>
        /// <example>
        /// <code>
        /// if (!CEasyCapS.scap_init()) throw new InvalidOperationException("Init failed");
        /// // ... 使用库
        /// CEasyCapS.scap_done();
        /// </code>
        /// </example>
        /// <exception cref="DllNotFoundException">本机未找到或无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">DLL 中缺少入口 <c>scap_init</c>。</exception>
        /// <exception cref="SEHException">底层库初始化过程中抛出结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_init();


        /// <summary>
        /// 反初始化采集库，释放全局资源。
        /// </summary>
        /// <remarks>
        /// 当所有采集句柄与设备/接口句柄均已关闭后调用本方法，以完成库的资源回收与内部状态清理。
        /// </remarks>
        /// <exception cref="DllNotFoundException">本机未找到或无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">DLL 中缺少入口 <c>scap_done</c>。</exception>
        /// <exception cref="SEHException">底层库释放过程中抛出结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern void scap_done();

        /// <summary>
        /// 按板卡索引创建采集句柄（接口层）。
        /// </summary>
        /// <param name="card_index">采集卡索引（必填）。取值为 0 基索引，范围在已检测到的接口数量内。</param>
        /// <returns>
        /// <para>返回非零 <see cref="nint"/> 表示有效采集句柄；零指针表示创建失败。</para>
        /// </returns>
        /// <remarks>
        /// 创建的句柄用于后续参数设置、采集与信息查询。必要前置条件：已调用 <see cref="scap_init"/>。
        /// </remarks>
        /// <example>
        /// <code>
        /// IntPtr hCap = CEasyCapS.scap_create_by_card(0);
        /// if (hCap == IntPtr.Zero) throw new InvalidOperationException("Create by card failed");
        /// </code>
        /// </example>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_create_by_card</c>。</exception>
        /// <exception cref="SEHException">底层创建过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern nint scap_create_by_card(uint card_index);


        /// <summary>
        /// 关闭按板卡创建的采集句柄。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。必须为通过 <see cref="scap_create_by_card"/> 创建的非空句柄。</param>
        /// <returns><c>true</c> 表示关闭成功；<c>false</c> 表示关闭失败或句柄无效。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_close_by_card</c>。</exception>
        /// <exception cref="SEHException">底层关闭过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_close_by_card(nint h_cap);

        /// <summary>
        /// 按指定层级从配置文件批量加载参数（如接口/设备/相机层）。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。由创建函数返回的有效句柄。</param>
        /// <param name="cap_level">参数作用域（必填）。取值为 <see cref="scap_level"/>，决定特性应用的层级。</param>
        /// <param name="config_file">配置文件路径（必填）。应为存在且可读的文件路径。</param>
        /// <returns><c>true</c> 表示加载成功；<c>false</c> 表示加载失败。</returns>
        /// <remarks>
        /// 配置文件格式与支持的键值由底层库与相机 GenApi 定义。加载失败时可配合 <see cref="scap_get_last_error"/> 与 <see cref="scap_get_last_error_info"/> 获取原因。
        /// </remarks>
        /// <example>
        /// <code>
        /// bool ok = CEasyCapS.scap_set_param_by_file(hCap, CEasyCapS.scap_level.scap_camera, @"C:\\cfg\\cam.xml");
        /// </code>
        /// </example>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_set_param_by_file</c>。</exception>
        /// <exception cref="SEHException">底层解析或应用参数时发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_param_by_file(nint h_cap, scap_level cap_level, string config_file);


        /// <summary>
        /// 帧数据回调委托，用于接收抓流过程中到达的缓冲与数据指针。
        /// </summary>
        /// <param name="p_cb_contex">回调上下文（可选）。由 <see cref="scap_start_capture"/> 传入，便于在回调中访问用户状态。</param>
        /// <param name="h_buf">缓冲句柄（必填）。表示当前帧所属的底层缓冲对象，处理完成后需通过 <see cref="scap_back_buffer"/> 归还。</param>
        /// <param name="p_base">数据基地址（必填）。非托管内存指针，指向帧数据的起始地址。</param>
        /// <param name="size">数据长度（必填）。单位：字节，对应本帧有效负载大小。</param>
        /// <remarks>
        /// 回调可能在采集线程或驱动线程上下文触发，应避免耗时操作；必要时将数据拷贝到托管缓冲并尽快归还 <paramref name="h_buf"/>。
        /// </remarks>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void scap_callback(nint p_cb_contex, nint h_buf, nint p_base, ulong size);

        /// <summary>
        /// 以回调方式启动采集流。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。有效的接口/设备采集句柄。</param>
        /// <param name="frame_cb">回调委托（必填）。用于接收每帧数据的回调。</param>
        /// <param name="p_cb_context">回调上下文（可选）。将原样传回给回调，便于携带用户状态。</param>
        /// <param name="buf_count">缓冲数量（必填）。取值 ≥ 1，建议不小于 <see cref="cxp_ds_info.announce_min"/> 以保证稳定性。</param>
        /// <param name="cap_count">采集帧数（可选）。>0 表示最大采集帧数；如为 0，则（若底层支持）表示持续采集直到显式停止。</param>
        /// <param name="with_control">是否包含控制（必填）。<c>true</c> 表示同时启用控制通道以便设置/查询特性。</param>
        /// <returns><c>true</c> 表示启动成功；<c>false</c> 表示启动失败。</returns>
        /// <remarks>
        /// 启动后，底层将周期性调用 <see cref="scap_callback"/> 传递帧数据；应用处理完成后必须调用 <see cref="scap_back_buffer"/> 归还缓冲以避免队列耗尽。
        /// </remarks>
        /// <example>
        /// <code>
        /// CEasyCapS.scap_callback cb = (ctx, hbuf, pbase, size) =>
        /// {
        ///     // 读取数据，处理...
        ///     CEasyCapS.scap_back_buffer(hCap, hbuf);
        /// };
        /// bool ok = CEasyCapS.scap_start_capture(hCap, cb, IntPtr.Zero, 8, 0, true);
        /// </code>
        /// </example>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_start_capture</c>。</exception>
        /// <exception cref="SEHException">底层抓流启动过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_start_capture(nint h_cap, scap_callback frame_cb, nint p_cb_context, uint buf_count, ulong cap_count, bool with_control);

        /// <summary>
        /// 归还已处理的缓冲到缓冲队列，以供后续采集复用。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="h_buf">缓冲句柄（必填）。为回调或轮询获取到的缓冲。</param>
        /// <returns><c>true</c> 表示归还成功；<c>false</c> 表示归还失败或句柄无效。</returns>
        /// <remarks>
        /// 每帧处理完成后都应归还缓冲，否则队列耗尽将导致采集阻塞或失败。
        /// </remarks>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_back_buffer</c>。</exception>
        /// <exception cref="SEHException">归还过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_back_buffer(nint h_cap, nint h_buf);

        /// <summary>
        /// 停止以回调方式进行的采集。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <returns><c>true</c> 表示停止成功；<c>false</c> 表示停止失败或句柄无效。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_stop_capture</c>。</exception>
        /// <exception cref="SEHException">停止过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_stop_capture(nint h_cap);

        /// <summary>
        /// 初始化库日志输出（日志目录与输出级别）。
        /// </summary>
        /// <param name="log_folder">日志目录（必填）。应为存在且可写目录。</param>
        /// <param name="log_level">日志级别（必填）。取值参见 <see cref="scap_log_level"/>。</param>
        /// <returns><c>true</c> 表示初始化成功；<c>false</c> 表示初始化失败。</returns>
        /// <example>
        /// <code>
        /// CEasyCapS.scap_init_log(@"D:\\logs", CEasyCapS.scap_log_level.scap_info);
        /// </code>
        /// </example>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_init_log</c>。</exception>
        /// <exception cref="SEHException">底层日志模块初始化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_init_log(string log_folder, scap_log_level log_level);


        /// <summary>
        /// 设置字符串类型的特性（如像素格式名、模式字符串等）。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="cap_level">特性层级（必填）。<see cref="scap_level"/>。</param>
        /// <param name="pFeature">特性名称（必填）。通常为相机 GenApi 节点名或库定义的键。</param>
        /// <param name="pStr">设置值（必填）。非空字符串，取值范围由特性定义决定。</param>
        /// <returns><c>true</c> 表示设置成功；<c>false</c> 表示设置失败或不可写。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_set_string</c>。</exception>
        /// <exception cref="SEHException">底层设置过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_string(nint h_cap, scap_level cap_level, string pFeature, string pStr);

        /// <summary>
        /// 执行命令型特性（Command 类型），例如触发一次动作等。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="cap_level">特性层级（必填）。</param>
        /// <param name="pFeature">特性名称（必填）。</param>
        /// <returns><c>true</c> 表示执行成功；<c>false</c> 表示执行失败或命令不可用。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_set_command</c>。</exception>
        /// <exception cref="SEHException">底层执行过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_command(nint h_cap, scap_level cap_level, string pFeature);

        /// <summary>
        /// 设置整型特性（如宽/高、ROI 偏移、曝光时间等整型参数）。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="cap_level">特性层级（必填）。</param>
        /// <param name="pFeature">特性名称（必填）。</param>
        /// <param name="iValue">整型值（必填）。具体范围由相机/库定义，典型要求：非负，且不超过设备能力。</param>
        /// <returns><c>true</c> 表示设置成功；<c>false</c> 表示设置失败或越界。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_set_integer</c>。</exception>
        /// <exception cref="SEHException">底层设置过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_integer(nint h_cap, scap_level cap_level, string pFeature, long iValue);

        /// <summary>
        /// 设置浮点型特性（如曝光时间、增益、白平衡比例等）。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="cap_level">特性层级（必填）。</param>
        /// <param name="pFeature">特性名称（必填）。</param>
        /// <param name="fValue">浮点值（必填）。具体范围由相机/库定义，典型要求：非负。</param>
        /// <returns><c>true</c> 表示设置成功；<c>false</c> 表示设置失败或越界。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_set_float</c>。</exception>
        /// <exception cref="SEHException">底层设置过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_float(nint h_cap, scap_level cap_level, string pFeature, double fValue);

        /// <summary>
        /// 获取最近一次操作的错误码（整型）。
        /// </summary>
        /// <param name="h_cap">采集句柄（可选）。若为全局错误可允许传入空句柄，具体视库实现而定。</param>
        /// <returns>返回整型错误码；为 0 或库定义的“无错误”值表示成功。</returns>
        /// <remarks>
        /// 建议结合 <see cref="scap_get_last_error_info"/> 获取文本详细信息。
        /// </remarks>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_get_last_error</c>。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int scap_get_last_error(nint h_cap);

        /// <summary>
        /// 获取最近一次错误的文本信息。
        /// </summary>
        /// <param name="sErrText">错误文本缓冲（必填）。应预先分配合适容量。</param>
        /// <param name="size">缓冲长度（必填）。单位：字节/字符数（视实现），传入当前缓冲容量，返回实际写入或所需长度。</param>
        /// <returns>返回写入的字符数或库定义的状态码。</returns>
        /// <remarks>
        /// 若容量不足，可能返回所需长度；可据此扩容后重试。请确保 <paramref name="sErrText"/> 的容量不小于 <paramref name="size"/>。
        /// </remarks>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_get_last_error_info</c>。</exception>
        /// <exception cref="AccessViolationException">底层写入越界导致的访问冲突。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int scap_get_last_error_info(StringBuilder sErrText, ref ulong size);

        /// <summary>
        /// 获取相机的标准特征信息与可写配置项摘要。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="p_camera_info">输出结构（必填）。函数成功时填充相机厂商、型号、序列号、宽/高、像素格式等。</param>
        /// <param name="fast_mode">快速模式（可选，默认 <c>true</c>）。<c>true</c> 时可能跳过部分非关键或耗时节点。</param>
        /// <returns><c>true</c> 表示查询成功；<c>false</c> 表示查询失败。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_get_camera_info</c>。</exception>
        /// <exception cref="SEHException">底层读取过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_camera_info(nint h_cap, ref cxp_std_features p_camera_info, bool fast_mode = true);

        /// <summary>
        /// 获取当前数据流状态信息（缓冲队列、抓流状态、负载大小等）。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="p_ds_info">输出结构（必填）。包含 <see cref="cxp_ds_info.num_announced"/>, <see cref="cxp_ds_info.num_queued"/>, <see cref="cxp_ds_info.payload_size"/>, <see cref="cxp_ds_info.announce_min"/> 等。</param>
        /// <param name="fast_mode">快速模式（可选，默认 <c>true</c>）。</param>
        /// <returns><c>true</c> 表示查询成功；<c>false</c> 表示查询失败。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_get_data_stream_info</c>。</exception>
        /// <exception cref="SEHException">底层读取过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_data_stream_info(nint h_cap, ref cxp_ds_info p_ds_info, bool fast_mode = true);

        /// <summary>
        /// 获取缓冲（帧）相关信息（宽/高、大小、像素格式、数据指针等）。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="h_buf">缓冲句柄（必填）。</param>
        /// <param name="buf_info">输出结构（必填）。</param>
        /// <param name="fast_mode">快速模式（可选，默认 <c>true</c>）。</param>
        /// <returns><c>true</c> 表示查询成功；<c>false</c> 表示查询失败。</returns>
        /// <remarks>
        /// 返回的 <see cref="cxp_buf_info.p_base"/> 为非托管指针，应按 <see cref="cxp_buf_info.format"/>/<see cref="cxp_buf_info.width"/>/<see cref="cxp_buf_info.height"/> 解释字节内容。
        /// </remarks>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_get_buf_info</c>。</exception>
        /// <exception cref="SEHException">底层读取过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_buf_info(nint h_cap, nint h_buf, ref cxp_buf_info buf_info, bool fast_mode = true);

        /// <summary>
        /// 创建板卡（接口）句柄，用于后续按相机索引创建设备句柄。
        /// </summary>
        /// <param name="card_index">采集卡索引（必填）。0 基索引。</param>
        /// <returns>返回非零句柄表示成功；零指针表示失败。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_create_card</c>。</exception>
        /// <exception cref="SEHException">底层创建过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern nint scap_create_card(uint card_index);

        /// <summary>
        /// 按相机索引在指定板卡下创建设备采集句柄。
        /// </summary>
        /// <param name="h_card">板卡句柄（必填）。由 <see cref="scap_create_card"/> 返回。</param>
        /// <param name="camera_index">相机索引（必填）。0 基索引，在该板卡已检测到的设备数量范围内。</param>
        /// <returns>返回非零句柄表示成功；零指针表示失败。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_create_by_camera</c>。</exception>
        /// <exception cref="SEHException">底层创建过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern nint scap_create_by_camera(nint h_card, uint camera_index);

        /// <summary>
        /// 关闭按相机创建的设备采集句柄。
        /// </summary>
        /// <param name="h_cap">设备采集句柄（必填）。</param>
        /// <returns><c>true</c> 表示关闭成功；<c>false</c> 表示失败或句柄无效。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_close_by_camera</c>。</exception>
        /// <exception cref="SEHException">底层关闭过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_close_by_camera(nint h_cap);

        /// <summary>
        /// 关闭板卡（接口）句柄。
        /// </summary>
        /// <param name="h_cap">板卡句柄（必填）。</param>
        /// <returns><c>true</c> 表示关闭成功；<c>false</c> 表示失败或句柄无效。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_close_card</c>。</exception>
        /// <exception cref="SEHException">底层关闭过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_close_card(nint h_cap);

        /// <summary>
        /// 读取字符串类型特性值。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="cap_level">特性层级（必填）。</param>
        /// <param name="pFeature">特性名称（必填）。</param>
        /// <param name="pStr">输出字符串缓冲（必填）。应预先分配足够容量。</param>
        /// <param name="piSize">缓冲长度（必填）。传入当前容量，返回实际写入或所需长度。</param>
        /// <returns><c>true</c> 表示读取成功；<c>false</c> 表示读取失败或特性不可读。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_get_string</c>。</exception>
        /// <exception cref="AccessViolationException">底层写入越界导致的访问冲突。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_string(nint h_cap, scap_level cap_level, string pFeature, StringBuilder pStr, ref ulong piSize);

        /// <summary>
        /// 读取整型特性值。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="cap_level">特性层级（必填）。</param>
        /// <param name="pFeature">特性名称（必填）。</param>
        /// <param name="piValue">输出整型值（必填）。</param>
        /// <returns><c>true</c> 表示读取成功；<c>false</c> 表示读取失败或特性不可读。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_get_integer</c>。</exception>
        /// <exception cref="SEHException">底层读取过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_integer(nint h_cap, scap_level cap_level, string pFeature, ref long piValue);

        /// <summary>
        /// 读取浮点型特性值。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="cap_level">特性层级（必填）。</param>
        /// <param name="pFeature">特性名称（必填）。</param>
        /// <param name="piValue">输出浮点值（必填）。</param>
        /// <returns><c>true</c> 表示读取成功；<c>false</c> 表示读取失败或特性不可读。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_get_float</c>。</exception>
        /// <exception cref="SEHException">底层读取过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_float(nint h_cap, scap_level cap_level, string pFeature, ref double piValue);

        /// <summary>
        /// 将原始图像数据转换并导出为指定类型文件（RAW/TIFF/MIM/BMP 等）。
        /// </summary>
        /// <param name="conv_param">转换参数（必填）。需正确设置像素格式、宽高、数据指针与数据长度、目标文件类型。</param>
        /// <param name="output_filename">输出文件路径（必填）。应为可写路径，扩展名与目标类型匹配。</param>
        /// <returns>返回状态码（库定义）。0 或正值通常表示成功。</returns>
        /// <example>
        /// <code>
        /// var param = new CEasyCapS.raw_to_file_param_t
        /// {
        ///     pixelfmt = (uint)CEasyCapS.raw_pixelfmt_t.r_mono8,
        ///     p_data = pBase,
        ///     data_len = bufSize,
        ///     width = (uint)width,
        ///     height = (uint)height,
        ///     conv_file_type = (uint)CEasyCapS.conv_file_type_t.conv_tiff
        /// };
        /// int rc = CEasyCapS.mw_conv_raw_to_file(ref param, @"D:\\frame.tiff");
        /// </code>
        /// </example>
        /// <exception cref="DllNotFoundException">无法加载 <c>mw_base_converter.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>mw_conv_raw_to_file</c>。</exception>
        /// <exception cref="SEHException">底层转换过程中发生结构化异常。</exception>
        [DllImport("mw_base_converter.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int mw_conv_raw_to_file(ref raw_to_file_param_t conv_param, string output_filename);


        /// <summary>
        /// 以阻塞/轮询方式启动采集（不注册回调）。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="buf_count">缓冲数量（必填）。≥1，建议不小于 <see cref="cxp_ds_info.announce_min"/>。</param>
        /// <returns><c>true</c> 表示启动成功；<c>false</c> 表示失败。</returns>
        /// <remarks>
        /// 启动后可通过 <see cref="scap_get_buf"/> 主动获取缓冲并在处理后调用 <see cref="scap_back_buffer"/> 归还。
        /// </remarks>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_start</c>。</exception>
        /// <exception cref="SEHException">底层抓流启动过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_start(nint h_cap, uint buf_count);

        /// <summary>
        /// 停止以阻塞/轮询方式进行的采集。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <returns><c>true</c> 表示停止成功；<c>false</c> 表示失败或句柄无效。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_stop</c>。</exception>
        /// <exception cref="SEHException">停止过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_stop(nint h_cap);

        /// <summary>
        /// 设置采集回调相关的参数（例如超时时间等）。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="p_cb_param">回调控制参数（必填）。例如 <see cref="cxp_callback_param.i_timeout"/>，单位毫秒。</param>
        /// <returns><c>true</c> 表示设置成功；<c>false</c> 表示失败。</returns>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_set_callback_param</c>。</exception>
        /// <exception cref="SEHException">设置过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_callback_param(nint h_cap, ref cxp_callback_param p_cb_param);

        /// <summary>
        /// 在阻塞/轮询模式下获取一帧缓冲。
        /// </summary>
        /// <param name="h_cap">采集句柄（必填）。</param>
        /// <param name="i_timeout">超时时间（必填）。单位毫秒：0 表示立即返回，>0 表示阻塞等待。</param>
        /// <param name="p_hbuf">输出缓冲句柄（必填）。成功时返回有效缓冲。</param>
        /// <param name="pp_base">输出数据基地址（必填）。非托管指针。</param>
        /// <param name="p_buf_size">输出数据长度（必填）。单位字节。</param>
        /// <returns><c>true</c> 表示获取成功；<c>false</c> 表示超时或失败。</returns>
        /// <remarks>
        /// 处理完数据后应调用 <see cref="scap_back_buffer"/> 归还缓冲以维持队列循环。
        /// </remarks>
        /// <example>
        /// <code>
        /// IntPtr hbuf = IntPtr.Zero, pbase = IntPtr.Zero; ulong size = 0;
        /// if (CEasyCapS.scap_get_buf(hCap, 1000, ref hbuf, ref pbase, ref size))
        /// {
        ///     // 处理 pbase/size...
        ///     CEasyCapS.scap_back_buffer(hCap, hbuf);
        /// }
        /// </code>
        /// </example>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_get_buf</c>。</exception>
        /// <exception cref="SEHException">获取过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_buf(nint h_cap, ulong i_timeout, ref nint p_hbuf, ref nint pp_base, ref ulong p_buf_size);

        /// <summary>
        /// 在打开板卡前，读取接口层信息（预读取）。
        /// </summary>
        /// <param name="card_index">采集卡索引（必填）。0 基索引。</param>
        /// <param name="p_pre_if_info">输出接口信息结构（必填）。</param>
        /// <returns><c>true</c> 表示读取成功；<c>false</c> 表示失败。</returns>
        /// <remarks>
        /// 典型流程：预读取接口信息以决定是否可用以及链路模式，再进行句柄创建与采集启动。
        /// </remarks>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_preread_card_info</c>。</exception>
        /// <exception cref="SEHException">读取过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_preread_card_info(uint card_index, ref gentl_if_info p_pre_if_info);

        /// <summary>
        /// 在打开设备前，读取设备层信息（预读取）。
        /// </summary>
        /// <param name="h_card">板卡句柄（必填）。</param>
        /// <param name="dev_index">设备索引（必填）。0 基索引。</param>
        /// <param name="p_pre_dev_info">输出设备信息结构（必填）。</param>
        /// <returns><c>true</c> 表示读取成功；<c>false</c> 表示失败。</returns>
        /// <remarks>
        /// 可用于在创建设备句柄前确认链路状态、设备型号与访问权限等。
        /// </remarks>
        /// <exception cref="DllNotFoundException">无法加载 <c>CEasyCapS.dll</c>。</exception>
        /// <exception cref="EntryPointNotFoundException">缺少入口 <c>scap_preread_device_info</c>。</exception>
        /// <exception cref="SEHException">读取过程中发生结构化异常。</exception>
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_preread_device_info(nint h_card, uint dev_index, ref gentl_dev_info p_pre_dev_info);
    }
}
