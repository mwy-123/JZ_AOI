using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.EAP;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Measure;
using JZNB.AOI.Service.Motion;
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

    public class SequenceService : ISequenceService
    {
        /// <summary>
        /// 模块名称，打印log用
        /// </summary>
        public string ModuleName { get; set; } = "Sequence";
       

        BaseEFEMService? efem;
        EAPService eap;

        IMeasureService measure;

        IMotionService motion;
        public SequenceService(BaseEFEMService efem, EAPService eap, IMeasureService measure,IMotionService motion)
        {
            this.efem = efem;
            this.eap = eap;
            this.measure = measure;
            this.motion = motion;
        }

        public List<RuleInfo>? Rules { get; set; }
        public double AlignAngle { get; set; } = 0;

        Queue<RuleInfo> ruleQueue = new Queue<RuleInfo>();

        Queue<eStateFlow> stateQueue = new Queue<eStateFlow>();


        protected Task<bool>? AlignerTask { get; set; }
        protected Task<bool>? MeasureTask { get; set; }

        private void FillStateQueue(eSequenceStep step)
        {
            if (step == eSequenceStep.Prepare)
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
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
                stateQueue.Enqueue(eStateFlow.Measure);           //1#
                stateQueue.Enqueue(eStateFlow.CheckFlowState);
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
                stateQueue.Enqueue(eStateFlow.Measure);           //2#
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
            if (rules.Count == 0)
            {
                LogService.Instance.Warn($"Rules count is 0, no wafer to process", ModuleName);
                return false;
            }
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
                        FillStateQueue(eSequenceStep.Prepare);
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
                        if (GlobalData.EmergencyStop || GlobalData.AbortCurrentJob || GlobalData.AbortCurrentJob)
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
                        RunAlignerTask();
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
                    case eStateFlow.Measure:
                        RunMeasureTask();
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
                        FillStateQueue(eSequenceStep.Cycle);
                        break;
                    case eStateFlow.CheckFlowState:
                        if (GlobalData.EmergencyStop || GlobalData.AbortCurrentJob || GlobalData.AbortCurrentJob)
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
                        RunAlignerTask();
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
                    case eStateFlow.Measure: 
                        RunMeasureTask();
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
        private void RunAlignerTask()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            AlignerTask = Task<bool>.Run(() =>
            {
                return AlignSequence(AlignAngle);
            }).ContinueWith(t =>
            {
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (!t.Result)
                {
                    GlobalData.EmergencyStop = true;
                    LogService.Instance.Error($" GlobalData.EmergencyStop is {GlobalData.EmergencyStop}");
                }
                return true;
            });
        }
        private void RunMeasureTask()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            
            if (EFEMDevice.Stage.Wafer != null)
            {
                //dxm
                var position = GlobalData.CommonPositions.FirstOrDefault(p => p.Name == "ChuckCenter")!;
                if (position != null)
                {
                    var pos = new Position { X = position.X, Y = position.Y, Z = position.Z, Theta = position.R };
                    if (!motion.AxesAbsMove2D(pos))
                    {
                        return;
                    }
                }
                MeasureTask = Task<bool>.Run(() =>
                {
                    return measure.RunMeasure(EFEMDevice.Stage.Wafer.Recipe!);


                }).ContinueWith(t =>
                {
                    str = Utils.TryFindResource("EndStr", "End");
                    LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                    if (!t.Result)
                    {
                        GlobalData.EmergencyStop = true;
                        LogService.Instance.Error($" GlobalData.EmergencyStop is {GlobalData.EmergencyStop}");
                    }
                    return true;
                });
            }
            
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
                eap.ReportAlarm(AlarmType.JobAlarm);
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
                    Recipe = item.Recipe,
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
                    eap.ReportAlarm(AlarmType.WaferPresenceAlarm);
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
                if (!efem.Align(angle))
                {
                    return false;
                }
            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;

        }
        public bool PickFromLoadPortSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            if (GlobalData.AbortCurrentJob || GlobalData.AbortAllJob || GlobalData.CancelCarrier)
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
                eap.ReportAlarm(AlarmType.WaferPresenceAlarm);
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Instance.Error($"{str}: {tmp.InLoadPort}.{tmp.InSlot}");
                return false;
            }
            if (armDevice.Wafer != null)
            {
                eap.ReportAlarm(AlarmType.WaferPresenceAlarm);
                str = Utils.TryFindResource("WaferPresentOnStr", "Wafer present on");
                LogService.Instance.Error($"{str} {arm}");
                return false;
            }
            var result = efem!.PickFromLoadPort(arm, wafer.InLoadPort, wafer.InSlot);
            if (result)
            {
                wafer.Recipe = tmp.Recipe;
                wafer.IsLoaded = true;
                wafer.IsUnloaded = false;
                wafer.CycleNumber = tmp.CycleNumber;
                armDevice.Wafer = wafer;
                lpDevice.Wafers.Remove(wafer);
                WeakReferenceMessenger.Default.Send<AutoWaferInfo, string>(wafer, Commons.TOKEN_UPDATE_SLOT);
                if (!UpdateWaferPresence(wafer, occupyPos))
                {
                    eap.ReportAlarm(AlarmType.ComToDBAlarm);
                    return false;
                }
                eap.ReportOccupiedEvent(wafer, occupyPos);
                eap.ReportUnoccupiedEvent(wafer, unoccupyPos);
                eap.ReportWaferProcessStartEvent(wafer);

            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);

            return result;

        }
        private bool UpdateWaferPresence(AutoWaferInfo wafer, eEFEMDevice device)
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
                eap.ReportAlarm(AlarmType.PickAndPlaceAlarm);
                var tmp = Utils.TryFindResource("WaferNotPresentOnStr", "Wafer not present on");
                LogService.Instance.Error($"{tmp} {arm}");
                return false;
            }


            LoadPortDevice lpDevice = armDevice.Wafer.OutLoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;
            eEFEMDevice occupyPos = armDevice.Wafer.OutLoadPort == eLoadPort.LP1 ? eEFEMDevice.LP1 : eEFEMDevice.LP2;
            var wafer = lpDevice.Wafers.FirstOrDefault(m => m.InSlot == armDevice.Wafer.OutSlot);
            if (wafer != null)
            {
                eap.ReportAlarm(AlarmType.WaferPresenceAlarm);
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
                    eap.ReportAlarm(AlarmType.ComToDBAlarm);
                    return false;
                }
                WeakReferenceMessenger.Default.Send<AutoWaferInfo, string>(armDevice.Wafer, Commons.TOKEN_UPDATE_SLOT);
                lpDevice.Wafers.Add(armDevice.Wafer!);
                eap.ReportOccupiedEvent(armDevice.Wafer, occupyPos);
                eap.ReportUnoccupiedEvent(armDevice.Wafer, unoccupyPos);
                eap.ReportWaferProcessEndEvent(armDevice.Wafer);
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
                        eap.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    EFEMDevice.Aligner.Wafer = armDevice.Wafer;
                    armDevice.Wafer = null;
                    eap.ReportOccupiedEvent(EFEMDevice.Aligner.Wafer, eEFEMDevice.ALIGNER);
                    eap.ReportUnoccupiedEvent(EFEMDevice.Aligner.Wafer, unoccupyPos);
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
                if (AlignerTask != null && !AlignerTask.Result)
                {
                    LogService.Instance.Debug($"AlignerTask.Result is {AlignerTask.Result}");
                    return false;
                }
                var result = efem!.PickFromAligner(arm, EFEMDevice.Aligner.Wafer.InSlot);
                if (result)
                {
                    if (!UpdateWaferPresence(EFEMDevice.Aligner.Wafer, pos))
                    {
                        eap.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    armDevice.Wafer = EFEMDevice.Aligner.Wafer;
                    armDevice.Wafer.IsAligned = true;
                    EFEMDevice.Aligner.Wafer = null;
                    eap.ReportOccupiedEvent(armDevice.Wafer, pos);
                    eap.ReportUnoccupiedEvent(armDevice.Wafer, eEFEMDevice.ALIGNER);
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
                        eap.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    armDevice.Wafer.IsFliped = !armDevice.Wafer.IsFliped;
                    EFEMDevice.Flipper.Wafer = armDevice.Wafer;
                    armDevice.Wafer = null;
                    eap.ReportOccupiedEvent(EFEMDevice.Flipper.Wafer, eEFEMDevice.FLIPPER);
                    eap.ReportUnoccupiedEvent(EFEMDevice.Flipper.Wafer, unoccupyPos);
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
                        eap.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    armDevice.Wafer = EFEMDevice.Flipper.Wafer;
                    EFEMDevice.Flipper.Wafer = null;
                    eap.ReportOccupiedEvent(armDevice.Wafer, pos);
                    eap.ReportUnoccupiedEvent(armDevice.Wafer, eEFEMDevice.FLIPPER);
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
                if(GlobalData.CommonConfig.ACSEnable)
                {
                    if (!motion.AxesAbsMove2D(GlobalData.StageLoadPosition!))
                    {
                        return false;
                    }

                    if (!motion.AxisR!.MoveAbsolute(GlobalData.StageLoadPosition!.Theta))
                    {
                        return false;
                    }

                    if (!motion.IoControl!.SetPinCylinderUp(true))
                    {
                        return false;
                    }
                    if (!motion.IoControl.SetLLDoorOpen(true))
                    {
                        return false;
                    }
                }
                
                var result = efem!.PlaceToStage(arm, armDevice.Wafer.InSlot);
                if (result)
                {
                    if (!UpdateWaferPresence(armDevice.Wafer, eEFEMDevice.STAGE))
                    {
                        eap.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    EFEMDevice.Stage.Wafer = armDevice.Wafer;
                    armDevice.Wafer = null;
                    eap.ReportOccupiedEvent(EFEMDevice.Stage.Wafer, eEFEMDevice.STAGE);
                    eap.ReportUnoccupiedEvent(EFEMDevice.Stage.Wafer, unoccupyPos);

                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                if(!result)
                {
                    return false; 
                }
                if (GlobalData.CommonConfig.ACSEnable)
                {
                    if (!motion.IoControl!.SetTopPinVacuoAttach(true))
                    {
                        return false;
                    }

                    if (!motion.IoControl!.SetPinCylinderUp(false))
                    {
                        return false;
                    }


                    if (!motion.IoControl.SetTopPinVacuoAttach(false))
                    {
                        return false;
                    }

                    if (!motion.IoControl!.SetAttachWafer_12Inch())
                    {
                        return false;
                    }

                }

                return true;
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;

        }

        public bool PickFromStageSequence(eARM arm)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            if (MeasureTask != null && !MeasureTask.Result)
            {
                LogService.Instance.Debug($"MeasureTask.Result is {MeasureTask.Result}");
                return false;
            }
            if (GlobalData.CommonConfig.ACSEnable)
            {
                if (!motion.AxesAbsMove2D(GlobalData.StageLoadPosition!))
                {
                    return false;
                }

                if (!motion.AxisR!.MoveAbsolute(GlobalData.StageLoadPosition!.Theta))
                {
                    return false;
                }

                if (!motion.IoControl!.SetDetachWafer_12Inch())
                {
                    return false;
                }

                if (!motion.IoControl!.SetPinCylinderUp(true))
                {
                    return false;
                }

                if (!motion.IoControl.SetLLDoorOpen(true))
                {
                    return false;
                }
            }
              

            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            eEFEMDevice pos = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
            if (armDevice.Wafer == null && EFEMDevice.Stage.Wafer != null)
            {
                if (!efem!.GoToStage(arm))
                {
                    eap.ReportAlarm(AlarmType.GoToAlarm);
                    return false;
                }
                var result = efem!.PickFromStage(arm, EFEMDevice.Stage.Wafer.InSlot);
                if (result)
                {
                    if (!UpdateWaferPresence(EFEMDevice.Stage.Wafer, pos))
                    {
                        eap.ReportAlarm(AlarmType.ComToDBAlarm);
                        return false;
                    }
                    armDevice.Wafer = EFEMDevice.Stage.Wafer;
                    armDevice.Wafer.IsMeasured = true;
                    EFEMDevice.Stage.Wafer = null;
                    eap.ReportOccupiedEvent(armDevice.Wafer, pos);
                    eap.ReportUnoccupiedEvent(armDevice.Wafer, eEFEMDevice.STAGE);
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



    }
}
