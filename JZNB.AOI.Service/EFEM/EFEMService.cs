using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using Microsoft.IdentityModel.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration.Internal;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Animation;

namespace JZNB.AOI.Service.EFEM
{
    public class EFEMService : IEfemService
    {

        public string ModuleName { get; set; } = "EFEM";

        private SocketClientHelper? Client { get; set; }

        #region bool_flag
        public bool IsLockLP1 { get; set; }
        public bool IsLockLP2 { get; set; }
        public bool IsUnLockLP1 { get; set; }
        public bool IsUnLockLP2 { get; set; }
        public bool IsDockLP1 { get; set; }
        public bool IsDockLP2 { get; set; }
        public bool IsUnDockLP1 { get; set; }
        public bool IsUnDockLP2 { get; set; }

        public bool IsGoToStage { get; set; }
        public bool IsSetAlignAngle { get; set; }
        public bool IsAckReady { get; set; }
        public bool IsOpenLP1 { get; set; }
        public bool IsCloseLP1 { get; set; }
        public bool IsOpenLP2 { get; set; }
        public bool IsCloseLP2 { get; set; }
        public bool IsHomeAll { get; set; }
        public bool IsPickFromLP1 { get; set; }
        public bool IsPickFromLP2 { get; set; }
        public bool IsPickFromAligner { get; set; }
        public bool IsPickFromStage { get; set; }
        public bool IsPickFromFlipper { get; set; }
        public bool IsPlaceToLP1 { get; set; }
        public bool IsPlaceToLP2 { get; set; }
        public bool IsPlaceToAligner { get; set; }

        public bool IsPlaceToStage { get; set; }
        public bool IsPlaceToFlipper { get; set; }

        public bool IsAlign { get; set; }
        public bool IsClearError { get; set; }

        public bool IsGetLP1Mapping { get; set; }
        public bool IsGetLP2Mapping { get; set; }


        public bool IsTrackState { get; set; }

        public bool IsGetLP1CarrierID { get; set; }
        public bool IsGetLP2CarrierID { get; set; }
        public bool IsSetEFEMMode { get; set; }
        public bool IsGetEFEMMode { get; set; }
        public bool IsSetFFUSpeed { get; set; }
        public bool IsARM1_Present { get; set; }
        public bool IsARM2_Present { get; set; }
        public bool IsAligner_Present { get; set; }

        public string LP1Mapping { get; set; } = "";
        public string LP2Mapping { get; set; } = "";

        public string LP1CarrierID { get; set; } = "";
        public string LP2CarrierID { get; set; } = "";

        #endregion

        CancellationTokenSource cts = new CancellationTokenSource();
        BlockingCollection<string> MessageList = new BlockingCollection<string>();

        public bool IsConnected { get => Client!.IsConnected; }

        public bool  CheckOneProperty(string propName, int timeout)
        {
            return Task.Run(() =>
            {

                DateTime start = DateTime.Now;
                while (true)
                {
                    PropertyInfo pi = GetType().GetProperty(propName)!;
                    bool value = (bool)pi.GetValue(this)!;
                    if (value)
                    {
                        return true;
                    }
                    TimeSpan ts = DateTime.Now - start;
                    if (ts.TotalMilliseconds > timeout)
                    {
                        return false;
                    }
                    Task.Delay(100).Wait();
                }
            }).Result;
            
        }


        public Tuple<bool, bool> CheckTwoProperty(string propName1, string propName2, int timeout)
        {
            return Task.Run(() =>
            {
                DateTime start = DateTime.Now;
                bool result1 = false;
                bool result2 = false;
                while (true)
                {
                    if (!result1)
                    {
                        PropertyInfo pi1 = GetType().GetProperty(propName1)!;
                        bool value1 = (bool)pi1.GetValue(this)!;
                        if (value1)
                        {
                            result1 = true;
                        }
                    }

                    if (!result2)
                    {
                        PropertyInfo pi2 = GetType().GetProperty(propName2)!;
                        bool value2 = (bool)pi2.GetValue(this)!;
                        if (value2)
                        {
                            result2 = true;
                        }
                    }
                    if (result1 && result2)
                    {
                        return new Tuple<bool, bool>(result1, result2);
                    }

                    TimeSpan ts = DateTime.Now - start;
                    if (ts.TotalMilliseconds > timeout)
                    {
                        return new Tuple<bool, bool>(result1, result2);
                    }
                    Task.Delay(100).Wait();

                }
            }).Result;


        }

        public void Connect(string ip, int port)
        {
            Client = new SocketClientHelper(ip, port);
            Client.HandleClientClose = new Action<SocketClientHelper>(HandleClientClose);
            Client.HandleClientConnected = new Action<SocketClientHelper>(HandleClientConnected);
            Client.HandleReceiveMessage = new Action<byte[], SocketClientHelper>(HandleReceiveMessage);
            Client.Connect();
            Task.Run(() =>
            {
                while (true)
                {
                    if (cts.IsCancellationRequested)
                    {
                        break;
                    }
                    foreach (var message in MessageList.GetConsumingEnumerable())
                    {
                        try
                        {
                            HandleMessage(message);
                            Thread.Sleep(100);
                        }
                        catch (Exception ex)
                        {
                            LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}",ModuleName);
                        }
                    }
                }

            }, cts.Token);

        }

        private void HandleReceiveMessage(byte[] data, SocketClientHelper helper)
        {
            try
            {
                string message = Encoding.ASCII.GetString(data);
                var str = Utils.TryFindResource("ReceiveStr", "RECV");  
                LogService.Instance.Info($"{str}:{message.Trim()}",ModuleName);

                str = Utils.TryFindResource("ADDUpperStr", "ADD");
                var messages = message.Split(new char[] { '\r','\n' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
                foreach (var msg in messages)
                {
                    LogService.Instance.Info($"{str}:{msg}", ModuleName);
                    MessageList.Add(msg);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }

        }

        private void HandleClientConnected(SocketClientHelper helper)
        {
            var str = Utils.TryFindResource("EFEMConnectedStr", "EFEM connected");
            LogService.Instance.Info("{str}",ModuleName);
        }

        private void HandleClientClose(SocketClientHelper helper)
        {
            var str = Utils.TryFindResource("EFEMDisConnectedStr", "EFEM disconnected");
            LogService.Instance.Info("{str}", ModuleName);
        }

        public void Disconnect()
        {
            if (Client!.IsConnected)
            {
                Client.Close();
            }
        }

        private void HandleMessage(string message)
        {
            try
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}-{message} start", ModuleName);
                Thread.Sleep(1000);//dxm
                var isStr = Utils.TryFindResource("IsStr", "is");
                if (message.StartsWith("INF:INIT/ALL"))
                {
                    IsHomeAll = true;                    
                    LogService.Instance.Info($"IsHomeAll {isStr} {IsHomeAll}",ModuleName);
                }
                else if (message.StartsWith("INF:CSTID/P1"))
                {
                    string[] strs = message.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    int index = message.LastIndexOf("/");
                    if (strs.Length < 3)
                    {
                        var tmp = Utils.TryFindResource("CarrierIDFormatErrStr", "Carrier Id format is not correct");
                        LogService.Instance.Info("{tmp}", ModuleName);
                    }
                    else
                    {
                        LP1CarrierID = message.Substring(index + 1).Trim(';').Trim();
                        IsGetLP1CarrierID = true;                      
                        LogService.Instance.Info($"IsGetLP1CarrierID {isStr} {IsGetLP1CarrierID}", ModuleName);
                    }
                }
                else if (message.StartsWith("INF:CSTID/P2"))
                {
                    string[] strs = message.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    int index = message.LastIndexOf("/");
                    if (strs.Length < 3)
                    {
                        var tmp = Utils.TryFindResource("CarrierIDFormatErrStr", "Carrier Id format is not correct");
                        LogService.Instance.Info("{tmp}", ModuleName);
                    }
                    else
                    {
                        LP2CarrierID = message.Substring(index + 1).Trim(';').Trim();
                        IsGetLP2CarrierID = true;                        
                        LogService.Instance.Info($"IsGetLP2CarrierID {isStr} {IsGetLP2CarrierID}", ModuleName);
                    }
                }
                else if (message.StartsWith("INF:MAPDT/P1"))
                {

                    if (GetMappingFromMessage(eLoadPort.LP1, message, out string mapping))
                    {
                        LP1Mapping = mapping;
                        IsGetLP1Mapping = true;                        
                        LogService.Instance.Info($"IsGetLP1Mapping {isStr} {IsGetLP1Mapping}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:MAPDT/P2"))
                {

                    if (GetMappingFromMessage(eLoadPort.LP2, message, out string mapping))
                    {
                        LP2Mapping = mapping;
                        IsGetLP2Mapping = true;                       
                        LogService.Instance.Info($"IsGetLP2Mapping {isStr} {IsGetLP2Mapping}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:STATE/TRACK/"))
                {
                    if (GetPresentState(message, out bool arm1Present, out bool arm2Present, out bool alignPresent))
                    {
                        IsARM1_Present = arm1Present;
                        IsARM2_Present = arm2Present;
                        IsAligner_Present = alignPresent;
                        IsTrackState = true;                      
                        LogService.Instance.Info($"IsTrackState {isStr} {IsTrackState}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:CLOSE/P1"))
                {
                    IsCloseLP1 = true;
                    LogService.Instance.Info($"IsCloseLP1 {isStr} {IsCloseLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/P2"))
                {
                    IsCloseLP2 = true;
                    LogService.Instance.Info($"IsCloseLP2 {isStr} {IsCloseLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:OPEN/P1"))
                {
                    IsOpenLP1 = true;
                    LogService.Instance.Info($"IsOpenLP1 {isStr} {IsOpenLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:OPEN/P2"))
                {
                    IsOpenLP2 = true;
                    LogService.Instance.Info($"IsOpenLP2 {isStr} {IsOpenLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/P1"))
                {
                    IsCloseLP1 = true;
                    LogService.Instance.Info($"IsCloseLP1 {isStr} {IsCloseLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/P2"))
                {
                    IsCloseLP2 = true;
                    LogService.Instance.Info($"IsCloseLP2 {isStr} {IsCloseLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:LOCK/P1"))
                {
                    IsLockLP1 = true;
                    LogService.Instance.Info($"IsLockLP1 {isStr} {IsLockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:LOCK/P2"))
                {
                    IsLockLP2 = true;
                    LogService.Instance.Info($"IsLockLP2 {isStr} {IsLockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:UNLOCK/P1"))
                {
                    IsUnLockLP1 = true;
                    LogService.Instance.Info($"IsUnLockLP1 {isStr} {IsUnLockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:UNLOCK/P2"))
                {
                    IsUnLockLP2 = true;
                    LogService.Instance.Info($"IsUnLockLP2 {isStr} {IsUnLockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:DOCK/P1"))
                {
                    IsDockLP1 = true;
                    LogService.Instance.Info($"IsDockLP1 {isStr} {IsDockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:DOCK/P2"))
                {
                    IsDockLP2 = true;
                    LogService.Instance.Info($"IsDockLP2 {isStr} {IsDockLP2}", ModuleName);
                }

                else if (message.StartsWith("INF:UNDOCK/P1"))
                {
                    IsUnDockLP1 = true;
                    LogService.Instance.Info($"IsUnDockLP1 {isStr} {IsUnDockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:UNDOCK/P2"))
                {
                    IsUnDockLP2 = true;
                    LogService.Instance.Info($"IsUnDockLP2 {isStr} {IsUnDockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:LOAD/ARM"))
                {
                    if (message.Contains("P1"))
                    {
                        IsPickFromLP1 = true;
                        LogService.Instance.Info($"IsPickFromLP1 {isStr} {IsPickFromLP1}", ModuleName);
                    }
                    else if (message.Contains("P2"))
                    {
                        IsPickFromLP2 = true;
                        LogService.Instance.Info($"IsPickFromLP2 {isStr} {IsPickFromLP2}", ModuleName);
                    }
                    else if (message.Contains("ALIGN"))
                    {
                        IsPickFromAligner = true;
                        LogService.Instance.Info($"IsPickFromAligner {isStr} {IsPickFromAligner}", ModuleName);
                    }
                    else if (message.Contains("TRN"))
                    {
                        IsPickFromFlipper = true;
                        LogService.Instance.Info($"IsPickFromFlipper {isStr} {IsPickFromFlipper}", ModuleName);
                    }
                    else if (message.Contains("LL"))
                    {
                        IsPickFromStage = true;
                        LogService.Instance.Info($"IsPickFromStage {isStr} {IsPickFromStage}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:UNLOAD/ARM"))
                {
                    if (message.Contains("P1"))
                    {
                        IsPlaceToLP1 = true;
                        LogService.Instance.Info($"IsPlaceToLP1 {isStr} {IsPlaceToLP1}", ModuleName);
                    }
                    else if (message.Contains("P2"))
                    {
                        IsPlaceToLP2 = true;
                        LogService.Instance.Info($"IsPlaceToLP2 {isStr} {IsPlaceToLP2}", ModuleName);
                    }
                    else if (message.Contains("ALIGN"))
                    {
                        IsPlaceToAligner = true;
                        LogService.Instance.Info($"IsPlaceToAligner {isStr} {IsPlaceToAligner}", ModuleName);
                    }
                    else if (message.Contains("TRN"))
                    {
                        IsPlaceToFlipper = true;
                        LogService.Instance.Info($"IsPlaceToFlipper {isStr} {IsPlaceToFlipper}", ModuleName);
                    }
                    else if (message.Contains("LL"))
                    {
                        IsPlaceToStage = true;
                        LogService.Instance.Info($"IsPlaceToStage {isStr} {IsPlaceToStage}", ModuleName);
                    }

                }
                else if (message.StartsWith("EVT:SIGSTAT/SYSTEM"))
                {
                    var state = message.Substring(message.LastIndexOf("/") + 1);
                    uint num = Convert.ToUInt32(state, 16);
                    EFEMDevice.EFEMIOState.DoorOpen = (num >> 0 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.DoorOpen)
                    {
                        var tmp = Utils.TryFindResource("EFEMDoorOpenStr", "EFEM door is open");
                        LogService.Instance.Error(tmp,ModuleName);
                    }
                    EFEMDevice.EFEMIOState.PressureAbnormal = (num >> 1 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.PressureAbnormal)
                    {
                        var tmp = Utils.TryFindResource("EFEMPressureAbnormalStr", "EFEM pressure is abnormal");
                        LogService.Instance.Error(tmp,ModuleName);
                    }
                    EFEMDevice.EFEMIOState.VaccumAbnormal = (num >> 2 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.VaccumAbnormal)
                    {
                        var tmp    = Utils.TryFindResource("EFEMPressureAbnormalStr", "EFEM vaccum is abnormal");
                        LogService.Instance.Error(tmp, ModuleName);
                    }
                    EFEMDevice.EFEMIOState.LP1FoupOn = (num >> 3 & 0x00000001) == 1;

                    if (EFEMDevice.EFEMIOState.LP1FoupOn)
                    {
                        var tmp = Utils.TryFindResource("LP1FoupOnStr", "LP1 Foup on");
                        LogService.Instance.Info(tmp, ModuleName);
                    }
                    else
                    {
                        var tmp = Utils.TryFindResource("LP1FoupOffStr", "LP1 Foup off");
                        LogService.Instance.Info(tmp, ModuleName);
                    }

                    EFEMDevice.EFEMIOState.LP2FoupOn = (num >> 4 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.LP2FoupOn)
                    {
                        var tmp = Utils.TryFindResource("LP2FoupOnStr", "LP2 Foup on");
                        LogService.Instance.Info(tmp, ModuleName);
                    }
                    else
                    {
                        var tmp = Utils.TryFindResource("LP2FoupOffStr", "LP2 Foup off");
                        LogService.Instance.Info(tmp, ModuleName);
                    }


                    if (EFEMDevice.EFEMIOState.DoorOpen || EFEMDevice.EFEMIOState.VaccumAbnormal || EFEMDevice.EFEMIOState.PressureAbnormal)
                    {
                        GlobalData.StopSequence = true;
                    }

                }

                string response = message.Replace("INF:", "ACK:") + ";\r";
                Client!.SendString(response);
                var str = Utils.TryFindResource("EndStr", "end");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }


        }

        public bool GetMappingFromMessage(eLoadPort loadPort, string message, out string mapping)
        {

            mapping = "";
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                string find = "MAPDT/" + loadPort.ToString().Trim('L') + "/";
                int index = message.IndexOf(find);
                if (index < 0)
                {
                    str = Utils.TryFindResource("MappingFormatErrorStr", "Mapping format is not correct");
                    LogService.Instance.Error("{str}", ModuleName);
                }
                mapping = message.Substring(index + find.Length, 25);
                var tmp = Utils.TryFindResource("EndStr", "end");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {tmp}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
            return false;

        }
        public bool GetPresentState(string message, out bool arm1Present, out bool arm2Present, out bool alignPresent)
        {

            arm1Present = true;
            arm2Present = true;
            alignPresent = true;
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                string find = "INF:STATE/TRACK/";
                str = message.Substring(message.LastIndexOf(find) + find.Length).Trim().Trim(';');
                string part1 = str.Substring(0, 4);
                string part2 = str.Substring(4, 4);
                string part3 = str.Substring(8, 4);

                arm1Present = part1 == "NONE" ? false : true;
                arm2Present = part2 == "NONE" ? false : true;
                alignPresent = part3 == "NONE" ? false : true;
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}",ModuleName);
            }
            return false;

        }

        public bool PickFromAligner(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                IsPickFromAligner = false;
                string cmd = $"MOV:LOAD/{arm}/ALIGN1;\r";

                if (!SendCommand(cmd))
                {
                    return false;
                }
                string tmp = $"SB_{arm}_ALIGNER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(IsPickFromAligner), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eDevice.ARM1 : eDevice.ARM2;
                var unoccupyDevice = eDevice.ALIGNER;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool PickFromFlipper(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

                IsPickFromFlipper = false;
                string cmd = $"MOV:LOAD/{arm}/TRN;\r";

                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_FLIPPER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(IsPickFromFlipper), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eDevice.ARM1 : eDevice.ARM2;
                var unoccupyDevice = eDevice.FLIPPER;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                str = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool PickFromLoadPort(eARM arm, eLoadPort loadPort, string slot)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsPickFromLP1 = false;
                }
                else
                {
                    IsPickFromLP2 = false;
                }

                string cmd = $"MOV:LOAD/{arm}/{loadPort.ToString().Trim('L')}{slot.PadLeft(2, '0')};\r";

                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_{loadPort}_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsPickFromLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsPickFromLP2), GlobalData.EFEM.MoveTimeout);
                }
                if (!result)
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eDevice.ARM1 : eDevice.ARM2;
                var unoccupyDevice = loadPort == eLoadPort.LP1 ? eDevice.LP1 : eDevice.LP2;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot,
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}",ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool PickFromStage(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                IsPickFromStage = false;
                string cmd = $"MOV:LOAD/{arm}/LL1;\r";

                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_STAGE_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(IsPickFromStage), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eDevice.ARM1 : eDevice.ARM2;
                var unoccupyDevice = eDevice.STAGE;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                str = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool PlaceToAligner(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                IsPlaceToAligner = false;
                string cmd = $"MOV:UNLOAD/{arm}/ALIGN1;\r";

                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_ALIGNER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(IsPlaceToAligner), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eDevice.ARM1 : eDevice.ARM2;
                var occupyDevice = eDevice.ALIGNER;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool PlaceToFlipper(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                IsPlaceToFlipper = false;
                string cmd = $"MOV:UNLOAD/{arm}/TRN1;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }
                string tmp = $"SB_{arm}_FLIPPER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(IsPlaceToFlipper), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eDevice.ARM1 : eDevice.ARM2;
                var occupyDevice = eDevice.FLIPPER;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}",ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool PlaceToLoadPort(eARM arm, eLoadPort loadPort, string slot)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsPlaceToLP1 = false;
                }
                else
                {
                    IsPlaceToLP2 = false;
                }

                string cmd = $"MOV:UNLOAD/{arm}/{loadPort.ToString().Trim('L')}/{slot.PadLeft(2, '0')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_{loadPort}_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsPlaceToLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsPlaceToLP2), GlobalData.EFEM.MoveTimeout);
                }
                if (!result)
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eDevice.ARM1 : eDevice.ARM2;
                var occupyDevice = loadPort == eLoadPort.LP1 ? eDevice.LP1 : eDevice.LP2;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot,
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                str = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool PlaceToStage(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                IsPlaceToStage = false;
                string cmd = $"MOV:UNLOAD/{arm}/LL1;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_STAGE_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(IsPlaceToStage), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eDevice.ARM1 : eDevice.ARM2;
                var occupyDevice = eDevice.STAGE;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}",ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool SendCommand(string cmd)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (!IsConnected)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        if (!IsConnected)
                        {
                            str = Utils.TryFindResource("ReconnectEFEMStr", "Reconnect to EFEM");
                            LogService.Instance.Info($"{str}: {i + 1}" ,ModuleName);
                            Client?.Connect();
                            Thread.Sleep(1000);
                        }

                    }

                }
                if (IsConnected)
                {
                    str = Utils.TryFindResource("SendStr", "SEND");
                    LogService.Instance.Info($"{str}:{cmd.Trim()}",ModuleName);
                    Client!.SendString(cmd);
                    str = Utils.TryFindResource("EndStr", "End");
                    LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
            }
            return false;
        }

        public void RunAnimation(eAnimation animation)
        {
            var str = Utils.TryFindResource("AnimationStr", "Animation");
            LogService.Instance.Info($"{str}:{animation}",ModuleName);
            Utils.InvokeOnUIThread(new Action(() =>
            {
                WeakReferenceMessenger.Default.Send(animation.ToString(), GlobalData.TOKEN_UPDATE_EFEM);
            }));
        }

        public void UpdateOccupyInfo(WaferOccupyMessage info)
        {
            var str = Utils.TryFindResource("UpdateOccupyInfoStr", "Update occupy info");
            LogService.Instance.Info($"{str}:{info}",ModuleName);
           Utils.InvokeOnUIThread(new Action(() =>
            {
                WeakReferenceMessenger.Default.Send(info, GlobalData.TOKEN_UPDATE_EFEM);
            }));
        }


        public bool GetMapping(eLoadPort loadPort, out string mapping)
        {
            mapping = "";
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsGetLP1Mapping = false;
                }
                else
                {
                    IsGetLP2Mapping = false;
                }
                string cmd = $"GET:MAPDT/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsGetLP1Mapping), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsGetLP2Mapping), GlobalData.EFEM.MoveTimeout);
                }
                if (result)
                {
                    mapping = loadPort == eLoadPort.LP1 ? LP1Mapping : LP2Mapping;
                }
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                var str2 = Utils.TryFindResource("FailStr", "Fail");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool Lock(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsLockLP1 = false;
                }
                else
                {
                    IsLockLP2 = false;
                }
                string cmd = $"MOV:LOCK/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsLockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsLockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                var str2 = Utils.TryFindResource("FailStr", "Fail");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool UnLock(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsUnLockLP1 = false;
                }
                else
                {
                    IsUnLockLP2 = false;
                }
                string cmd = $"MOV:UNLOCK/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsUnLockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsUnLockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                var str2 = Utils.TryFindResource("FailStr", "Fail");
                string msg = result ? str1: str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}",ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool Dock(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsDockLP1 = false;
                }
                else
                {
                    IsDockLP2 = false;
                }
                string cmd = $"MOV:DOCK/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsDockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsDockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                var str2 = Utils.TryFindResource("FailStr", "Fail");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool UnDock(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsUnDockLP1 = false;
                }
                else
                {
                    IsUnDockLP2 = false;
                }
                string cmd = $"MOV:UNDOCK/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsUnDockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsUnDockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                var str2 = Utils.TryFindResource("FailStr", "Fail");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}",ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}",ModuleName);
                return false;
            }
        }

        public bool OpenLoadPort(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsOpenLP1 = false;
                }
                else
                {
                    IsOpenLP2 = false;
                }
                string cmd = $"MOV:OPEN/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsOpenLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsOpenLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                var str2 = Utils.TryFindResource("FailStr", "Fail");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}",ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool CloseLoadPort(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsCloseLP1 = false;
                }
                else
                {
                    IsCloseLP2 = false;
                }
                string cmd = $"MOV:CLOSE/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsUnDockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsUnDockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                var str2 = Utils.TryFindResource("FailStr", "Fail");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}",ModuleName);
                return false;
            }
        }

        public bool HomeAll()
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                IsHomeAll = false;
                string cmd = $"MOV:INIT/ALL;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckOneProperty(nameof(IsHomeAll), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool TrackState(out bool ARM1Present, out bool ARM2Present, out bool AlignerPresent)
        {
            ARM1Present = true;
            ARM2Present = true;
            AlignerPresent = true;
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                IsTrackState = false;
                string cmd = $"GET:STATE/TRACK;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckOneProperty(nameof(IsTrackState), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SuccessStr", "Success");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public bool GetCarrierID(eLoadPort loadPort, out string carrierID)
        {
            carrierID = "";
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    IsGetLP1CarrierID = false;
                }
                else
                {
                    IsGetLP2CarrierID = false;
                }
                string cmd = $"GET:CSTID/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(IsGetLP1CarrierID), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(IsGetLP2CarrierID), GlobalData.EFEM.MoveTimeout);
                }
                if (result)
                {
                    carrierID = loadPort == eLoadPort.LP1 ? LP1CarrierID : LP2CarrierID;
                }

                var str1 = Utils.TryFindResource("SuccessStr", "Success");
                var str2 = Utils.TryFindResource("FailStr", "Fail");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}",ModuleName);
                return false;
            }
        }
    }
}
