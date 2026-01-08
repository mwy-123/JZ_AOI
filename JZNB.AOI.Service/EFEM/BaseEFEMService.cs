using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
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
    public abstract class BaseEFEMService 
    {
        public Action? ConnectionChangedAction { get; set; }
        public string ModuleName { get; set; } = "EFEM";

        private SocketClientHelper? Client { get; set; }

        public EFEMFlag Flag { get; set; } = new EFEMFlag();

        public string LP1Mapping { get; set; } = "";
        public string LP2Mapping { get; set; } = "";

        public string LP1CarrierID { get; set; } = "";
        public string LP2CarrierID { get; set; } = "";


        CancellationTokenSource cts = new CancellationTokenSource();
        BlockingCollection<string> MessageList = new BlockingCollection<string>();

        public bool IsConnected { get => Client!.IsConnected; }

        public bool CheckOneProperty(string propName, int timeout)
        {
            return Task.Run(() =>
            {
                DateTime start = DateTime.Now;
                while (true)
                {
                    PropertyInfo flagProp = GetType().GetProperty(nameof(Flag))!;
                    EFEMFlag flagValue = (EFEMFlag)flagProp.GetValue(this)!;

                    PropertyInfo pi = flagValue.GetType().GetProperty(propName)!;
                    bool value = (bool)pi.GetValue(flagValue)!;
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
                        PropertyInfo flagProp = GetType().GetProperty(nameof(Flag))!;
                        EFEMFlag flagValue = (EFEMFlag)flagProp.GetValue(this)!;
                        PropertyInfo pi1 = flagValue.GetType().GetProperty(propName1)!;
                        bool value1 = (bool)pi1.GetValue(this)!;
                        if (value1)
                        {
                            result1 = true;
                        }
                    }

                    if (!result2)
                    {
                        PropertyInfo flagProp = GetType().GetProperty(nameof(Flag))!;
                        EFEMFlag flagValue = (EFEMFlag)flagProp.GetValue(this)!;
                        PropertyInfo pi2 = flagValue.GetType().GetProperty(propName2)!;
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
                            LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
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
                LogService.Instance.Info($"{str}:{message.Trim()}", ModuleName);

                str = Utils.TryFindResource("ADDUpperStr", "ADD");
                var messages = message.Split(new char[] { '\r', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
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
            LogService.Instance.Info("{str}", ModuleName);
            ConnectionChangedAction?.Invoke();
        }

        private void HandleClientClose(SocketClientHelper helper)
        {
            var str = Utils.TryFindResource("EFEMDisConnectedStr", "EFEM disconnected");
            LogService.Instance.Info("{str}", ModuleName);
            ConnectionChangedAction?.Invoke();
        }

        public void Disconnect()
        {
            if (Client!.IsConnected)
            {
                Client.Close();
            }
        }

        public virtual void HandleMessage(string message)
        {
            try
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}-{message} start", ModuleName);
                Thread.Sleep(1000);//dxm
                var isStr = Utils.TryFindResource("IsStr", "is");
                if (message.StartsWith("INF:INIT/ALL"))
                {
                    Flag.IsHomeAll = true;
                    LogService.Instance.Debug($"Flag.IsHomeAll {isStr} {Flag.IsHomeAll}", ModuleName);
                }
                else if (message.StartsWith("INF:ALIGN"))
                {
                    SendCommand(message.Replace("INF", "ACK"));
                    Flag.IsAlign = true;
                    LogService.Instance.Debug($"Flag.IsAlign {isStr} {Flag.IsAlign}", ModuleName);
                }
                else if (message.StartsWith("ACK:ALIGN/ALIGN1/D"))
                {
                    Flag.IsSetAlignAngle = true;
                    LogService.Instance.Debug($"Flag.IsSetAlignAngle {isStr} {Flag.IsSetAlignAngle}", ModuleName);
                }
                else if (message.StartsWith("ACK:SIGOUT/STOWER"))
                {
                    if (message.Contains("BUZZER"))
                    {
                        Flag.IsSetBuzzer = true;
                        LogService.Instance.Debug($"Flag.IsSetBuzzer {isStr} {Flag.IsSetBuzzer}", ModuleName);
                    }
                    else
                    {
                        Flag.IsSetTowerLed = true;
                        LogService.Instance.Debug($"Flag.IsSetTowerLed {isStr} {Flag.IsSetTowerLed}", ModuleName);
                    }

                }
                else if (message.StartsWith("ACK:MODE/P1"))
                {
                    Flag.IsSetModeLP1 = true;
                    LogService.Instance.Debug($"Flag.IsSetModeLP1 {isStr} {Flag.IsSetModeLP1}", ModuleName);
                }
                else if (message.StartsWith("ACK:MODE/P2"))
                {
                    Flag.IsSetModeLP2 = true;
                    LogService.Instance.Debug($"Flag.IsSetModeLP2 {isStr} {Flag.IsSetModeLP2}", ModuleName);
                }

                else if (message.StartsWith("ACK:ERROR/CLEAR"))
                {
                    Flag.IsClearError = true;
                    LogService.Instance.Debug($"Flag.IsClearError {isStr} {Flag.IsClearError}", ModuleName);
                }
                else if (message.StartsWith("INF:CSTID/P1"))
                {
                    string[] strs = message.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    int index = message.LastIndexOf("/");
                    if (strs.Length < 3)
                    {
                        var tmp = Utils.TryFindResource("CarrierIDFormatErrStr", "Carrier Id format is not correct");
                        LogService.Instance.Debug("{tmp}", ModuleName);
                    }
                    else
                    {
                        LP1CarrierID = message.Substring(index + 1).Trim(';').Trim();
                        Flag.IsGetLP1CarrierID = true;
                        LogService.Instance.Debug($"Flag.IsGetLP1CarrierID {isStr} {Flag.IsGetLP1CarrierID}", ModuleName);
                    }
                }
                else if (message.StartsWith("INF:CSTID/P2"))
                {
                    string[] strs = message.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    int index = message.LastIndexOf("/");
                    if (strs.Length < 3)
                    {
                        var tmp = Utils.TryFindResource("CarrierIDFormatErrStr", "Carrier Id format is not correct");
                        LogService.Instance.Debug("{tmp}", ModuleName);
                    }
                    else
                    {
                        LP2CarrierID = message.Substring(index + 1).Trim(';').Trim();
                        Flag.IsGetLP2CarrierID = true;
                        LogService.Instance.Debug($"Flag.IsGetLP2CarrierID {isStr} {Flag.IsGetLP2CarrierID}", ModuleName);
                    }
                }
                else if (message.StartsWith("INF:MAPDT/P1"))
                {

                    if (GetMappingFromMessage(eLoadPort.LP1, message, out string mapping))
                    {
                        LP1Mapping = mapping;
                        Flag.IsGetLP1Mapping = true;
                        LogService.Instance.Debug($"Flag.IsGetLP1Mapping {isStr} {Flag.IsGetLP1Mapping}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:MAPDT/P2"))
                {

                    if (GetMappingFromMessage(eLoadPort.LP2, message, out string mapping))
                    {
                        LP2Mapping = mapping;
                        Flag.IsGetLP2Mapping = true;
                        LogService.Instance.Debug($"Flag.IsGetLP2Mapping {isStr} {Flag.IsGetLP2Mapping}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:STATE/TRACK/"))
                {
                    if (GetPresentState(message, out bool arm1Present, out bool arm2Present, out bool alignPresent))
                    {
                        Flag.IsARM1_Present = arm1Present;
                        Flag.IsARM2_Present = arm2Present;
                        Flag.IsAligner_Present = alignPresent;
                        Flag.IsTrackState = true;
                        LogService.Instance.Debug($"Flag.IsTrackState {isStr} {Flag.IsTrackState}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:CLOSE/P1"))
                {
                    Flag.IsCloseLP1 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP1 {isStr} {Flag.IsCloseLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/P2"))
                {
                    Flag.IsCloseLP2 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP2 {isStr} {Flag.IsCloseLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:OPEN/P1"))
                {
                    Flag.IsOpenLP1 = true;
                    LogService.Instance.Debug($"Flag.IsOpenLP1 {isStr} {Flag.IsOpenLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:OPEN/P2"))
                {
                    Flag.IsOpenLP2 = true;
                    LogService.Instance.Debug($"Flag.IsOpenLP2 {isStr} {Flag.IsOpenLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/P1"))
                {
                    Flag.IsCloseLP1 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP1 {isStr} {Flag.IsCloseLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/P2"))
                {
                    Flag.IsCloseLP2 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP2 {isStr} {Flag.IsCloseLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:LOCK/P1"))
                {
                    Flag.IsLockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsLockLP1 {isStr} {Flag.IsLockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:LOCK/P2"))
                {
                    Flag.IsLockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsLockLP2 {isStr} {Flag.IsLockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:UNLOCK/P1"))
                {
                    Flag.IsUnLockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsUnLockLP1 {isStr} {Flag.IsUnLockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:UNLOCK/P2"))
                {
                    Flag.IsUnLockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsUnLockLP2 {isStr} {Flag.IsUnLockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:DOCK/P1"))
                {
                    Flag.IsDockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsDockLP1 {isStr} {Flag.IsDockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:DOCK/P2"))
                {
                    Flag.IsDockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsDockLP2 {isStr} {Flag.IsDockLP2}", ModuleName);
                }

                else if (message.StartsWith("INF:UNDOCK/P1"))
                {
                    Flag.IsUnDockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsUnDockLP1 {isStr} {Flag.IsUnDockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:UNDOCK/P2"))
                {
                    Flag.IsUnDockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsUnDockLP2 {isStr} {Flag.IsUnDockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:LOAD/ROB"))
                {
                    if (message.Contains("P1"))
                    {
                        Flag.IsPickFromLP1 = true;
                        LogService.Instance.Debug($"Flag.IsPickFromLP1 {isStr} {Flag.IsPickFromLP1}", ModuleName);
                    }
                    else if (message.Contains("P2"))
                    {
                        Flag.IsPickFromLP2 = true;
                        LogService.Instance.Debug($"Flag.IsPickFromLP2 {isStr} {Flag.IsPickFromLP2}", ModuleName);
                    }
                    else if (message.Contains("ALIGN"))
                    {
                        Flag.IsPickFromAligner = true;
                        LogService.Instance.Debug($"Flag.IsPickFromAligner {isStr} {Flag.IsPickFromAligner}", ModuleName);
                    }
                    else if (message.Contains("TRN"))
                    {
                        Flag.IsPickFromFlipper = true;
                        LogService.Instance.Debug($"Flag.IsPickFromFlipper {isStr} {Flag.IsPickFromFlipper}", ModuleName);
                    }
                    else if (message.Contains("LL"))
                    {
                        Flag.IsPickFromStage = true;
                        LogService.Instance.Debug($"Flag.IsPickFromStage {isStr} {Flag.IsPickFromStage}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:UNLOAD/ROB"))
                {
                    if (message.Contains("P1"))
                    {
                        Flag.IsPlaceToLP1 = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToLP1 {isStr} {Flag.IsPlaceToLP1}", ModuleName);
                    }
                    else if (message.Contains("P2"))
                    {
                        Flag.IsPlaceToLP2 = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToLP2 {isStr} {Flag.IsPlaceToLP2}", ModuleName);
                    }
                    else if (message.Contains("ALIGN"))
                    {
                        Flag.IsPlaceToAligner = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToAligner {isStr} {Flag.IsPlaceToAligner}", ModuleName);
                    }
                    else if (message.Contains("TRN"))
                    {
                        Flag.IsPlaceToFlipper = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToFlipper {isStr} {Flag.IsPlaceToFlipper}", ModuleName);
                    }
                    else if (message.Contains("LL"))
                    {
                        Flag.IsPlaceToStage = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToStage {isStr} {Flag.IsPlaceToStage}", ModuleName);
                    }

                }
                else if (message.StartsWith("EVT:SIGSTAT/SYSTEM"))
                {
                    var state = message.Substring(message.LastIndexOf("/") + 1);
                    uint num = Convert.ToUInt32(state, 16);
                    EFEMDevice.EFEMIOState.DoorOpen = (num >> 0 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.DoorOpen)
                    {
                        var tmp = Utils.TryFindResource("DoorOpenStr", "Door is open");
                        LogService.Instance.Error(tmp, ModuleName);
                    }
                    EFEMDevice.EFEMIOState.PressureAbnormal = (num >> 1 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.PressureAbnormal)
                    {
                        var tmp = Utils.TryFindResource("PressureAbnormalStr", "Pressure is abnormal");
                        LogService.Instance.Error(tmp, ModuleName);
                    }
                    EFEMDevice.EFEMIOState.VaccumAbnormal = (num >> 2 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.VaccumAbnormal)
                    {
                        var tmp = Utils.TryFindResource("VaccumAbnormalStr", "Pressure is abnormal");
                        LogService.Instance.Error(tmp, ModuleName);
                    }
                    EFEMDevice.EFEMIOState.LP1FoupOn = (num >> 3 & 0x00000001) == 1;

                    if (EFEMDevice.EFEMIOState.LP1FoupOn != LP1OldState)
                    {
                        ProcessLP1OnOff();
                    }
                    LP1OldState = EFEMDevice.EFEMIOState.LP1FoupOn;

                    EFEMDevice.EFEMIOState.LP2FoupOn = (num >> 4 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.LP2FoupOn != LP2OldState)
                    {
                        ProcessLP2OnOff();
                    }
                    LP2OldState = EFEMDevice.EFEMIOState.LP2FoupOn;

                    if (EFEMDevice.EFEMIOState.DoorOpen || EFEMDevice.EFEMIOState.VaccumAbnormal || EFEMDevice.EFEMIOState.PressureAbnormal)
                    {
                        GlobalData.EmergencyStop = true;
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
        private bool LP1OldState = false;
        private bool LP2OldState = false;
        public virtual void ProcessLP1OnOff()
        {
            Task.Run(() =>
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

                if (EFEMDevice.EFEMIOState.LP1FoupOn)
                {
                    var tmp = Utils.TryFindResource("LP1FoupOnStr", "LP1 Foup on");
                    LogService.Instance.Info(tmp, ModuleName);
                    if (!GetCarrierID(eLoadPort.LP1, out string carrierID))
                    {
                        var str1 = Utils.TryFindResource("GetCarrierIDStr", "Get carrierID");
                        var str2 = Utils.TryFindResource("FailedStr", "Failed");
                        LogService.Instance.Error($"{str1} {eLoadPort.LP1} {str2}", ModuleName);
                        return;
                    }

                    LP1CarrierID = carrierID;
                    EFEMDevice.LP1.CarrierID = carrierID;
                    var tuple = new Tuple<eLoadPort, string>(eLoadPort.LP1, carrierID);
                    WeakReferenceMessenger.Default.Send(tuple, Commons.TOKEN_UPDATE_CARRIER_ID);
                }
                else
                {
                    var tmp = Utils.TryFindResource("LP1FoupOffStr", "LP1 Foup off");
                    LogService.Instance.Info(tmp, ModuleName);
                }


            });
            
        }

        public virtual void ProcessLP2OnOff()
        {
            Task.Run(() =>
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

                if (EFEMDevice.EFEMIOState.LP2FoupOn)
                {
                    var tmp = Utils.TryFindResource("LP1FoupOnStr", "LP1 Foup on");
                    LogService.Instance.Info(tmp, ModuleName);
                    if (GetCarrierID(eLoadPort.LP2, out string carrierID))
                    {
                        var str1 = Utils.TryFindResource("GetCarrierIDStr", "Get carrierID");
                        var str2 = Utils.TryFindResource("FailedStr", "Failed");
                        LogService.Instance.Error($"{str1} {eLoadPort.LP2} {str2}", ModuleName);
                        return;
                    }
                    LP2CarrierID = carrierID;
                    EFEMDevice.LP2.CarrierID = carrierID;
                    var tuple = new Tuple<eLoadPort, string>(eLoadPort.LP2, carrierID);
                    WeakReferenceMessenger.Default.Send(tuple, Commons.TOKEN_UPDATE_CARRIER_ID);
                }
                else
                {
                    var tmp = Utils.TryFindResource("LP2FoupOffStr", "LP2 Foup off");
                    LogService.Instance.Info(tmp, ModuleName);

                }
            });
        }
        public virtual bool GetMappingFromMessage(eLoadPort loadPort, string message, out string mapping)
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
        public virtual bool GetPresentState(string message, out bool arm1Present, out bool arm2Present, out bool alignPresent)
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
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
            return false;

        }

        public virtual bool PickFromAligner(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPickFromAligner = false;
                string cmd = $"MOV:LOAD/ROB1/ALIGN1/{arm};\r";

                if (!SendCommand(cmd))
                {
                    return false;
                }
                string tmp = $"SB_{arm}_ALIGNER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(Flag.IsPickFromAligner), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var unoccupyDevice = eEFEMDevice.ALIGNER;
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
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool PickFromFlipper(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPickFromFlipper = false;
                string cmd = $"MOV:LOAD/ROB1/TRN/{arm};\r";

                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_FLIPPER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(Flag.IsPickFromFlipper), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var unoccupyDevice = eEFEMDevice.FLIPPER;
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
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool PickFromLoadPort(eARM arm, eLoadPort loadPort, string slot)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm} LoadPort:{loadPort},Slot:{slot}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsPickFromLP1 = false;
                }
                else
                {
                    Flag.IsPickFromLP2 = false;
                }

                string cmd = $"MOV:LOAD/ROB1/{loadPort.ToString().Trim('L')}{slot.PadLeft(2, '0')}/{arm};\r";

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
                    result = CheckOneProperty(nameof(Flag.IsPickFromLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsPickFromLP2), GlobalData.EFEM.MoveTimeout);
                }
                if (!result)
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var unoccupyDevice = loadPort == eLoadPort.LP1 ? eEFEMDevice.LP1 : eEFEMDevice.LP2;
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
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool PickFromStage(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPickFromStage = false;
                string cmd = $"MOV:LOAD/ROB1/LL1/{arm};\r";

                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_STAGE_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(Flag.IsPickFromStage), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var unoccupyDevice = eEFEMDevice.STAGE;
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
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool PlaceToAligner(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPlaceToAligner = false;
                string cmd = $"MOV:UNLOAD/ROB1/ALIGN1/{arm};\r";

                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_ALIGNER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(Flag.IsPlaceToAligner), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var occupyDevice = eEFEMDevice.ALIGNER;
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
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool PlaceToFlipper(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPlaceToFlipper = false;
                string cmd = $"MOV:UNLOAD/ROB1/TRN1/{arm};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }
                string tmp = $"SB_{arm}_FLIPPER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(Flag.IsPlaceToFlipper), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var occupyDevice = eEFEMDevice.FLIPPER;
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
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool PlaceToLoadPort(eARM arm, eLoadPort loadPort, string slot)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm} LoadPort:{loadPort},Slot:{slot}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsPlaceToLP1 = false;
                }
                else
                {
                    Flag.IsPlaceToLP2 = false;
                }

                string cmd = $"MOV:UNLOAD/ROB1/{loadPort.ToString().Trim('L')}{slot.PadLeft(2, '0')}/{arm};\r";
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
                    result = CheckOneProperty(nameof(Flag.IsPlaceToLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsPlaceToLP2), GlobalData.EFEM.MoveTimeout);
                }
                if (!result)
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var occupyDevice = loadPort == eLoadPort.LP1 ? eEFEMDevice.LP1 : eEFEMDevice.LP2;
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
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool PlaceToStage(eARM arm, string slot = "1")
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPlaceToStage = false;
                string cmd = $"MOV:UNLOAD/ROB1/LL1/{arm};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_STAGE_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckOneProperty(nameof(Flag.IsPlaceToStage), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var occupyDevice = eEFEMDevice.STAGE;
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
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        private bool SendCommand(string cmd)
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
                            LogService.Instance.Info($"{str}: {i + 1}", ModuleName);
                            Client?.Connect();
                            Thread.Sleep(1000);
                        }

                    }

                }
                if (IsConnected)
                {
                    str = Utils.TryFindResource("SendStr", "SEND");
                    LogService.Instance.Info($"{str}:{cmd.Trim()}", ModuleName);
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

        private void RunAnimation(eAnimation animation)
        {
            var str = Utils.TryFindResource("AnimationStr", "Animation");
            LogService.Instance.Info($"{str}:{animation}", ModuleName);
            Utils.InvokeOnUIThread(new Action(() =>
            {
                WeakReferenceMessenger.Default.Send(animation.ToString(), Commons.TOKEN_UPDATE_EFEM);
            }));
        }

        private void UpdateOccupyInfo(WaferOccupyMessage info)
        {
            var str = Utils.TryFindResource("UpdateOccupyInfoStr", "Update occupy info");
            LogService.Instance.Info($"{str}:{info}", ModuleName);
            Utils.InvokeOnUIThread(new Action(() =>
             {
                 WeakReferenceMessenger.Default.Send(info, Commons.TOKEN_UPDATE_EFEM);
             }));
        }


        public virtual bool GetMapping(eLoadPort loadPort, out string mapping)
        {
            mapping = "";
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsGetLP1Mapping = false;
                }
                else
                {
                    Flag.IsGetLP2Mapping = false;
                }
                string cmd = $"GET:MAPDT/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(Flag.IsGetLP1Mapping), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsGetLP2Mapping), GlobalData.EFEM.MoveTimeout);
                }
                if (result)
                {
                    mapping = loadPort == eLoadPort.LP1 ? LP1Mapping : LP2Mapping;
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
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

        public virtual bool Lock(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsLockLP1 = false;
                }
                else
                {
                    Flag.IsLockLP2 = false;
                }
                string cmd = $"MOV:LOCK/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(Flag.IsLockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsLockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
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

        public virtual bool Unlock(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsUnLockLP1 = false;
                }
                else
                {
                    Flag.IsUnLockLP2 = false;
                }
                string cmd = $"MOV:UNLOCK/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(Flag.IsUnLockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsUnLockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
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

        public virtual bool Dock(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsDockLP1 = false;
                }
                else
                {
                    Flag.IsDockLP2 = false;
                }
                string cmd = $"MOV:DOCK/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(Flag.IsDockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsDockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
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

        public virtual bool Undock(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsUnDockLP1 = false;
                }
                else
                {
                    Flag.IsUnDockLP2 = false;
                }
                string cmd = $"MOV:UNDOCK/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(Flag.IsUnDockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsUnDockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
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

        public virtual bool OpenLoadPort(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsOpenLP1 = false;
                }
                else
                {
                    Flag.IsOpenLP2 = false;
                }
                string cmd = $"MOV:OPEN/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(Flag.IsOpenLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsOpenLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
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

        public virtual bool CloseLoadPort(eLoadPort loadPort)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsCloseLP1 = false;
                }
                else
                {
                    Flag.IsCloseLP2 = false;
                }
                string cmd = $"MOV:CLOSE/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(Flag.IsCloseLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsCloseLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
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

        public virtual bool HomeAll()
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsHomeAll = false;
                string cmd = $"MOV:INIT/ALL;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckOneProperty(nameof(Flag.IsHomeAll), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool TrackState(out bool ARM1Present, out bool ARM2Present, out bool AlignerPresent)
        {
            ARM1Present = true;
            ARM2Present = true;
            AlignerPresent = true;
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsTrackState = false;
                string cmd = $"GET:STATE/TRACK;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckOneProperty(nameof(Flag.IsTrackState), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                ARM1Present = Flag.IsARM1_Present;
                ARM2Present = Flag.IsARM2_Present;
                AlignerPresent = Flag.IsAligner_Present;
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool GetCarrierID(eLoadPort loadPort, out string carrierID)
        {
            carrierID = "";
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsGetLP1CarrierID = false;
                }
                else
                {
                    Flag.IsGetLP2CarrierID = false;
                }
                string cmd = $"GET:CSTID/{loadPort.ToString().Trim('L')};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(Flag.IsGetLP1CarrierID), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsGetLP2CarrierID), GlobalData.EFEM.MoveTimeout);
                }
                if (result)
                {
                    carrierID = loadPort == eLoadPort.LP1 ? LP1CarrierID : LP2CarrierID;
                }

                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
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

        public virtual bool Align()
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsAlign = false;
                string cmd = $"MOV:ALIGN/ALIGN1;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckOneProperty(nameof(Flag.IsAlign), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool SetAlignAngle(double angle)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsSetAlignAngle = false;
                string cmd = $"SET:ALIGN/ALIGN1/D{angle.ToString("F2")};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckOneProperty(nameof(Flag.IsSetAlignAngle), GlobalData.EFEM.NoMoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool ClearError()
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsClearError = false;
                string cmd = $"SET:ERROR/CLEAR;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckOneProperty(nameof(Flag.IsClearError), GlobalData.EFEM.NoMoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool SetMode(eLoadPort loadPort, eEFEMMode mode)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsSetModeLP1 = false;
                }
                else
                {
                    Flag.IsSetModeLP1 = false;
                }
                string cmd = $"SET:MODE/{loadPort.ToString().Trim('L')}/{mode.ToString()};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckOneProperty(nameof(Flag.IsSetModeLP1), GlobalData.EFEM.NoMoveTimeout);
                }
                else
                {
                    result = CheckOneProperty(nameof(Flag.IsSetModeLP2), GlobalData.EFEM.NoMoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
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


        public virtual bool SetTowerLed(eTowerLed ledType, eLedState state)
        {
            try
            {
                if (state == eLedState.KEEP)
                {
                    return true;
                }
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsSetTowerLed = false;
                string cmd = $"SET:SIGOUT/STOWER/{ledType}/{state};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }             
                var tuple = new Tuple<eTowerLed, eLedState>(ledType, state);
                WeakReferenceMessenger.Default.Send<Tuple<eTowerLed, eLedState>, string>(tuple, Commons.TOKEN_UPDATE_TOWER_LED);
                //if (!CheckOneProperty(nameof(Flag.IsSetTowerLed), GlobalData.EFEM.NoMoveTimeout))
                //{
                //    return false;
                //}
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        public virtual bool SetBuzzer(eBuzzerState state)
        {
            try
            {
                if (state == eBuzzerState.KEEP)
                {
                    return true;
                }
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsSetBuzzer = false;
                string cmd = $"SET:SIGOUT/STOWER/BUZZER1/{state};\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }
                WeakReferenceMessenger.Default.Send<object, string>(state, Commons.TOKEN_UPDATE_BUZZER);
                //if (!CheckOneProperty(nameof(Flag.IsSetBuzzer), GlobalData.EFEM.NoMoveTimeout))
                //{
                //    return false;
                //}
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

    }
}
