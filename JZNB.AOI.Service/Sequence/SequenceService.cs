using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.EFEM;
using Microsoft.IdentityModel.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;

namespace JZNB.AOI.Service.Sequence
{
    public enum eStateFlow
    {
        Init,
        CheckFlowState,
        PickFromLoadPort_ARM1,
        PickFromLoadPort_ARM2,
        PlaceToAligner_ARM1,
        PlaceToAligner_ARM2,
        Align,
        PickFromAligner_ARM1,
        PickFromAligner_ARM2,
        PickFromFlipper_ARM1,
        PickFromFlipper_ARM2,
        PlaceToFlipper_ARM1,
        PlaceToFlipper_ARM2,
        PlaceToStage_ARM1,
        PlaceToStage_ARM2,
        PickFromStage_ARM1,
        PickFromStage_ARM2,
        PlaceToLoadPort_ARM1,
        PlaceToLoadPort_ARM2,
        Quit,
    }

    public enum eSequenceStep
    {
        StepOne,
        StepTwo
    }
    public class SequenceService : ISequenceService
    {
        public Action<eVariableName, string> UpdateVariableAction { get; set; }
        /// <summary>
        /// 模块名称，打印log用
        /// </summary>
        public string ModuleName { get; set; } = "Sequence";

        BaseEFEMService? efem;
        public SequenceService(BaseEFEMService efem)
        {
            this.efem = efem;
        }

        public List<RuleInfo>? Rules { get; set; }
        public double AlignAngle { get; set; } = 0;

        Queue<RuleInfo> ruleQueue = new Queue<RuleInfo>();

        Queue<eStateFlow> stateQueue = new Queue<eStateFlow>();

        private void FillStateQueue(eSequenceStep step)
        {
            if (step == eSequenceStep.StepOne)
            {
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PickFromLoadPort_ARM1);       //1#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PlaceToAligner_ARM1);         //1#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.Align);                       //1#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PickFromLoadPort_ARM1);       //2#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PickFromAligner_ARM2);        //1#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PlaceToAligner_ARM1);         //2#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.Align);                       //2#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                //stateQueue.Enqueue(eStateFlow.PlaceToFlipper_ARM2);         //1#
                //stateQueue.Enqueue(eStateFlow.CheckFlowState);
                //stateQueue.Enqueue(eStateFlow.PickFromFlipper_ARM2);        //1#
                //stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PlaceToStage_ARM2);           //1#
                stateQueue.Enqueue(eStateFlow.Quit);
            }
            else
            {
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PickFromLoadPort_ARM1);       //3#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PickFromAligner_ARM2);        //2#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PlaceToAligner_ARM1);          //3#                 
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.Align);                        //3#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                //stateQueue.Enqueue(eStateFlow.PlaceToFlipper_ARM2);         //2#
                //stateQueue.Enqueue(eStateFlow.CheckFlowState);
                //stateQueue.Enqueue(eStateFlow.PickFromFlipper_ARM2);        //2#
                //stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PickFromStage_ARM1);          //1#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PlaceToStage_ARM2);           //2#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                //stateQueue.Enqueue(eStateFlow.PlaceToFlipper_ARM1);         //1#                
                //stateQueue.Enqueue(eStateFlow.CheckFlowState);
                //stateQueue.Enqueue(eStateFlow.PickFromFlipper_ARM1);        //1#
                //stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.PlaceToLoadPort_ARM1);        //1#

            }

        }
        public bool RunSequence(List<RuleInfo> rules)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            this.Rules = rules;

            stateQueue.Enqueue(eStateFlow.Init);
            //第一步
            while (true)
            {
                var state = stateQueue.Dequeue();
                if (state == eStateFlow.Quit)
                {
                    break;
                }
                switch (state)
                {
                    case eStateFlow.Init:
                        InitDeviceState();
                        FillStateQueue(eSequenceStep.StepOne);
                        if (!FillRuleQueue())
                        {
                            return false;
                        }
                        if (!CheckHardware())
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.CheckFlowState:
                        if (GlobalData.EmergencyStop)
                        {
                            return false;
                        }
                        GlobalData.JobEvent.WaitOne();
                        break;
                    case eStateFlow.PickFromLoadPort_ARM1:
                        if (!PickFromLoadPortSequence(eARM.ARM1))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.PlaceToAligner_ARM1:
                        if (!PlaceToAlignerSequence(eARM.ARM1))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.Align:
                        if (!AlignSequence(AlignAngle))
                        {
                            return false;
                        }

                        break;
                    case eStateFlow.PickFromAligner_ARM2:
                        if (!PickFromAlignerSequence(eARM.ARM2))
                        {
                            return false;
                        }

                        break;
                    case eStateFlow.PlaceToFlipper_ARM2:
                        if (!PlaceToFlipperSequence(eARM.ARM2))
                        {
                            return false;
                        }
                        break;

                    case eStateFlow.PickFromFlipper_ARM2:

                        if (!PickFromFlipperSequence(eARM.ARM2))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.PlaceToStage_ARM2:
                        if (!PlaceToStageSequence(eARM.ARM2))
                        {
                            return false;
                        }
                        break;
                }

            }

            stateQueue.Clear();
            stateQueue.Enqueue(eStateFlow.Init);
            while (true)
            {
                var state = stateQueue.Dequeue();
                if (state == eStateFlow.Quit)
                {
                    break;
                }
                switch (state)
                {
                    case eStateFlow.Init:
                        FillStateQueue(eSequenceStep.StepTwo);
                        break;
                    case eStateFlow.CheckFlowState:
                        if (GlobalData.EmergencyStop)
                        {
                            return false;
                        }
                        if (!HasWaferInFlow())
                        {
                            stateQueue.Clear();
                            stateQueue.Enqueue(eStateFlow.Quit);
                        }
                        GlobalData.JobEvent.WaitOne();
                        break;
                    case eStateFlow.PickFromLoadPort_ARM1:
                        if (!PickFromLoadPortSequence(eARM.ARM1))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.PickFromAligner_ARM2:
                        if (!PickFromAlignerSequence(eARM.ARM2))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.PlaceToAligner_ARM1:
                        if (!PlaceToAlignerSequence(eARM.ARM1))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.Align:
                        if (!AlignSequence(AlignAngle))
                        {
                            return false;
                        }
                        break;

                    case eStateFlow.PlaceToFlipper_ARM2:
                        if (!PlaceToFlipperSequence(eARM.ARM2))
                        {
                            return false;
                        }
                        break;

                    case eStateFlow.PickFromFlipper_ARM2:

                        if (!PickFromFlipperSequence(eARM.ARM2))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.PickFromStage_ARM1:
                        if (!PickFromStageSequence(eARM.ARM1))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.PlaceToStage_ARM2:
                        if (!PlaceToStageSequence(eARM.ARM2))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.PlaceToFlipper_ARM1:
                        if (!PlaceToFlipperSequence(eARM.ARM1))
                        {
                            return false;
                        }
                        break;

                    case eStateFlow.PickFromFlipper_ARM1:

                        if (!PickFromFlipperSequence(eARM.ARM1))
                        {
                            return false;
                        }
                        break;
                    case eStateFlow.PlaceToLoadPort_ARM1:
                        if (!PlaceToLoadPortSequence(eARM.ARM1))
                        {
                            return false;
                        }
                        stateQueue.Enqueue(eStateFlow.Init);
                        break;
                }
            }

            str = Utils.TryFindResource("SucceedStr", "Succeed");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }
        private bool HasWaferInFlow()
        {
            return ruleQueue.Count > 0 ||
                  EFEMDevice.ARM1.Wafer != null ||
                  EFEMDevice.ARM2.Wafer != null ||
                  EFEMDevice.Aligner.Wafer != null ||
                  EFEMDevice.Flipper.Wafer != null ||
                  EFEMDevice.Stage.Wafer != null;
        }

        private bool FillRuleQueue()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            ruleQueue.Clear();
            if (this.Rules!.Count == 0)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.JobAlarm);
                str = Utils.TryFindResource("RulesAreEmptyStr", "Input Rules are empty");
                LogService.Instance.Error(str, ModuleName);
                return false;
            }
            foreach (var item in Rules)
            {
                ruleQueue.Enqueue(new RuleInfo()
                {
                    InSlot = item.InSlot,
                    OutSlot = item.OutSlot,
                    InLoadPort = item.InLoadPort,
                    OutLoadPort = item.OutLoadPort,
                });
            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }



        private void InitDeviceState()
        {
            EFEMDevice.ARM1.Wafer = null;
            EFEMDevice.ARM2.Wafer = null;
            EFEMDevice.Aligner.Wafer = null;
            EFEMDevice.Flipper.Wafer = null;
            EFEMDevice.Stage.Wafer = null;

            EFEMDevice.LP1.UpdateWaferInfo();
            EFEMDevice.LP2.UpdateWaferInfo();
        }

        private bool CheckHardware()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            str = Utils.TryFindResource("WaferPresentOnStr", "Wafer present on");
            if (!efem!.TrackState(out bool arm1Present, out bool arm2Present, out bool alignerPresent))
            {
                if (arm1Present)
                {
                    LogService.Instance.Error($"{str} ARM1", ModuleName);
                }
                if (arm2Present)
                {
                    LogService.Instance.Error($"{str} ARM2", ModuleName);
                }
                if (alignerPresent)
                {
                    LogService.Instance.Error($"{str} Aligner", ModuleName);
                }
                if (arm1Present || arm2Present || alignerPresent)
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.WaferPresenceAlarm);
                    return false;
                }
            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }

        public bool AlignSequence(double angle = 0)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            if (EFEMDevice.Aligner.Wafer != null)
            {
                if (!efem!.SetAlignAngle(angle))
                {
                    return false;
                }
                if (!efem.Align())
                {
                    return false;
                }
            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}");
            return true;

        }
        public bool PickFromLoadPortSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            if (GlobalData.AbortCurrentJob || GlobalData.AbortAllJob)
            {
                str = Utils.TryFindResource("ClearQueueStr", "Clear queue");
                LogService.Instance.Info(str, ModuleName);
                ruleQueue.Clear();
            }
            if (ruleQueue.Count == 0)
            {
                return true;
            }
            var tmp = ruleQueue.Dequeue();


            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            eEFEMDevice occupyPos = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
            eEFEMDevice unoccupyPos = tmp.InLoadPort == eLoadPort.LP1 ? eEFEMDevice.LP1 : eEFEMDevice.LP2;
            LoadPortDevice lpDevice = tmp.InLoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;
            var wafer = lpDevice.Wafers.FirstOrDefault(m => m.InSlot == tmp.InSlot);
            if (wafer == null)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.WaferPresenceAlarm);
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Instance.Error($"{str}: {tmp.InLoadPort}.{tmp.InSlot}");
                return false;
            }
            if (armDevice.Wafer != null)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.WaferPresenceAlarm);
                str = Utils.TryFindResource("WaferPresentOnStr", "Wafer present on");
                LogService.Instance.Error($"{str} {arm}");
                return false;
            }
            var result = efem!.PickFromLoadPort(arm, wafer.InLoadPort, wafer.InSlot);
            if (result)
            {
                wafer.IsLoaded = true;
                wafer.IsUnloaded = false;
                armDevice.Wafer = wafer;
                lpDevice.Wafers.Remove(wafer);
                WeakReferenceMessenger.Default.Send<WaferInfo, string>(wafer, Commons.TOKEN_UPDATE_SLOT);
                if (!UpdateWaferPresence(wafer, occupyPos))
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.ComToDBAlarm);
                    return false;
                }
                ReportOccupiedEvent(wafer, occupyPos);
                ReportUnOccupiedEvent(wafer, unoccupyPos);

            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}");

            return result;

        }
        private bool UpdateWaferPresence(WaferInfo wafer, eEFEMDevice device)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                var tmp = JobDBService<WaferPresence>.Instance!.AsQueryable()
                    .First(m => m.InLoadPort == wafer.InLoadPort.ToString() && m.InSlot == wafer.InSlot);
                if (tmp == null)
                {
                    str = Utils.TryFindResource("CannotFindWaferStr", "Can not Find Wafer");
                    LogService.Instance.Error($"{str}:{wafer.InLoadPort}-{wafer.InSlot}", ModuleName);
                    return false;
                }
                tmp.Position = device.ToString();
                if (JobDBService<WaferPresence>.Instance!.AsUpdateable(tmp).ExecuteCommand() == 0)
                {
                    str = Utils.TryFindResource("UpdateWaferPresenceFailedStr", "Update Wafer Presence Failed");
                    LogService.Instance.Error(str, ModuleName);
                    return false;
                }

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Exception:{ex}", ModuleName);
                return false;
            }

        }
        public bool PlaceToLoadPortSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            eEFEMDevice unoccupyPos = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            if (armDevice.Wafer == null)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.PickAndPlaceAlarm);
                var tmp = Utils.TryFindResource("WaferNotPresentOnStr", "Wafer not present on");
                LogService.Instance.Error($"{tmp} {arm}");
                return false;
            }


            LoadPortDevice lpDevice = armDevice.Wafer.OutLoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;
            eEFEMDevice occupyPos = armDevice.Wafer.OutLoadPort == eLoadPort.LP1 ? eEFEMDevice.LP1 : eEFEMDevice.LP2;
            var wafer = lpDevice.Wafers.FirstOrDefault(m => m.InSlot == armDevice.Wafer.OutSlot);
            if (wafer != null)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.WaferPresenceAlarm);
                str = Utils.TryFindResource("WaferPresentOnStr", "Wafer present on");
                LogService.Instance.Error($"{str} {armDevice.Wafer.OutLoadPort}.{armDevice.Wafer.OutSlot}");
                return false;
            }
            var result = efem!.PlaceToLoadPort(arm, armDevice.Wafer.OutLoadPort, armDevice.Wafer.OutSlot);
            if (result)
            {
                armDevice.Wafer.IsUnloaded = true;
                if (!UpdateWaferPresence(armDevice.Wafer, occupyPos))
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.ComToDBAlarm);
                    return false;
                }
                WeakReferenceMessenger.Default.Send<WaferInfo, string>(armDevice.Wafer, Commons.TOKEN_UPDATE_SLOT);
                lpDevice.Wafers.Add(armDevice.Wafer!);
                ReportOccupiedEvent(armDevice.Wafer, occupyPos);
                ReportUnOccupiedEvent(armDevice.Wafer, unoccupyPos);
                armDevice.Wafer = null;
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            return result;

        }


        public bool PlaceToAlignerSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            eEFEMDevice unoccupyPos = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            if (armDevice.Wafer != null && !armDevice.Wafer.IsAligned && EFEMDevice.Aligner.Wafer == null)
            {
                var result = efem!.PlaceToAligner(arm, armDevice.Wafer.InSlot);
                if (result)
                {
                    if (!UpdateWaferPresence(armDevice.Wafer, eEFEMDevice.ALIGNER))
                    {
                        EAPEntry.Instance.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    EFEMDevice.Aligner.Wafer = armDevice.Wafer;
                    armDevice.Wafer = null;
                    ReportOccupiedEvent(EFEMDevice.Aligner.Wafer, eEFEMDevice.ALIGNER);
                    ReportUnOccupiedEvent(EFEMDevice.Aligner.Wafer, unoccupyPos);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return result;
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;

        }

        public bool PickFromAlignerSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            eEFEMDevice pos = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
            if (armDevice.Wafer == null && EFEMDevice.Aligner.Wafer != null)
            {
                var result = efem!.PickFromAligner(arm, EFEMDevice.Aligner.Wafer.InSlot);
                if (result)
                {
                    if (!UpdateWaferPresence(EFEMDevice.Aligner.Wafer, pos))
                    {
                        EAPEntry.Instance.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    armDevice.Wafer = EFEMDevice.Aligner.Wafer;
                    armDevice.Wafer.IsAligned = true;
                    EFEMDevice.Aligner.Wafer = null;
                    ReportOccupiedEvent(armDevice.Wafer, pos);
                    ReportUnOccupiedEvent(armDevice.Wafer, eEFEMDevice.ALIGNER);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }

        public bool PlaceToFlipperSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            eEFEMDevice unoccupyPos = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;

            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            if (armDevice.Wafer != null && EFEMDevice.Flipper.Wafer == null)
            {
                var result = efem!.PlaceToFlipper(arm, armDevice.Wafer.InSlot);
                if (result)
                {
                    if (!UpdateWaferPresence(armDevice.Wafer, eEFEMDevice.FLIPPER))
                    {
                        EAPEntry.Instance.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    armDevice.Wafer.IsFliped = !armDevice.Wafer.IsFliped;
                    EFEMDevice.Flipper.Wafer = armDevice.Wafer;
                    armDevice.Wafer = null;
                    ReportOccupiedEvent(EFEMDevice.Flipper.Wafer, eEFEMDevice.FLIPPER);
                    ReportUnOccupiedEvent(EFEMDevice.Flipper.Wafer, unoccupyPos);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }

        public bool PickFromFlipperSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            eEFEMDevice pos = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
            if (armDevice.Wafer == null && EFEMDevice.Flipper.Wafer != null)
            {
                var result = efem!.PickFromFlipper(arm, EFEMDevice.Flipper.Wafer.InSlot);
                if (result)
                {
                    if (!UpdateWaferPresence(EFEMDevice.Flipper.Wafer, pos))
                    {
                        EAPEntry.Instance.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    armDevice.Wafer = EFEMDevice.Flipper.Wafer;
                    EFEMDevice.Flipper.Wafer = null;
                    ReportOccupiedEvent(armDevice.Wafer, pos);
                    ReportUnOccupiedEvent(armDevice.Wafer, eEFEMDevice.FLIPPER);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }

        public bool PlaceToStageSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            eEFEMDevice unoccupyPos = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;

            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            if (armDevice.Wafer != null && !armDevice.Wafer.IsMeasured && EFEMDevice.Stage.Wafer == null)
            {
                var result = efem!.PlaceToStage(arm, armDevice.Wafer.InSlot);
                if (result)
                {
                    if (!UpdateWaferPresence(armDevice.Wafer, eEFEMDevice.STAGE))
                    {
                        EAPEntry.Instance.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    EFEMDevice.Stage.Wafer = armDevice.Wafer;
                    armDevice.Wafer = null;
                    ReportOccupiedEvent(EFEMDevice.Stage.Wafer, eEFEMDevice.STAGE);
                    ReportUnOccupiedEvent(EFEMDevice.Stage.Wafer, unoccupyPos);

                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;

        }

        public bool PickFromStageSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;          
            eEFEMDevice pos = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
            if (armDevice.Wafer == null && EFEMDevice.Stage.Wafer != null)
            {
                var result = efem!.PickFromStage(arm, EFEMDevice.Stage.Wafer.InSlot);
                if (result)
                {
                    if (!UpdateWaferPresence(EFEMDevice.Stage.Wafer, pos))
                    {
                        EAPEntry.Instance.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    armDevice.Wafer = EFEMDevice.Stage.Wafer;
                    armDevice.Wafer.IsMeasured = true;
                    EFEMDevice.Stage.Wafer = null;
                    ReportOccupiedEvent(armDevice.Wafer, pos);
                    ReportUnOccupiedEvent(armDevice.Wafer, eEFEMDevice.STAGE);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }

        private void ReportOccupiedEvent(WaferInfo wafer,eEFEMDevice location)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{wafer.WaferID} {location}",ModuleName);
            UpdateVariableAction?.Invoke(eVariableName.CurrentSubstrateID, wafer.WaferID);
            UpdateVariableAction?.Invoke(eVariableName.CurrentSubstrateLocation, location.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.Occupied);
        }

        private void ReportUnOccupiedEvent(WaferInfo wafer, eEFEMDevice location)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{wafer.WaferID} {location}",ModuleName);
            UpdateVariableAction?.Invoke(eVariableName.CurrentSubstrateID, wafer.WaferID);
            UpdateVariableAction?.Invoke(eVariableName.CurrentSubstrateLocation, location.ToString());
            EAPEntry.Instance.ReportEvent(eEventName.Unoccupied);
        }


    }
}
