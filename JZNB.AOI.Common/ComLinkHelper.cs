using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class ComLinkHelper : IDisposable
    {
        #region 配置属性
        /// <summary>
        /// 串口号
        /// </summary>
        public int ComNo { get; }

        /// <summary>
        /// 波特率
        /// </summary>
        public int BaudRate { get; }

        /// <summary>
        /// 数据位
        /// </summary>
        public int DataBits { get; }

        /// <summary>
        /// 校验位
        /// </summary>
        public Parity Parity { get; }

        /// <summary>
        /// 停止位
        /// </summary>
        public StopBits StopBits { get; }

        /// <summary>
        /// 流控制
        /// </summary>
        public Handshake Handshake { get; }

        /// <summary>
        /// 超时时间,单位毫秒
        /// </summary>
        public int TimeoutMs { get; }

        /// <summary>
        /// 命令分隔符
        /// </summary>
        public string LineTerminator { get; private set; }
        #endregion

        #region 事件定义
        /// <summary>
        /// 状态变更委托
        /// </summary>
        public delegate void StateChangedHandler(ComLinkHelper com);

        /// <summary>
        /// 数据接收委托
        /// </summary>
        public delegate void DataReceivedHandler(byte[] data, int length);

        /// <summary>
        /// 错误发生委托
        /// </summary>
        public delegate void ErrorOccurredHandler(string errorMessage, Exception exception);

        /// <summary>
        /// 状态变更事件
        /// </summary>
        public event StateChangedHandler StateChanged;

        /// <summary>
        /// 数据接收事件
        /// </summary>
        public event DataReceivedHandler DataReceived;

        /// <summary>
        /// 错误发生事件
        /// </summary>
        public event ErrorOccurredHandler ErrorOccurred;
        #endregion

        #region 私有字段
        private SerialPort _serialPort;
        private readonly object _lockObject = new object();
        private bool _isDisposed = false;
        private bool _isAsyncReceiving = false;
        private bool _isTimeout = false;
        private readonly string _portName;
        #endregion

        #region 公共属性
        /// <summary>
        /// 串口是否打开
        /// </summary>
        public bool IsOpen => _serialPort?.IsOpen == true;

        /// <summary>
        /// 是否发生超时
        /// </summary>
        public bool IsTimeout => _isTimeout;

        /// <summary>
        /// 可读取的字节数
        /// </summary>
        public int BytesToRead => _serialPort?.BytesToRead ?? 0;

        /// <summary>
        /// 可写入的字节数
        /// </summary>
        public int BytesToWrite => _serialPort?.BytesToWrite ?? 0;
        #endregion

        #region 构造函数
        /// <summary>
        /// 构造函数
        /// </summary>
        public ComLinkHelper(int comNo, int baudRate = 9600, int dataBits = 8, Parity parity = Parity.None,
            StopBits stopBits = StopBits.One, Handshake handshake = Handshake.RequestToSendXOnXOff,
            int timeout = 3000, int bufferSize = 4096, string lineFlag = "CRLF")
        {
            ComNo = comNo;
            BaudRate = baudRate;
            DataBits = dataBits;
            TimeoutMs = timeout;
            _portName = $"COM{comNo}";

            Parity = parity;
            StopBits = stopBits;
            Handshake = handshake;
            LineTerminator = ParseLineTerminator(lineFlag);

            InitializeSerialPort(bufferSize);
        }

        #endregion

        #region 初始化方法
        private void InitializeSerialPort(int bufferSize)
        {
            _serialPort = new SerialPort
            {
                PortName = _portName,
                BaudRate = BaudRate,
                DataBits = DataBits,
                Parity = Parity,
                StopBits = StopBits,
                Handshake = Handshake,
                ReadTimeout = TimeoutMs,
                WriteTimeout = TimeoutMs,
                NewLine = LineTerminator,
                ReadBufferSize = bufferSize,
                WriteBufferSize = bufferSize,
                RtsEnable = true
            };

            _serialPort.ErrorReceived += OnSerialErrorReceived;
        }

        private string ParseLineTerminator(string lineFlag)
        {
            return lineFlag switch
            {
                "CRLF" => "\r\n",
                "CR" => "\r",
                "LF" => "\n",
                "ETX" => "\u0003",
                "无" or "" => "",
                _ => throw new ArgumentException($"无效的行结束符: {lineFlag}")
            };
        }
        #endregion

        #region 连接管理
        /// <summary>
        /// 打开串口
        /// </summary>
        public bool Open()
        {
            lock (_lockObject)
            {
                if (_isDisposed)
                    throw new ObjectDisposedException(nameof(ComLinkHelper));

                if (IsOpen)
                    return true;

                try
                {
                    _serialPort.Open();
                    _isTimeout = false;
                    ClearBuffers();
                    OnStateChanged();
                    return true;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Warn($"串口 {_portName} 打开失败: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>
        /// 关闭串口
        /// </summary>
        public void Close()
        {
            lock (_lockObject)
            {
                if (_isDisposed) return;

                try
                {
                    if (_isAsyncReceiving)
                    {
                        EndAsyncReceive();
                    }

                    _serialPort?.Close();
                    _isTimeout = false;
                    OnStateChanged();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"串口关闭失败: {ex.Message}");
                    OnErrorOccurred("关闭串口失败", ex);
                }
            }
        }

        /// <summary>
        /// 重新打开串口
        /// </summary>
        public bool Reopen()
        {
            lock (_lockObject)
            {
                Close();
                Thread.Sleep(100); // 给系统一些时间释放资源
                return Open();
            }
        }
        #endregion

        #region 数据发送
        /// <summary>
        /// 写入字节数据
        /// </summary>
        public bool Write(byte[] data, int offset = 0, int count = -1)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (_isDisposed)
                throw new ObjectDisposedException(nameof(ComLinkHelper));

            count = count == -1 ? data.Length : count;

            lock (_lockObject)
            {
                if (!IsOpen)
                {
                    OnErrorOccurred("串口未打开", null);
                    return false;
                }

                try
                {
                    _serialPort.Write(data, offset, count);
                    _serialPort.BaseStream.Flush();
                    return true;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred("数据发送失败", ex);
                    return false;
                }
            }
        }

        /// <summary>
        /// 写入字符串
        /// </summary>
        public bool Write(string text, Encoding encoding = null)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            encoding ??= Encoding.UTF8;
            var data = encoding.GetBytes(text);
            return Write(data);
        }

        /// <summary>
        /// 写入一行文本
        /// </summary>
        public bool WriteLine(string text)
        {
            lock (_lockObject)
            {
                if (!IsOpen)
                {
                    OnErrorOccurred("串口未打开", null);
                    return false;
                }

                try
                {
                    _serialPort.WriteLine(text);
                    return true;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred("写入行数据失败", ex);
                    return false;
                }
            }
        }
        #endregion

        #region 数据接收
        /// <summary>
        /// 读取数据
        /// </summary>
        public int Read(byte[] buffer, int offset, int count)
        {
            if (buffer == null)
                throw new ArgumentNullException(nameof(buffer));

            if (_isDisposed)
                throw new ObjectDisposedException(nameof(ComLinkHelper));

            _isTimeout = false;

            lock (_lockObject)
            {
                if (!IsOpen)
                {
                    OnErrorOccurred("串口未打开", null);
                    return 0;
                }

                try
                {
                    var startTime = DateTime.Now;
                    int totalRead = 0;

                    while (totalRead < count)
                    {
                        if ((DateTime.Now - startTime).TotalMilliseconds > TimeoutMs)
                        {
                            _isTimeout = true;
                            OnStateChanged();
                            break;
                        }

                        if (_serialPort.BytesToRead > 0)
                        {
                            int bytesToRead = Math.Min(count - totalRead, _serialPort.BytesToRead);
                            int bytesRead = _serialPort.Read(buffer, offset + totalRead, bytesToRead);
                            totalRead += bytesRead;
                        }
                        else
                        {
                            Thread.Sleep(1); // 避免CPU占用过高
                        }
                    }

                    return totalRead;
                }
                catch (TimeoutException)
                {
                    _isTimeout = true;
                    OnStateChanged();
                    return 0;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred("数据读取失败", ex);
                    return 0;
                }
            }
        }

        /// <summary>
        /// 读取单个字节
        /// </summary>
        public byte? ReadByte()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(ComLinkHelper));

            _isTimeout = false;

            lock (_lockObject)
            {
                if (!IsOpen)
                {
                    OnErrorOccurred("串口未打开", null);
                    return null;
                }

                try
                {
                    int value = _serialPort.ReadByte();
                    return value >= 0 ? (byte)value : (byte?)null;
                }
                catch (TimeoutException)
                {
                    _isTimeout = true;
                    OnStateChanged();
                    return null;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred("读取字节失败", ex);
                    return null;
                }
            }
        }

        /// <summary>
        /// 读取一行文本
        /// </summary>
        public string ReadLine()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(nameof(ComLinkHelper));

            _isTimeout = false;

            lock (_lockObject)
            {
                if (!IsOpen)
                {
                    OnErrorOccurred("串口未打开", null);
                    return string.Empty;
                }

                try
                {
                    string line = _serialPort.ReadLine();
                    Debug.WriteLine($"Receive from {_portName}: {line}");
                    return line;
                }
                catch (TimeoutException)
                {
                    _isTimeout = true;
                    OnStateChanged();
                    return string.Empty;
                }
                catch (Exception ex)
                {
                    OnErrorOccurred("读取行数据失败", ex);
                    return string.Empty;
                }
            }
        }
        #endregion

        #region 异步接收
        /// <summary>
        /// 开始异步接收
        /// </summary>
        public void BeginAsyncReceive()
        {
            lock (_lockObject)
            {
                if (_isDisposed)
                    throw new ObjectDisposedException(nameof(ComLinkHelper));

                if (!IsOpen)
                {
                    throw new InvalidOperationException("串口未打开");
                }

                if (!_isAsyncReceiving)
                {
                    _serialPort.DataReceived += OnDataReceived;
                    _isAsyncReceiving = true;
                }
            }
        }

        /// <summary>
        /// 结束异步接收
        /// </summary>
        public void EndAsyncReceive()
        {
            lock (_lockObject)
            {
                if (_isAsyncReceiving)
                {
                    _serialPort.DataReceived -= OnDataReceived;
                    _isAsyncReceiving = false;
                }
            }
        }

        private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            if (!_isAsyncReceiving || DataReceived == null)
                return;

            try
            {
                lock (_lockObject)
                {
                    if (!IsOpen) return;

                    int bytesToRead = _serialPort.BytesToRead;
                    if (bytesToRead > 0)
                    {
                        byte[] buffer = new byte[bytesToRead];
                        int bytesRead = _serialPort.Read(buffer, 0, bytesToRead);

                        // 在后台线程中触发事件，避免阻塞串口线程
                        Task.Run(() =>
                        {
                            DataReceived?.Invoke(buffer, bytesRead);
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred("异步数据接收失败", ex);
            }
        }
        #endregion

        #region 缓冲区管理
        /// <summary>
        /// 清除缓冲区
        /// </summary>
        public void ClearBuffers(bool clearInput = true, bool clearOutput = true)
        {
            lock (_lockObject)
            {
                if (!IsOpen) return;

                try
                {
                    if (clearInput)
                        _serialPort.DiscardInBuffer();

                    if (clearOutput)
                        _serialPort.DiscardOutBuffer();
                }
                catch (Exception ex)
                {
                    OnErrorOccurred("清除缓冲区失败", ex);
                }
            }
        }
        #endregion

        #region 事件触发
        private void OnStateChanged()
        {
            StateChanged?.Invoke(this);
        }

        private void OnErrorOccurred(string message, Exception exception)
        {
            ErrorOccurred?.Invoke(message, exception);
        }

        private void OnSerialErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            OnErrorOccurred($"串口错误: {e.EventType}", null);
        }
        #endregion

        #region IDisposable实现
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_isDisposed)
            {
                if (disposing)
                {
                    lock (_lockObject)
                    {
                        EndAsyncReceive();

                        _serialPort?.Dispose();
                        _serialPort = null;
                    }
                }

                _isDisposed = true;
            }
        }

        ~ComLinkHelper()
        {
            Dispose(false);
        }
        #endregion
    }
}

