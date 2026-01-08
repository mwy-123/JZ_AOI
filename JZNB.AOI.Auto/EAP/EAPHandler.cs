using Dm.util;
using Emgu.CV.Reg;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Job.EAP;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.EFEM;
using Secs4Net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using EventInfo = JZNB.AOI.Model.DbModel.Job.EAP.EventInfo;

namespace JZNB.AOI.Auto.EAP
{
    public class EAPHandler
    {
        public string ModuleName { get; set; } = "EAPHandler";
        BaseEFEMService efem;
        public EAPHandler(BaseEFEMService efem)
        {
            this.efem = efem;
        }

        public Item HandleChangeAccess(PrimaryMessageWrapper wrapper)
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

                    if (!efem!.SetMode((eLoadPort)(num), mode))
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

        public eERACK HandleEnableDisableEvent(PrimaryMessageWrapper wrapper)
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


        public eLRACK HandleLinkReport(PrimaryMessageWrapper wrapper)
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


        public eDRACK HandleDefineReport(PrimaryMessageWrapper wrapper)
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

       

    }
}
