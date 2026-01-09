using JZNB.AOI.Logging;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class SocketClientHelper
    {
        public string IP { get; set; } = "";

        public int Port { get; set; }

        public bool IsReceive { get; set; } = true;

        public Action<byte[], SocketClientHelper>? HandleReceiveMessage { get; set; }

        public Action<byte[], SocketClientHelper>? HandleSendMessage { get; set; }

        public Action<SocketClientHelper>? HandleClientConnected { get; set; }
        public Action<SocketClientHelper>? HandleClientClose { get; set; }

        public Action<Exception>? HandleException { get; set; }

        public SocketClientHelper()
        {

        }

        public SocketClientHelper(string ip, int port)
        {
            this.IP = ip;
            this.Port = port;
        }

        private Socket? _socket = null;


        public bool IsConnected
        {
            get
            {                
                try
                {
                    if (_socket == null)
                    {
                        return false;
                    }
                    bool res1 = _socket!.Poll(1000, SelectMode.SelectRead);
                    bool res2 = (_socket?.Available == 0);
                    if (res1 && res2)
                        return false;
                    else
                        return true;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Warn($"{MethodBase.GetCurrentMethod()?.Name}-{ex}");
                    return false;
                }
                
            }

        }


        public void StartReceiveMessage()
        {
            try
            {
                byte[] container = new byte[1024 * 1024 * 2];
                _socket!.BeginReceive(container, 0, container.Length, SocketFlags.None, asyncResult =>
                {
                    try
                    {
                        int length = _socket.EndReceive(asyncResult);

                        //马上进行下一轮接受，增加吞吐量
                        if (length > 0 && IsReceive && IsConnected)
                            StartReceiveMessage();

                        if (length > 0)
                        {
                            byte[] recBytes = new byte[length];
                            Array.Copy(container, 0, recBytes, 0, length);

                            //处理消息
                            Task.Run(() =>
                            {
                                HandleReceiveMessage?.Invoke(recBytes, this);
                            });
                        }
                        else
                            Close();
                    }
                    catch (Exception ex)
                    {
                        Task.Run(() =>
                        {
                            HandleException?.Invoke(ex);
                        });
                       
                        Close();
                    }
                }, null);
            }
            catch (Exception ex)
            {
                Task.Run(() =>
                {
                    HandleException?.Invoke(ex);
                });
                Close();
            }
        }


        public void Connect()
        {
            try
            {
                IsReceive = true;
                _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                IPAddress address = IPAddress.Parse(this.IP);
                IPEndPoint endpoint = new IPEndPoint(address, this.Port);
                _socket!.BeginConnect(endpoint, asyncResult =>
                {
                    try
                    {
                        _socket.EndConnect(asyncResult);
                        StartReceiveMessage();
                        Task.Run(() =>
                        {
                            HandleClientConnected?.Invoke(this);
                        });
                      
                    }
                    catch (Exception ex)
                    {
                        Task.Run(() =>
                        {
                            HandleException?.Invoke(ex);
                        });                 
                    }
                }, null);
            }
            catch (Exception ex)
            {
                Task.Run(() =>
                {
                    HandleException?.Invoke(ex);
                });
            }
        }

        public void SendBytes(byte[] bytes)
        {
            try
            {
                _socket!.BeginSend(bytes, 0, bytes.Length, SocketFlags.None, asyncResult =>
                {
                    try
                    {
                        int length = _socket.EndSend(asyncResult);
                        Task.Run(() =>
                        {
                            HandleSendMessage?.Invoke(bytes,this);
                        });
         
                    }
                    catch (Exception ex)
                    {
                        Task.Run(() =>
                        {
                            HandleException?.Invoke(ex);
                        });        
                    }
                }, null);
            }
            catch (Exception ex)
            {
                Task.Run(() =>
                {
                    HandleException?.Invoke(ex);
                });
                Connect();
            }
        }

        public void SendString(string msgStr)
        {
            SendBytes(Encoding.ASCII.GetBytes(msgStr));
        }

        public void Send(string msgStr, Encoding encoding)
        {
            SendBytes(encoding.GetBytes(msgStr));
        }

        public void Close()
        {
            try
            {
                IsReceive = false;
                _socket?.Disconnect(false);
                Task.Run(() =>
                {
                    HandleClientClose?.Invoke(this);
                });
            }
            catch (Exception ex)
            {
                Task.Run(() =>
                {
                    HandleException?.Invoke(ex);
                });
               
            }
            finally
            {
                _socket?.Dispose();
                GC.Collect();
            }
        }
    }
}
