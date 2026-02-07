
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.EFEMSimulator.Model;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Interop;



namespace JZNB.AOI.EFEMSimulator.Global
{
    public class EFEMMessageCenter : IDisposable
    {
        public string ModuleName { get; set; } = "Simu";
        public SocketServerHelper? Server { get; set; }

        private static object locker = new object();

        private static EFEMMessageCenter instance = null;
        public static EFEMMessageCenter Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (locker)
                    {
                        if (instance == null)
                        {
                            instance = new EFEMMessageCenter();
                        }
                    }
                }

                return instance;

            }
        }

        public void Init()
        {
            Server = new SocketServerHelper();
            Server.HandleAcceptMessage = new Action<SocketServerHelper>(HandleAcceptMessage);
            Server.HandleReceiveMessage = new Action<byte[], SocketServerHelper>(HandleReceiveMessage);
            Server.HandleSendMessage = new Action<byte[], SocketServerHelper>(HandleSendMessage);
            Server.HandleException = new Action<Exception>(HandleException);
            Server.Start();
        }

        private void HandleException(Exception exception)
        {
            LogService.Instance.SimuError($"{exception}", ModuleName);
        }

        private void HandleSendMessage(byte[] bytes, SocketServerHelper helper)
        {
            LogService.Instance.SimuInfo("Write finished", ModuleName);
        }

        private void HandleReceiveMessage(byte[] bytes, SocketServerHelper helper)
        {
            var message = Encoding.UTF8.GetString(bytes, 0, bytes.Length);

            
            if(GlobalData.EFEM.Brand == eEFEMBrand.FCD.ToString())
            {
                ProcessCommand_FCD(message);
            }
            else
            {
                ProcessCommand_ST(message);
            }
           
        }

        private void HandleAcceptMessage(SocketServerHelper helper)
        {
           
            LogService.Instance.SimuInfo($"EFEM Brand is {GlobalData.EFEM.Brand}", ModuleName);
            LogService.Instance.SimuInfo("Client connected: " + helper.ClientSocket!.RemoteEndPoint, ModuleName);
            string str = "INF:READY/COMM;\r";

            WeakReferenceMessenger.Default.Send(new CommandInfo()
            {
                DateTime = DateTime.Now,
                Direction = eDirection.SEND,
                Command = str
            });
            Write(str);
        }




        public void Write(string message)
        {
            try
            {
                LogService.Instance.SimuInfo($"{MethodBase.GetCurrentMethod()?.Name} start", ModuleName);
                Thread.Sleep(1000);
                Server?.SendString(message);
            }
            catch (Exception ex)
            {
                LogService.Instance.SimuError($"{ex}", ModuleName);
            }
            LogService.Instance.SimuInfo($"{MethodBase.GetCurrentMethod()?.Name} finished", ModuleName);
        }



        private void ProcessCommand_FCD(string msg)
        {
            WeakReferenceMessenger.Default.Send(new CommandInfo()
            {
                DateTime = DateTime.Now,
                Direction = eDirection.RECV,
                Command = msg
            });
            if (msg.StartsWith("INF:"))
            {
                var response = msg.Replace("INF:", "ACK:");
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("MOV:"))
            {
                var response = msg.Replace("MOV:", "INF:");
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("SET:"))
            {
                var response = msg.Replace("SET:", "INF:");
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("GET:MAPDT/LP1"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/EEPPPPPPPPPPPPPPPPPPPPPPP;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

                response = msg.Replace("GET:", "EVT:").Trim(new char[] { '\r', '\n', ';' }) + "/EEPPPPPPPPPPPPPPPPPPPPPPP;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("GET:MAPDT/LP2"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/EEEEPPPPPPPPPPPPPPPPPPPPP;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

                response = msg.Replace("GET:", "EVT:").Trim(new char[] { '\r', '\n', ';' }) + "/EEEEPPPPPPPPPPPPPPPPPPPPP;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);


            }
            else if (msg.StartsWith("GET:MAPDT/WTR"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/EE/;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

                response = msg.Replace("GET:", "EVT:").Trim(new char[] { '\r', '\n', ';' }) + "/EE/;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);


            }
            else if (msg.StartsWith("GET:MAPDT/ALIGNER"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/E/;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

                response = msg.Replace("GET:", "EVT:").Trim(new char[] { '\r', '\n', ';' }) + "/E/;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);


            }
            else if (msg.StartsWith("GET:CSTID/LP1"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/AAAAAA;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("GET:CSTID/LP2"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/BBBBB;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }

            else if (msg.StartsWith("GET:MODE"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + ";\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }

            else if (msg.StartsWith("GET:STATE/LP1"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/NORMAL/IDLE/EMPTY/CLOSED;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("GET:STATE/LP2"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/NORMAL/IDLE/PRESENT/CLOSED;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }


        }

        private void ProcessCommand_ST(string msg)
        {
            WeakReferenceMessenger.Default.Send(new CommandInfo()
            {
                DateTime = DateTime.Now,
                Direction = eDirection.RECV,
                Command = msg
            });
            if (msg.StartsWith("INF:"))
            {
                var response = msg.Replace("INF:", "ACK:");
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("MOV:"))
            {
                var response = msg.Replace("MOV:", "INF:");
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("SET:"))
            {
                var response = msg.Replace("SET:", "ACK:");
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("GET:MAPDT/P1"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/0011111111111111111111111;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

                response = msg.Replace("GET:", "EVT:").Trim(new char[] { '\r', '\n', ';' }) + "/0011111111111111111111111;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("GET:MAPDT/P2"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/0000111111111111111111111;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

                response = msg.Replace("GET:", "EVT:").Trim(new char[] { '\r', '\n', ';' }) + "/0000111111111111111111111;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);


            }
            else if (msg.StartsWith("GET:CSTID/P1"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/AAAAAA;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("GET:CSTID/P2"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/BBBBB;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }
            else if (msg.StartsWith("GET:STATE/TRACK"))
            {
                var response = msg.Replace("GET:", "INF:").Trim(new char[] { '\r', '\n', ';' }) + "/NONENONENONE;\r";
                WeakReferenceMessenger.Default.Send(new CommandInfo()
                {
                    DateTime = DateTime.Now,
                    Direction = eDirection.SEND,
                    Command = response
                });
                Write(response);

            }

        }

        public void Dispose()
        {
            Server.Close();
        }
    }


}
