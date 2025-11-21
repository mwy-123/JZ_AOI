using System;
using System.CodeDom;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class SocketServerHelper
    {
        public Socket? ServerSocket { get; set; }
        public Socket? ClientSocket { get; set; }

        private readonly int Port = 13000;
    

       private byte[] buffer = new byte[1024];

        public Action<SocketServerHelper>? HandleAcceptMessage { get; set; }

        public Action<byte[], SocketServerHelper>? HandleReceiveMessage { get; set; }

        public Action<byte[], SocketServerHelper>? HandleSendMessage { get; set; }

        public Action<Exception>? HandleException { get; set; }

        public void Start()
        {
            ServerSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            ServerSocket.Bind(new IPEndPoint(IPAddress.Any, Port));
            ServerSocket.Listen(10);

           Debug.WriteLine("Server started, waiting for connections...");

            ServerSocket.BeginAccept(AcceptCallback, null);
        }

        private void AcceptCallback(IAsyncResult ar)
        {
            ClientSocket = ServerSocket!.EndAccept(ar);
            Console.WriteLine("Client connected: " + ClientSocket.RemoteEndPoint);
            Task.Run(() =>
            {
                HandleAcceptMessage?.Invoke(this);
            });
           

            // 开始接收数据          
            ClientSocket.BeginReceive(buffer, 0, buffer.Length, SocketFlags.None, ReceiveCallback, ClientSocket);

            // 继续接受其他客户端连接
            ServerSocket.BeginAccept(AcceptCallback, null);
        }

        private void ReceiveCallback(IAsyncResult ar)
        {
            ClientSocket = (Socket)ar.AsyncState!;    
            try
            {
                int bytesRead = ClientSocket.EndReceive(ar);
                if(bytesRead>0)
                {
                    byte[] recBytes = new byte[bytesRead];
                    Array.Copy(buffer, 0, recBytes, 0, bytesRead);
                    // 继续接收数据
                    ClientSocket.BeginReceive(buffer, 0, buffer.Length, SocketFlags.None, ReceiveCallback, ClientSocket);
                    Task.Run(() =>
                    {
                        HandleReceiveMessage?.Invoke(recBytes, this);
                    });

                }                
                else
                {
                    // 客户端断开连接
                    Console.WriteLine("Client disconnected: " + ClientSocket.RemoteEndPoint);
                    ClientSocket.Close();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                ClientSocket.Close();
            }
        }


        public void SendBytes(byte[] bytes)
        {
            try
            {
                ClientSocket!.BeginSend(bytes, 0, bytes.Length, SocketFlags.None, asyncResult =>
                {
                    try
                    {
                        int length = ClientSocket.EndSend(asyncResult);
                        Task.Run(() =>
                        {
                            HandleSendMessage?.Invoke(bytes, this);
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

        public void SendString(string msgStr)
        {
            SendBytes(Encoding.ASCII.GetBytes(msgStr));
        }
        public void Close()
        {
            try
            {
               
                ServerSocket?.Disconnect(false);
                ClientSocket?.Close();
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
                ServerSocket?.Dispose();
                ClientSocket?.Dispose();
                GC.Collect();
            }
        }

    }

}
