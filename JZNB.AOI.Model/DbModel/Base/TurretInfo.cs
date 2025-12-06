using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{

    /// <summary>
    /// 物镜切换器参数信息
    /// </summary>
    public class TurretInfo : ObservableObject
    {
        /// <summary>
        /// 主键
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Index { get; set; } = 1;

        /// <summary>
        /// 端口号
        /// </summary>
        private int _Port = 1;

        [SugarColumn(IsNullable = false)]
        public int Port
        {
            get { return _Port; }
            set { SetProperty(ref _Port, value); }
        }
        /// <summary>
        /// 波特率
        /// </summary>
        private int _BaudRate = 115200;

        [SugarColumn(IsNullable = false)]
        public int BaudRate
        {
            get { return _BaudRate; }
            set { SetProperty(ref _BaudRate, value); }
        }

        /// <summary>
        /// 每个字节的标准数据位长度
        /// </summary>
        private int _DataBits = 8;

        [SugarColumn(IsNullable = false)]
        public int DataBits
        {
            get { return _DataBits; }
            set { SetProperty(ref _DataBits, value); }
        }

        /// <summary>
        /// 奇偶校验检查协议
        /// </summary>

        private Parity _Parity = Parity.Even;

        [SugarColumn(IsNullable = false)]
        public Parity Parity
        {
            get { return _Parity; }
            set { SetProperty(ref _Parity, value); }
        }


        /// <summary>
        /// 停止位
        /// </summary>
        private StopBits _StopBits = StopBits.One;

        [SugarColumn(IsNullable = false)]
        public StopBits StopBits
        {
            get { return _StopBits; }
            set { SetProperty(ref _StopBits, value); }
        }
        /// <summary>
        /// 指定流控制
        /// </summary>
        private Handshake _Handshake = Handshake.None;

        [SugarColumn(IsNullable = false)]
        public Handshake Handshake
        {
            get { return _Handshake; }
            set { SetProperty(ref _Handshake, value); }
        }
        /// <summary>
        /// 超时时间
        /// </summary>
        private int _TimeOut = 3000;

        [SugarColumn(IsNullable = false)]
        public int TimeOut
        {
            get { return _TimeOut; }
            set { SetProperty(ref _TimeOut, value); }
        }
        // <summary>
        /// 通讯地址
        /// </summary>
        private byte deviceAddress = 1;
        [SugarColumn(IsNullable = false)]
        public byte DeviceAddress
        {
            get { return deviceAddress; }
            set { SetProperty(ref _DataBits, value); }
        }
        // <summary>
        /// 缓冲区大小
        /// </summary>
        private int bufferSize = 4096;
        [SugarColumn(IsNullable = false)]
        public int BufferSize
        {
            get { return bufferSize; }
            set { SetProperty(ref _DataBits, value); }
        }
        // <summary>
        /// 命令分隔符
        /// </summary>
        private string _LineFlag = "CRLF";
        [SugarColumn(IsNullable = false)]
        public string LineFlag
        {
            get { return _LineFlag; }
            set { SetProperty(ref _LineFlag, value); }
        }


        /// <summary>
        /// 位置1
        /// </summary>
        private long _Pos1 = 0;
        [SugarColumn(IsNullable = false)]
        public long Pos1
        {
            get { return _Pos1; }
            set { SetProperty(ref _Pos1, value); }
        }
        /// <summary>
        /// 位置2
        /// </summary>
        private long _Pos2 = 0;
        [SugarColumn(IsNullable = false)]
        public long Pos2
        {
            get { return _Pos2; }
            set { SetProperty(ref _Pos2, value); }
        }
        /// <summary>
        /// 运行速度
        /// </summary>
        private double _RunVelocity = 600;
        [SugarColumn(IsNullable = false)]
        public double RunVelocity
        {
            get { return _RunVelocity; }
            set { SetProperty(ref _RunVelocity, value); }
        }

    }
}
