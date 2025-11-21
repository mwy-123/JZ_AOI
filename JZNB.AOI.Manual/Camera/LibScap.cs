using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace WindowsFormsApp1
{
    public class LibScap
    {
        public enum scap_level
        {
            scap_interface,
            scap_device,
            scap_camera
        }

        public enum scap_log_level
        {
            scap_stop = 0,          //不写日志
            scap_debug = 1,         //写调试日志
            scap_info = 2,          //写正常日志
            scap_warning = 3,       //只写告警信息
            scap_error = 4,         //只写错误信息
            scap_all = 99           //所有信息都写日志
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct gentl_if_info
        {
            //GenTL标准参数，在链接接口前即可获取
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string if_id;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string if_display_name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string if_tltype;

            //自定义
            public UInt32 IfIndex;               //Pcie识别index号
            public Int64 MaxIfNum;               //最大卡数
            public UInt32 BoardIndex;            //卡硬件拨号号码(预留)
            public byte IsAvailable;        //是否可用
                                            //
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public byte[] reserve; //64个字节预留
        }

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
            public UInt32 AccessStatus;             //
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
            public string DeviceUserID;             //私有信息
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)]
            public string DeviceSerialNumber;       //产品号
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceVersion;            //版本
            public UInt64 TsFrequency;

            //自定义
            public UInt32 DevIndex;         //设备索引号
            public Int64 MaxDevNum;         //最大设备数
            public byte IsAvailable;        //当前设备链路是否链接相机
                                            //备用
            public UInt32 CxpLinkConfiguration;//CXP协议当前设备链路的链接模式
            public UInt32 CLLinkConfiguration;//CL协议当前设备链路的链接模式

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public byte[] reserve; //64个字节预留
        }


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
            public Int64 width;      //宽	
            public Int64 height;     //高
            public Int64 format;     //图像格式数值
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string format_str;   //图像格式，字符串版（兼容性强），如"Mono8" 对应的值，有的相机参照cxp标准，有的相机参照PFNC标准。直接使用名称兼容性强
            public Int64 offset_x;   //ROI OffsetX 偏移
            public Int64 offset_y;   //ROI OffsetY 偏移
                                     //...
        }
        public struct cxp_ds_info
        {
            public UInt64 num_announced;            //申明缓存数量
            public UInt64 num_queued;               //当前排队数量
            public UInt64 payload_size;             //实际出流一帧大小
            public byte is_grabbing;                //当前是否开启抓流
            public byte defines_payloadsize;        //厂家是否定义了payload_size, true则payload_size由生产者提供
            public UInt64 announce_min;             //用户需要申明缓存数量的最小值
        }
        public struct cxp_buf_info
        {
            public Int64 offset_x;
            public Int64 offset_y;
            public Int64 width;             //宽	
            public Int64 height;            //高           
            public Int64 format;            //图像格式数值

            //[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            //public string format_str;       //图像格式字符串
            //功能性
            public IntPtr p_base;           //数据指针
            public IntPtr p_private;        //私有指针
            public UInt64 buf_size;         //数据大小
            public UInt64 timestamp;        //时间戳
            public UInt64 frame_id;         //帧编号
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string tl_type;          //tl类型，目前是"CXP"
        }

        //回调控制信息
        public struct cxp_callback_param
        {
            public UInt64 i_timeout;
            //....
        }

        //具体值参考PFNC.h
        public enum raw_pixelfmt_t
        {
            r_mono8 = 0x01080001,
            r_mono10 = 0x01100003,
            r_mono12 = 0x01100005,
            r_bayer_rg8 = 0x01080009,
            r_bayer_rg10 = 0x0110000D,
            r_bayer_rg12 = 0x01100011,
        }

        public enum conv_file_type_t
        {
            conv_raw = 0,
            conv_tiff = 1,
            conv_mim = 2,
            conv_opencv_bmp = 3,
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct SequencerControlParam
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string SequencerMode;

            public long SequencerSetCount;
            public long SequencerSetSelector;
            public double SequencerExposureTime;
            public double SequencerGainRaw;

            public double SequencerBalanceRatio_R;
            public double SequencerBalanceRatio_G;
            public double SequencerBalanceRatio_B;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct raw_to_file_param_t
        {
            public UInt32 pixelfmt;
            public IntPtr p_data;
            public UInt64 data_len;
            public UInt32 width;
            public UInt32 height;
            public UInt32 conv_file_type;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] reserve; //64个字节预留
        }


        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_init();

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern void scap_done();

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr scap_create_by_card(UInt32 card_index);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_close_by_card(IntPtr h_cap);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_param_by_file(IntPtr h_cap, scap_level cap_level, string config_file);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void scap_callback(IntPtr p_cb_contex, IntPtr h_buf, IntPtr p_base, UInt64 size);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_start_capture(IntPtr h_cap, scap_callback frame_cb, IntPtr p_cb_context, UInt32 buf_count, UInt64 cap_count, bool with_control);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_back_buffer(IntPtr h_cap, IntPtr h_buf);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_stop_capture(IntPtr h_cap);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_init_log(string log_folder, scap_log_level log_level);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_string(IntPtr h_cap, scap_level cap_level, string pFeature, string pStr);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_command(IntPtr h_cap, scap_level cap_level, string pFeature);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_integer(IntPtr h_cap, scap_level cap_level, string pFeature, Int64 iValue);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_float(IntPtr h_cap, scap_level cap_level, string pFeature, double fValue);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int scap_get_last_error(IntPtr h_cap);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int scap_get_last_error_info(StringBuilder sErrText, ref UInt64 size);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_camera_info(IntPtr h_cap, ref cxp_std_features p_camera_info, bool fast_mode = true);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        //获取流信息
        public static extern bool scap_get_data_stream_info(IntPtr h_cap, ref cxp_ds_info p_ds_info, bool fast_mode = true);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        //获取buf相关信息(宽、高、大小、格式等)
        public static extern bool scap_get_buf_info(IntPtr h_cap, IntPtr h_buf, ref cxp_buf_info buf_info, bool fast_mode = true);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr scap_create_card(UInt32 card_index);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr scap_create_by_camera(IntPtr h_card, UInt32 camera_index);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_close_by_camera(IntPtr h_cap);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_close_card(IntPtr h_cap);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_string(IntPtr h_cap, scap_level cap_level, string pFeature, StringBuilder pStr, ref UInt64 piSize);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_integer(IntPtr h_cap, scap_level cap_level, string pFeature, ref Int64 piValue);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_float(IntPtr h_cap, scap_level cap_level, string pFeature, ref double piValue);

        [DllImport("mw_base_converter.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int mw_conv_raw_to_file(ref raw_to_file_param_t conv_param, string output_filename);


        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_start(IntPtr h_cap, UInt32 buf_count);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_stop(IntPtr h_cap);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_set_callback_param(IntPtr h_cap, ref cxp_callback_param p_cb_param);

        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_get_buf(IntPtr h_cap, UInt64 i_timeout, ref IntPtr p_hbuf, ref IntPtr pp_base, ref UInt64 p_buf_size);

        //Before open card， get card info
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_preread_card_info(UInt32 card_index, ref gentl_if_info p_pre_if_info);

        //Before open device， get device info
        [DllImport("CEasyCapS.dll", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool scap_preread_device_info(IntPtr h_card, UInt32 dev_index, ref gentl_dev_info p_pre_dev_info);
    }
}
