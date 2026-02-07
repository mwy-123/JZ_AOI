using CommunityToolkit.Mvvm.Messaging;
using Dm;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.Model.DbModel.Job.EAP;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.EFEM;
using Microsoft.Extensions.DependencyInjection;
using OpenCvSharp;
using Secs4Net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using EventInfo = JZNB.AOI.Model.DbModel.Job.EAP.EventInfo;

namespace JZNB.AOI.Service.EAP
{
    public class EAPService
    {
        public string ModuleName { get; set; } = "EAPService";

        public AlarmType LatestAlarm { get; set; } = AlarmType.All;

        public bool IsAlarmHappen { get; set; }

        public BaseEFEMService? EFEM { get; set; }

        public EAPService()
        {
            
        }

   

        #region S1
        /// <summary>
        /// 获得所有的SV
        /// </summary>
        /// <returns></returns>
        public Item S1F11_GetSVNameList()
        {
            var svs = GlobalData.EAPVariables.Where(m => m.Type == eVariableType.SV.ToString()).ToList();
            List<Item> items = new List<Item>();
            foreach (var sv in svs)
            {
                items.Add(Item.L
                    (
                        Item.U4(sv.VarID),
                        Item.A(sv.Name),
                        Item.A(sv.Unit)
                    ));
            }
            return Item.L(items);
        }

        /// <summary>
        /// 获取指定的SV的值
        /// </summary>
        /// <param name="wrapper"></param>
        /// <returns></returns>
        public Item S1F13_GetSelectedSVItem(PrimaryMessageWrapper wrapper)
        {
            var ids = wrapper.PrimaryMessage.SecsItem!.Items.Select(m => m.FirstValue<UInt32>()).ToList();
            List<Item> items = new List<Item>();
            for (int i = 0; i < ids.Count; i++)
            {
                var tmp = EAPEntry.Instance.GetValueByVID(ids[i]);
                if (tmp == null)
                {
                    LogService.Instance.Warn("Can not find ID:", ids[i].ToString());
                    continue;
                }
                items.Add(tmp);
            }
            return Item.L(items);
        }

        /// <summary>
        /// 获取所有DV
        /// </summary>
        /// <returns></returns>
        public Item S1F21_GetDVNameList()
        {
            var dvs = GlobalData.EAPVariables.Where(m => m.Type == eVariableType.DV.ToString()).ToList();
            List<Item> items = new List<Item>();
            foreach (var dv in dvs)
            {
                items.Add(Item.L
                    (
                        Item.U4((uint)dv.VarID),
                        Item.A(dv.Name),
                        Item.A(dv.Unit)
                    ));
            }
            return Item.L(items);
        }

        /// <summary>
        /// 获取所有的EVENT
        /// </summary>
        /// <returns></returns>
        public Item S1F23_GetCENameList()
        {
            var events = GlobalData.EAPEvents.Where(m => m.Enable).ToList();

            List<Item> items = new List<Item>();
            List<Item> idItems = new List<Item>();
            foreach (var ev in events)
            {
                var vids = new List<VariableInfo>();
                if (ev.Reports != null)
                {
                    ev.Reports!.ForEach(m =>
                    {
                        vids.AddRange(m.Variables!);
                    });
                    var ids = vids.Select(m => m.VarID).Distinct().ToList();

                    ids.ForEach(m =>
                    {
                        idItems.add(Item.A(m.toString()));
                    });
                }

                items.Add(Item.L
                    (
                        Item.U4((uint)ev.CEID),
                        Item.A(ev.Name),
                        Item.L(idItems)
                    ));
            }
            return Item.L(items);
        }

        #endregion

        #region S2

        /// <summary>
        /// 获取指定的EC的值
        /// </summary>
        /// <param name="wrapper"></param>
        /// <returns></returns>
        public Item S2F13_GetSelectedECItem(PrimaryMessageWrapper wrapper)
        {
            var ids = wrapper.PrimaryMessage.SecsItem!.Items.Select(m => m.FirstValue<UInt32>()).ToList();
            List<Item> items = new List<Item>();
            for (int i = 0; i < ids.Count; i++)
            {
                var tmp = EAPEntry.Instance.GetValueByVID(ids[i]);
                if (tmp == null)
                {
                    LogService.Instance.Warn("Can not find ID:", ids[i].ToString());
                    continue;
                }
                items.Add(tmp);
            }
            return Item.L(items);
        }

        /// <summary>
        /// 获取所有EC
        /// </summary>
        /// <returns></returns>
        public Item S2F29_GetECNameList()
        {
            var ecs = GlobalData.EAPVariables.Where(m => m.Type == eVariableType.EC.ToString()).ToList();
            List<Item> items = new List<Item>();
            foreach (var ec in ecs)
            {
                items.Add(Item.L
                    (
                        Item.U4((uint)ec.VarID),
                        Item.A(ec.Name),
                        Item.A(ec.MinValue),
                        Item.A(ec.MaxValue),
                        Item.A(ec.DefValue),
                        Item.A(ec.Unit)
                    ));
            }
            return Item.L(items);
        }
        public bool S2F31_SetDateTime(PrimaryMessageWrapper wrapper)
        {

            string dateStr = wrapper.PrimaryMessage.SecsItem!.GetString();
            bool result = Utils.SetLocalTimeByStr(dateStr);
            if (!result)
            {
                LogService.Instance.Error("Set Date Time Failed", ModuleName);
                return false;
            }
            return true;

        }
        public eDRACK S2F33_DefineReport(PrimaryMessageWrapper wrapper)
        {
            try
            {
                var count = wrapper.PrimaryMessage.SecsItem!.Count;
                if (count != 2)
                {
                    LogService.Instance.Error("DefineReport Format is Error", ModuleName);
                    return eDRACK.InvalidFormat;
                }
                count = wrapper.PrimaryMessage.SecsItem!.Items[1].Count;
                if (count == 0)
                {
                    GlobalData.EAPVariables.ForEach(m => m.ReportID = 0);
                    return eDRACK.OK;
                }
                //pair report vid
                Dictionary<uint, List<uint>> reportVIDDict = new Dictionary<uint, List<uint>>();
                for (int i = 0; i < count; i++)
                {
                    var reportID = wrapper.PrimaryMessage.SecsItem!.Items[1][i][0].FirstValue<uint>();
                    var vidCount = wrapper.PrimaryMessage.SecsItem!.Items[1][i][1].Count;
                    List<uint> vids = new List<uint>();
                    for (int j = 0; j < vidCount; j++)
                    {
                        var vid = wrapper.PrimaryMessage.SecsItem!.Items[1][i][1][j].FirstValue<uint>();
                        vids.add(vid);
                    }
                    reportVIDDict.Add(reportID, vids);
                }
                LogService.Instance.Info("Add Report To Database And update vid", ModuleName);
                var reportIDs = reportVIDDict.Keys.ToList();
                GlobalData.EAPReports.clear();
                reportIDs.ForEach(m =>
                {
                    GlobalData.EAPReports.add(new ReportInfo() { ReportID = m });
                });
                JobDBService<ReportInfo>.Instance!.Context.Ado.BeginTran();
                if (JobDBService<ReportInfo>.Instance!.AsInsertable(GlobalData.EAPReports).ExecuteCommand() == 0)
                {
                    var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:ReportInfo", ModuleName);
                    return eDRACK.OutOfSpace;
                }
                //更新VID对应的ReportID
                var ack = eDRACK.OK;
                reportVIDDict.ToList().ForEach(m =>
                {
                    m.Value.ForEach(n =>
                    {
                        var vid = GlobalData.EAPVariables.FirstOrDefault(s => s.VarID == n);
                        if (vid == null)
                        {
                            LogService.Instance.Error($"Can not find VID={m}");
                            ack = eDRACK.InvalidVID;
                            return;
                        }
                        vid.ReportID = m.Key;
                    });

                });
                if (ack != eDRACK.OK)
                {
                    return ack;
                }
                if (JobDBService<VariableInfo>.Instance!.AsUpdateable(GlobalData.EAPVariables!).ExecuteCommand() == 0)
                {
                    //添加资源
                    var str = Utils.TryFindResource("UpdateDataFailedStr", "Update Data Failed");
                    LogService.Instance.Error($"{str}:VariableInfo", ModuleName);
                    return eDRACK.OutOfSpace;
                }
                JobDBService<ReportInfo>.Instance!.Context.Ado.CommitTran();

                return eDRACK.OK;
            }
            catch (Exception ex)
            {
                JobDBService<ReportInfo>.Instance!.Context.Ado.RollbackTran();
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return eDRACK.OutOfSpace;
            }

        }

        public eLRACK S2F35_LinkReport(PrimaryMessageWrapper wrapper)
        {
            try
            {
                GlobalData.EAPEventReport.clear();
                if (JobDBService<EventReportInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(EventReportInfo), false))
                {
                    if (!JobDBService<EventReportInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(EventReportInfo)))
                    {
                        var str = Utils.TryFindResource("TruncateTableFailedStr", " Truncate Table Failed");
                        LogService.Instance.Error($"{str}:EventReportInfo", ModuleName);
                        return eLRACK.OutOfSpace;
                    }
                }
                var count = wrapper.PrimaryMessage.SecsItem!.Count;
                if (count != 2)
                {
                    LogService.Instance.Error("LinkReport Format is Error", ModuleName);
                    return eLRACK.InvalidFormat;
                }
                count = wrapper.PrimaryMessage.SecsItem!.Items[1].Count;
                if (count == 0)
                {
                    return eLRACK.OK;
                }

                for (int i = 0; i < count; i++)
                {
                    var eventID = wrapper.PrimaryMessage.SecsItem!.Items[1][i][0].FirstValue<uint>();
                    var ev = GlobalData.EAPEvents.FirstOrDefault(m => m.CEID == eventID);
                    if (ev == null)
                    {
                        return eLRACK.InvalidCEID;
                    }

                    var reportCount = wrapper.PrimaryMessage.SecsItem!.Items[1][i][1].Count;
                    for (int j = 0; j < reportCount; j++)
                    {
                        var reportID = wrapper.PrimaryMessage.SecsItem!.Items[1][i][1][j].FirstValue<uint>();
                        var rpt = GlobalData.EAPReports.FirstOrDefault(m => m.ReportID == reportID);
                        if (rpt == null)
                        {
                            return eLRACK.InvalidRPTID;
                        }
                        GlobalData.EAPEventReport.add(new EventReportInfo() { EventID = eventID, ReportID = reportID });
                    }
                }

                if (JobDBService<EventReportInfo>.Instance!.AsInsertable(GlobalData.EAPEventReport).ExecuteCommand() == 0)
                {
                    var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:EventReportInfo", ModuleName);
                    return eLRACK.OutOfSpace;
                }
                return eLRACK.OK;
            }

            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return eLRACK.OutOfSpace;
            }
        }
        public eERACK S2F37_EnableDisableEvent(PrimaryMessageWrapper wrapper)
        {
            try
            {
                var count = wrapper.PrimaryMessage.SecsItem!.Count;
                if (count != 2)
                {
                    LogService.Instance.Error("EnableDisableEvent Format is Error", ModuleName);
                    return eERACK.Denied;
                }
                var enable = wrapper.PrimaryMessage.SecsItem.Items[0].FirstValue<Boolean>();
                count = wrapper.PrimaryMessage.SecsItem!.Items[1].Count;
                if (count == 0)
                {
                    GlobalData.EAPEvents.ForEach(m => m.Enable = enable);
                    if (JobDBService<EventInfo>.Instance!.AsUpdateable(GlobalData.EAPEvents).ExecuteCommand() == 0)
                    {
                        var str = Utils.TryFindResource("UpdateDataFailedStr", "Update Data Failed");
                        LogService.Instance.Error($"{str}:EventInfo", ModuleName);
                        return eERACK.Denied;
                    }
                    return eERACK.OK;
                }
                List<uint> evIDs = new List<uint>();
                for (int i = 0; i < count; i++)
                {
                    var id = wrapper.PrimaryMessage.SecsItem!.Items[1][i].FirstValue<uint>();
                    evIDs.Add(id);
                }
                var result = true;
                evIDs.ForEach(id =>
                {
                    var ev = GlobalData.EAPEvents.FirstOrDefault(m => m.CEID == id);
                    if (ev == null)
                    {
                        LogService.Instance.Error($"Can not find CEID={id}");
                        result = false;
                    }
                    ev!.Enable = enable;
                });
                if (!result)
                {
                    return eERACK.Denied;
                }
                if (JobDBService<EventInfo>.Instance!.AsUpdateable(GlobalData.EAPEvents).ExecuteCommand() == 0)
                {
                    var str = Utils.TryFindResource("UpdateDataFailedStr", "Update Data Failed");
                    LogService.Instance.Error($"{str}:EventInfo", ModuleName);
                    return eERACK.Denied;
                }
                return eERACK.OK;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return eERACK.Denied;
            }

        }

        /// <summary>
        /// 处理S2F41消息
        /// </summary>
        /// <param name="wrapper"></param>
        public void S2F41_HostCommandSend(PrimaryMessageWrapper wrapper)
        {
            Task.Run(() =>
            {
                var count = wrapper.PrimaryMessage.SecsItem!.Items.Count();
                if (count != 2)
                {
                    LogService.Instance.Error("Format is not correct", ModuleName);
                    return;
                }

                var cmd = wrapper.PrimaryMessage.SecsItem!.Items[0].GetString();
                if (!Enum.TryParse<eHostCommand>(cmd, out eHostCommand hostCommand))
                {
                    LogService.Instance.Error("The Host Command is not correct", ModuleName);
                    return;
                }

                if (hostCommand == eHostCommand.PP_SELECT)
                {
                    Item item = wrapper.PrimaryMessage.SecsItem!.Items[1];
                    bool result = false;
                    int i = 0;

                    for (; i < item.Count; i++)
                    {
                        var subItem = item[i][0];
                        if (subItem.GetString().ToUpper() == "PPID")
                        {
                            result = true;
                            break;
                        }
                    }
                    if (!result)
                    {
                        LogService.Instance.Error("Can not find PPID", ModuleName);
                        return;
                    }
                    item = wrapper.PrimaryMessage.SecsItem!.Items[1][i][1];
                    GlobalData.EAPPPSelectRecipe = item.GetString();
                }
                else if (hostCommand == eHostCommand.START)
                {
                    Item item = wrapper.PrimaryMessage.SecsItem!.Items[1];
                    bool result = false;
                    int i = 0;

                    for (; i < item.Count; i++)
                    {
                        var subItem = item[i][0];
                        if (subItem.GetString().ToUpper() == "LOTID")
                        {
                            result = true;
                            break;
                        }
                    }
                    if (!result)
                    {
                        LogService.Instance.Error("Can not find LOTID", ModuleName);
                        return;
                    }
                    item = wrapper.PrimaryMessage.SecsItem!.Items[1][i][1];
                    GlobalData.EAPSelectedLot = item.GetString();
                    WeakReferenceMessenger.Default.Send<string, string>("", Commons.TOKEN_RUN_JOB_S2F41);

                }
            });
        }


        /// <summary>
        /// 获取使能的Event
        /// </summary>
        /// <returns></returns>
        public Item S2F57_GetEnableEvent()
        {
            var evs = GlobalData.EAPEvents.Where(m => m.Enable == true).ToList();
            List<Item> items = new List<Item>();
            foreach (var ev in evs)
            {
                items.Add(Item.U4(ev.CEID));
            }
            return Item.L(items);
        }

        #endregion

        #region S3

        /// <summary>
        /// S3F17消息的处理
        /// </summary>
        /// <param name="wrapper"></param>
        public Item S3F17_CarrierAction(PrimaryMessageWrapper wrapper)
        {

            Task.Run(() =>
            {
                Task.Delay(1000).Wait();
                EFEM!.LP1Task.Wait();
                EFEM!.LP2Task.Wait();
                var count = wrapper.PrimaryMessage.SecsItem!.Items.Count();
                if (count != 5)
                {
                    LogService.Instance.Error("Format is not correct", ModuleName);
                    return;
                }
                var cmd = wrapper.PrimaryMessage.SecsItem!.Items[1].GetString();              
                var carrierID = wrapper.PrimaryMessage.SecsItem!.Items[2].GetString();
                if (!GlobalData.EAPCarrierIDDict.Values.Contains(carrierID))
                {
                    LogService.Instance.Error($"Can not find {carrierID}", ModuleName);
                    return;
                }
                var loadPortNum = wrapper.PrimaryMessage.SecsItem!.Items[3].FirstValue<byte>();
                GlobalData.EAPOpenedLoadPortNum = loadPortNum;
                var tuple = new Tuple<string, byte>(cmd, loadPortNum);
                count = wrapper.PrimaryMessage.SecsItem!.Items[4].Count;

                if (count == 0)
                {
                    //未带有SlotMap
                    WeakReferenceMessenger.Default.Send<Tuple<string, byte>, string>(tuple, Commons.TOKEN_CARRIER_ACTION);
                    return;
                }
                else
                {
                    //带有SlotMap
                    GetSlotMaps(wrapper);
                    var eapMapping = "";
                    foreach (var item in GlobalData.EAPSlotMaps)
                    {
                        if (item.Presence)
                        {
                            eapMapping += "3";
                        }
                        else
                        {
                            eapMapping += "1";
                        }
                    }
                    LoadPortDevice loadPortDevice = loadPortNum == 1 ? EFEMDevice.LP1 : EFEMDevice.LP2;

                    if (eapMapping != loadPortDevice.Mapping)
                    {
                        ReportAlarm(AlarmType.SlotMapVerifyAlarm);
                        ReportSlotmapVerifyFailed(loadPortNum);
                    }
                    else
                    {
                        ReportSlotmapVerifySuccess(loadPortNum);
                    }

                }


            });

            return Item.L(
                            Item.U1(0),
                            Item.L()
                            );

        }

        public Item S3F27_ChangeAccess(PrimaryMessageWrapper wrapper)
        {
            try
            {
                var count = wrapper.PrimaryMessage.SecsItem!.Count;
                if (count != 2)
                {
                    LogService.Instance.Error("ChangeAccess Format is Error", ModuleName);
                    return Item.L(

                                     Item.U1((byte)eCAACK.InvalidDataOrArgument),
                                     Item.L()
                                     );
                }
                var tmp = wrapper.PrimaryMessage.SecsItem.Items[0].FirstValue<byte>();
                if (!Enum.TryParse<eEFEMMode>(tmp.toString(), out eEFEMMode mode))
                {
                    LogService.Instance.Error("ChangeAccess input mode is Error", ModuleName);
                    return Item.L(
                                    Item.U1((byte)eCAACK.InvalidDataOrArgument),
                                    Item.L()
                                    );
                }
                List<Item> items = new List<Item>();
                count = wrapper.PrimaryMessage.SecsItem.Items[1].Count;
                bool result = true;
                for (int i = 0; i < count; i++)
                {
                    var num = wrapper.PrimaryMessage.SecsItem.Items[1][i].FirstValue<byte>();

                    if (!EFEM!.SetMode((eLoadPort)(num), mode))
                    {
                        result = false;
                        items.add(Item.L
                                    (
                                        Item.U1((byte)(i + 1)),
                                        Item.U4((uint)eCAACK.CommandPerformedWithError),
                                        Item.A("Perform Error")
                                     ));
                    }
                    else
                    {
                        items.add(Item.L
                                    (
                                        Item.U1((byte)(i + 1)),
                                        Item.U4((byte)eCAACK.OK),
                                        Item.A("")
                                     ));
                    }

                }
                var resultItem = result ? Item.B((byte)eCAACK.OK) : Item.B((byte)eCAACK.CommandPerformedWithError);

                return Item.L(
                        resultItem,
                        Item.L(items)
                    );

            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return Item.L(
                                    Item.B((byte)eCAACK.CommandPerformedWithError),
                                    Item.L()
                                    );
            }
        }

        /// <summary>
        /// 从消息中解析出SlotMaps
        /// </summary>
        /// <param name="wrapper"></param>
        private void GetSlotMaps(PrimaryMessageWrapper wrapper)
        {
            GlobalData.EAPSlotMaps.clear();
            var count = wrapper.PrimaryMessage.SecsItem!.Items[4].Count;
            if (count != 5)
            {
                LogService.Instance.Error("SlotMap Format is Error", ModuleName);
                return;
            }
            var i = 1;
            for (; i <= 25; i++)
            {
                GlobalData.EAPSlotMaps.Add(new SlotMap()
                {
                    SlotNumber = i,
                });
            }

            Item item = null;
            bool result = false;
            for (i = 0; i < 25; i++)
            {
                item = wrapper.PrimaryMessage.SecsItem!.Items[4][i][0];
                if (item.GetString().ToUpper() == "SLOTMAP")
                {
                    result = true;
                    break;
                }
            }
            if (!result)
            {
                LogService.Instance.Error("Can not find SlotMap", ModuleName);
                return;
            }
            item = wrapper.PrimaryMessage.SecsItem!.Items[4][i][1];
            for (i = 0; i < item.Count; i++)
            {
                var slotmap = GlobalData.EAPSlotMaps[i];
                var subItem = item.Items[i];
                var num = subItem.FirstValue<byte>();
                if (num == 3)
                {
                    slotmap.Presence = true;
                }
            }
            result = false;
            for (i = 0; i < 25; i++)
            {
                item = wrapper.PrimaryMessage.SecsItem!.Items[4][i][0];
                if (item.GetString().ToUpper() == "CONTENTMAP")
                {
                    result = true;
                    break;
                }
            }
            if (!result)
            {
                LogService.Instance.Error("Can not find CONTENTMAP", ModuleName);
                return;
            }
            item = wrapper.PrimaryMessage.SecsItem!.Items[4][i][1];
            for (i = 0; i < 25; i++)
            {
                var slotmap = GlobalData.EAPSlotMaps[i];
                slotmap.Lot = item.Items[i][0].GetString();
                slotmap.WaferID = item.Items[i][1].GetString();

            }

        }

        #endregion

        public void UpdateVariableByName(eVariableName name, string value)
        {
            try
            {
                EAPEntry.Instance.ManualEvent.WaitOne();
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}-Variable Name:{name},Value:{value}", ModuleName);
                var variable = GlobalData.EAPVariables.FirstOrDefault(m => m.Name == name.toString());
                if (variable == null)
                {
                    LogService.Instance.Error($"Can not find VID Name={name}", ModuleName);
                    return;
                }
                variable.Value = value;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
            finally
            {
                EAPEntry.Instance.ManualEvent.Set();
            }
        }
        public void ReportSlotmapVerifySuccess(int loadportNum)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            EAPEntry.Instance.ReportEvent(eEventName.SlotmapVerifySuccess);
        }
        public void ReportSlotmapVerifyFailed(int loadportNum)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            EAPEntry.Instance.ReportEvent(eEventName.SlotmapVerifyFailed);
        }
        public void ReportAccessModeChanged(int loadportNum, string carrierID, int mode)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID} {mode}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            UpdateVariableByName(eVariableName.AccessMode, mode.toString());
            EAPEntry.Instance.ReportEvent(eEventName.AccessModeChanged);
        }
        public void ReportCarrierMapFailed(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.CarrierMapFailed);
        }
        public void ReportCarrierMapAvailable(int loadportNum, string carrierID, string mapping)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID} {mapping}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            UpdateVariableByName(eVariableName.SlotMap, mapping);
            EAPEntry.Instance.ReportEvent(eEventName.CarrierMapAvailable);
        }
        public void ReportCarrierDoorOpened(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.CarrierDoorOpened);
        }
        public void ReportCarrierDoorClosed(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.CarrierDoorClosed);
        }
        public void ReportCarrierDocked(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.CarrierDocked);
        }
        public void ReportCarrierUndocked(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.CarrierUndocked);
        }
        public void ReportCarrierClamped(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.CarrierClamped);
        }
        public void ReportCarrierUnclamped(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.CarrierUnclamped);
        }
        public void ReportCarrierIDAvailable(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.CarrierIDAvailable);
        }
        public void ReportCarrierIDReadFailed(int loadportNum)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            EAPEntry.Instance.ReportEvent(eEventName.CarrierIDReadFailed);
        }
        public void ReportMaterialArrived(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.MaterialArrived);
        }

        public void ReportMaterialRemoved(int loadportNum, string carrierID)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum} {carrierID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            UpdateVariableByName(eVariableName.CurrentCarrierID, carrierID);
            EAPEntry.Instance.ReportEvent(eEventName.MaterialRemoved);
        }
        public void ReportReadyToLoad(int loadportNum)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            EAPEntry.Instance.ReportEvent(eEventName.ReadyToLoad);
        }
        public void ReportReadyToUnload(int loadportNum)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{loadportNum}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, loadportNum.toString());
            EAPEntry.Instance.ReportEvent(eEventName.ReadyToUnload);
        }
        public void ReportOccupiedEvent(AutoWaferInfo wafer, eEFEMDevice location)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{wafer.WaferID} {location}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentSubstrateID, wafer.WaferID);
            UpdateVariableByName(eVariableName.CurrentSubstrateLocation, location.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.Occupied);
        }

        public void ReportInitCompletedEvent()
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}", ModuleName);
            EAPEntry.Instance.ReportEvent(eEventName.InitCompleted);
        }

        public void ReportUnoccupiedEvent(AutoWaferInfo wafer, eEFEMDevice location)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{wafer.WaferID} {location}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentSubstrateID, wafer.WaferID);
            UpdateVariableByName(eVariableName.CurrentSubstrateLocation, location.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.Unoccupied);
        }
        public void ReportWaferProcessStartEvent(AutoWaferInfo wafer)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{wafer.WaferID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentSubstrateID, wafer.WaferID);
            EAPEntry.Instance.ReportEvent(eEventName.WaferProcessStart);
        }
        public void ReportWaferProcessEndEvent(AutoWaferInfo wafer)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{wafer.WaferID}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentSubstrateID, wafer.WaferID);
            EAPEntry.Instance.ReportEvent(eEventName.WaferProcessEnd);
        }


        public void ReportControlJobSelected(ControlJob cj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentControlJob, cj.CJName);
            UpdateVariableByName(eVariableName.CurrentControlJobState, eControlJobState.SELECTED.ToString());
            UpdateVariableByName(eVariableName.CurrentLoadPortNum, cj.LoadPortNum.ToString());
            if (GlobalData.EAPCarrierIDDict.ContainsKey(cj.LoadPortNum))
            {
                UpdateVariableByName(eVariableName.CurrentCarrierID, GlobalData.EAPCarrierIDDict[cj.LoadPortNum]);
            }

            EAPEntry.Instance.ReportEvent(eEventName.ControlJobStateChanged);
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        public void ReportControlJobStart(ControlJob cj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            UpdateVariableByName(eVariableName.MachineState, eMachineState.RUN.ToString());
            UpdateVariableByName(eVariableName.CurrentControlJobState, eControlJobState.EXECUTING.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.MachineStateChanged);
            EAPEntry.Instance.ReportEvent(eEventName.ControlJobStateChanged);

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }


        public void ReportControlJobCompleted(ControlJob cj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            UpdateVariableByName(eVariableName.MachineState, eMachineState.IDLE.ToString());
            UpdateVariableByName(eVariableName.CurrentControlJobState, eControlJobState.COMPLETED.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.MachineStateChanged);
            EAPEntry.Instance.ReportEvent(eEventName.ControlJobStateChanged);

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }


        public void ReportControlJobAborted(ControlJob cj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            UpdateVariableByName(eVariableName.MachineState, eMachineState.RUN.ToString());
            UpdateVariableByName(eVariableName.CurrentControlJob, cj.CJName);
            UpdateVariableByName(eVariableName.CurrentControlJobState, eControlJobState.ABORTED.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.MachineStateChanged);
            EAPEntry.Instance.ReportEvent(eEventName.ControlJobStateChanged);

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        public void ReportProcessJobSettingUp(ProcessJob pj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentProcessJob, pj.PJName);
            UpdateVariableByName(eVariableName.CurrentProcessJobState, eProcessJobState.SETTINGUP.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.ProcessJobStateChanged);

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        public void ReportProcessJobProcessing(ProcessJob pj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentProcessJobState, eProcessJobState.PROCESSING.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.ProcessJobStateChanged);

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        public void ReportProcessJobComplete(ProcessJob pj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentProcessJobState, eProcessJobState.COMPLETED.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.ProcessJobStateChanged);

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }


        public void ReportProcessJobAbort(ProcessJob pj)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            UpdateVariableByName(eVariableName.CurrentProcessJobState, eProcessJobState.ABORTED.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.ProcessJobStateChanged);

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }


        public void ReportControlStateChange(eControlState state)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            UpdateVariableByName(eVariableName.ControlState, ((int)state).ToString());
            EAPEntry.Instance.ReportEvent(eEventName.ControlStateChanged);
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        public void ReportAlarm(AlarmType alarm, bool enable = false)
        {
          
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str} {alarm}", ModuleName);
            if (enable)
            {
                EAPEntry.Instance.ReportAlarm(alarm);
            }
            else
            {
                IsAlarmHappen = true; 
                LatestAlarm = alarm;
            }

                str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        private Item GetS16F15FormatErrorItem()
        {
            return Item.L(
              Item.L(
                  //PRJOBID
                  Item.A()
                  ),
              Item.L(
                  //ACKA
                  Item.Boolean(false),

                  Item.L(
                      Item.L(
                          //ERRORCODE
                          Item.U4(12),
                          Item.A("Format is not correct")
                          )
                      )
                  )

              );
        }
        private ControlJob? eapCJ = null;
        public Item S16F15_PRJobMultiCreate(PrimaryMessageWrapper wrapper)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            eapCJ = new ControlJob();
            eapCJ.CJGuid = Guid.NewGuid();
            eapCJ.Creator = "EAP";
            var count = wrapper.PrimaryMessage.SecsItem!.Items.Count();
            if (count != 2)
            {
                LogService.Instance.Error("Format is not correct", ModuleName);
                return GetS16F15FormatErrorItem();
            }
            var pjItems = wrapper.PrimaryMessage.SecsItem.Items[1];
            List<ProcessJob> pjList = new List<ProcessJob>();
            for (int i = 0; i < pjItems.Count; i++)
            {
                var pjItem = pjItems.Items[i];
                if (pjItem.Count != 6)
                {
                    LogService.Instance.Error("Format is not correct", ModuleName);
                    return GetS16F15FormatErrorItem();
                }
                var pjName = pjItem.Items[0].GetString();
                var carriersItem = pjItem.Items[2];
                if (carriersItem.Count == 0)
                {
                    LogService.Instance.Error("Format is not correct", ModuleName);
                    return GetS16F15FormatErrorItem();
                }
                var carrierItem = carriersItem[0];
                if (carrierItem.Count != 2)
                {
                    LogService.Instance.Error("Format is not correct", ModuleName);
                    return GetS16F15FormatErrorItem();
                }
                var carrierID = carrierItem.Items[0].GetString();
                var slotItem = carrierItem.Items[1];
                List<byte> slots = new List<byte>();
                for (int j = 0; j < slotItem.Count; j++)
                {
                    slots.add(slotItem.Items[j].FirstValue<byte>());
                }
                ProcessJob pj = new ProcessJob();
                pj.Creator = "EAP";
                pj.CJGuid = eapCJ.CJGuid;
                pj.CarrierID = carrierID;
                pj.PJGuid = Guid.NewGuid();
                pj.PJName = pjName;
                var lotNames = GlobalData.EAPSlotMaps.Where(m => slots.Contains((byte)m.SlotNumber)).Select(m => m.Lot).Distinct().ToList();
                if (lotNames.Count != 1)
                {
                    LogService.Instance.Error("Format is not correct", ModuleName);
                    return GetS16F15FormatErrorItem();
                }

                pj.Lot = new LotInfo()
                {
                    LotGuid = Guid.NewGuid(),
                    LotName = lotNames[0],
                    Slots = string.Join(",", slots.ToArray()),
                };
                pj.LotGuid = pj.Lot.LotGuid;

                //cycle信息理论上从Recipe来 //dxm
                CycleInfo cycle = new CycleInfo()
                {
                    StartTime = DateTime.Now,
                    CycleGuid = Guid.NewGuid(),
                    CycleName = "CYCLE_" + DateTime.Now.ToString("yyyy_MM_dd_HH_mm_ss"),
                    CycleTime = 1,
                    State = eCommonState.Wait.ToString(),
                };


                cycle.LotGuid = pj.Lot.LotGuid;
                pj.Lot.CycleList = new List<CycleInfo>();
                pj.Lot.CycleList.Add(cycle);

                var recipeItem = pjItem.Items[3];
                if (recipeItem.Count != 3)
                {
                    return GetS16F15FormatErrorItem();
                }
                pj.RecipeName = recipeItem.Items[1].GetString();
                pjList.add(pj);

            }
            eapCJ.PJList = pjList;
            List<Item> secsItems = new List<Item>();
            pjList.ForEach(pj =>
            {
                secsItems.add(Item.A(pj.PJName));
            });

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            return Item.L(
                Item.L(secsItems),
                Item.L(
                    Item.Boolean(true),
                    Item.L()
                    )

                );
        }

        public Item GetS14F9FormatErrorItem()
        {

            return Item.L(
                    //OBJSPEC
                    Item.A(),
                    //ATTR
                    Item.L(),
                    Item.L(
                        Item.U1(1),
                        Item.L()
                        )
                );
        }
        public Item S14F9_ControlJobCreate(PrimaryMessageWrapper wrapper)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            var count = wrapper.PrimaryMessage.SecsItem!.Items.Count();
            if (count != 3)
            {
                LogService.Instance.Error("Format is not correct", ModuleName);
                return GetS14F9FormatErrorItem();
            }
            var cjType = wrapper.PrimaryMessage.SecsItem.Items[1].GetString();
            if (cjType.ToUpper() != "ControlJob".ToUpper())
            {
                LogService.Instance.Error("Format is not correct", ModuleName);
                return GetS14F9FormatErrorItem();
            }
            var cjItem = wrapper.PrimaryMessage.SecsItem.Items[2];
            if (cjItem.Count != 7)
            {
                LogService.Instance.Error("Format is not correct", ModuleName);
                return GetS14F9FormatErrorItem();
            }
            var cjName = "";
            var carrierID = "";
            var pjName = "";
            for (int i = 0; i < cjItem.Count; i++)
            {
                var attrItem = cjItem.Items[i];
                if (attrItem.Count != 2)
                {
                    LogService.Instance.Error("Format is not correct", ModuleName);
                    return GetS14F9FormatErrorItem();
                }
                //找OBJID
                str = attrItem.Items[0].GetString();
                if (str.ToUpper() == "ObjID".ToUpper())
                {
                    cjName = attrItem.Items[1].GetString();
                }
                if (str.ToUpper() == "CarrierInputSpec".ToUpper())
                {
                    var carrierIDItem = attrItem.Items[1];
                    if (carrierIDItem.Count == 0)
                    {
                        LogService.Instance.Error("Format is not correct", ModuleName);
                        return GetS14F9FormatErrorItem();
                    }
                    carrierID = carrierIDItem.Items[0].GetString();
                }
                if (str.ToUpper() == "ProcessingCtrlSpec".ToUpper())
                {
                    var pjItem = attrItem.Items[1];
                    if (pjItem.Count != 1)
                    {
                        LogService.Instance.Error("Format is not correct", ModuleName);
                        return GetS14F9FormatErrorItem();
                    }
                    pjItem = pjItem.Items[0];
                    if (pjItem.Count != 3)
                    {
                        LogService.Instance.Error("Format is not correct", ModuleName);
                        return GetS14F9FormatErrorItem();
                    }
                    pjName = pjItem.Items[0].GetString();
                }

            }
            if (eapCJ == null)
            {
                LogService.Instance.Error("EAP Control Job is null", ModuleName);
                return GetS14F9FormatErrorItem();
            }
            eapCJ.CJName = cjName;
            eapCJ.CarrierID = carrierID;
            if (!eapCJ.PJList!.Select(m => m.PJName).ToList().Contains(pjName))
            {
                LogService.Instance.Error($"PJ Name mismatch:{pjName}", ModuleName);
                return GetS14F9FormatErrorItem();
            }

            if (eapCJ!.PJList![0].CarrierID != carrierID || !GlobalData.EAPCarrierIDDict.Values.Contains(carrierID))
            {
                LogService.Instance.Error($"CarrierID mismatch:{carrierID}", ModuleName);
                return GetS14F9FormatErrorItem();
            }
            var cj = Utils.DeepCopy(eapCJ);
            WeakReferenceMessenger.Default.Send<ControlJob, string>(cj, Commons.TOKEN_ADD_JOB_S14F9);
            eapCJ = null;

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return Item.L(
                Item.A(cj.CJName),
                cjItem,
                Item.L(
                    Item.U1(0),
                    Item.L()
                    )
                );
        }
    }
}
