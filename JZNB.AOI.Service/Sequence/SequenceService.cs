using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Service.EFEM;
using Microsoft.IdentityModel.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Sequence
{
    public class SequenceService:ISequenceService
    {
        IEfemService efem;
        public SequenceService(IEfemService efem)
        {
            this.efem = efem;
        }

        public List<RuleInfo> Rules { get; set; }

        Queue<RuleInfo> runQueue = new Queue<RuleInfo>();
        public bool RunSequence(List<RuleInfo> rules)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            this.Rules = rules;
            if (GlobalData.StopSequence)
            {
                return false;
            }
            Init();
            if (!FillQueue())
            {
                return false;
            }
            if (!CheckHardware())
            {
                return false;
            }

            if (!RunSequencyStepOne())
            {
                return false;
            }
            bool exist = runQueue.Count > 0 ||
                 EFEMDevice.ARM1.Wafer != null ||
                 EFEMDevice.ARM2.Wafer != null ||
                 EFEMDevice.Aligner.Wafer != null ||
                 EFEMDevice.Flipper.Wafer != null ||
                 EFEMDevice.Stage.Wafer != null;
            if (GlobalData.StopSequence)
            {
                return false;
            }
            while (exist)
            {
                if (!RunSequencyStepTwo())
                {
                    return false;
                }
                exist = runQueue.Count > 0 ||
                 EFEMDevice.ARM1.Wafer != null ||
                 EFEMDevice.ARM2.Wafer != null ||
                 EFEMDevice.Aligner.Wafer != null ||
                 EFEMDevice.Flipper.Wafer != null ||
                 EFEMDevice.Stage.Wafer != null;
            }
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} succeed");
            return true;
        }

        private bool FillQueue()
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            runQueue.Clear();
            if (this.Rules!.Count == 0)
            {
                LogService.Instance.Error("Run slot recipes is empty");
                return false;
            }
            foreach (var item in Rules)
            {
                runQueue.Enqueue(new RuleInfo()
                {
                    InSlot = item.InSlot,
                    OutSlot = item.OutSlot,
                    InLoadPort = item.InLoadPort,
                    OutLoadPort = item.OutLoadPort,
                });
            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            return true;
        }

        private bool RunSequencyStepOne()
        {

            if (!PickFromLoadPortSequence(eARM.ARM1)) //1# ARM1
            {
                return false;
            }
            if (!PlaceToAlignerSequence(eARM.ARM1))//1# ALIGNER
            {
                return false;
            }

            //ALIGN HERE

            if (!PickFromLoadPortSequence(eARM.ARM1))//2# ARM1
            {
                return false;
            }
            if (!PickFromAlignerSequence(eARM.ARM2))//1# ARM2
            {
                return false;
            }
            if (!PlaceToAlignerSequence(eARM.ARM1))//2# ALIGNER
            {
                return false;
            }
            //ALIGN HERE

            if (!PlaceToFlipperSequence(eARM.ARM2))//1# FLIPPER
            {
                return false;
            }
            if (!PickFromFlipperSequence(eARM.ARM2))//1# ARM2
            {
                return false;
            }

            if (!PlaceToStageSequence(eARM.ARM2))//1# STAGE
            {
                return false;
            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");
            return true;
        }


        private bool RunSequencyStepTwo()
        {

            if (!PickFromLoadPortSequence(eARM.ARM1)) //3# ARM1
            {
                return false;
            }
            if (!PickFromAlignerSequence(eARM.ARM2))//2# ARM2
            {
                return false;
            }

            if (!PlaceToAlignerSequence(eARM.ARM1))//3# ALIGNER
            {
                return false;
            }

            //ALIGN HERE

            if (!PlaceToFlipperSequence(eARM.ARM2))//2# FLIPPER
            {
                return false;
            }
            if (!PickFromFlipperSequence(eARM.ARM2))//2# ARM2
            {
                return false;
            }
            if (!PickFromStageSequence(eARM.ARM1))//1# ARM1
            {
                return false;
            }

            if (!PlaceToStageSequence(eARM.ARM2))//2# ARM2
            {
                return false;
            }
            if (!PlaceToFlipperSequence(eARM.ARM1))//1# ARM1
            {
                return false;
            }
            if (!PickFromFlipperSequence(eARM.ARM1))//1# ARM1
            {
                return false;
            }
            if (!PlaceToLoadPortSequence(eARM.ARM1))//1# LOADPORT
            {
                return false;
            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");
            return true;
        }

        private void Init()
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
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            if (!efem.TrackState(out bool arm1Present, out bool arm2Present, out bool alignerPresent))
            {
                if (arm1Present)
                {
                    LogService.Instance.Error("Wafer exists on ARM1");
                }
                if (arm2Present)
                {
                    LogService.Instance.Error("Wafer exists on ARM2");
                }
                if (alignerPresent)
                {
                    LogService.Instance.Error("Wafer exists on Aligner");
                }
                if (arm1Present || arm2Present || alignerPresent)
                {
                    return false;
                }
            }
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");
            return true;
        }

        public bool PickFromLoadPortSequence(eARM arm)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            if (GlobalData.StopSequence)
            {
                return false;
            }
            if (GlobalData.AbortCurrentSequence)
            {
                LogService.Instance.Info("Clear run queue");
                runQueue.Clear();
            }
            if (runQueue.Count == 0)
            {
                return true;
            }
            var tmp = runQueue.Dequeue();


            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            LoadPortDevice lpDevice = tmp.InLoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;
            var wafer = lpDevice.Wafers.FirstOrDefault(m => m.InSlot == tmp.InSlot);
            if (wafer == null)
            {
                LogService.Instance.Error($"Can not find in {tmp.InLoadPort}.{tmp}");
                return false;
            }
            if (armDevice.Wafer != null)
            {
                LogService.Instance.Error($"Wafer exists on {arm}");
                return false;
            }
            var result = efem.PickFromLoadPort(arm, wafer.InLoadPort, wafer.InSlot);
            if (result)
            {
                wafer.IsLoaded = true;
                wafer.IsUnloaded = false;
                armDevice.Wafer = wafer;
                lpDevice.Wafers.Remove(wafer);
                WeakReferenceMessenger.Default.Send<WaferInfo, string>(wafer, GlobalData.TOKEN_UPDATE_SLOT);

            }
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");

            return result;

        }

        public bool PlaceToLoadPortSequence(eARM arm)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            if (GlobalData.StopSequence)
            {
                return false;
            }
            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;
            if (armDevice.Wafer == null)
            {
                LogService.Instance.Error($"No wafer exist on {arm}");
                return false;
            }


            LoadPortDevice lpDevice = armDevice.Wafer.OutLoadPort == eLoadPort.LP1 ? EFEMDevice.LP1 : EFEMDevice.LP2;

            var wafer = lpDevice.Wafers.FirstOrDefault(m => m.InSlot == armDevice.Wafer.OutSlot);
            if (wafer != null)
            {
                LogService.Instance.Error($"Wafer exists on {armDevice.Wafer.OutLoadPort}.{armDevice.Wafer.OutSlot}");
                return false;
            }
            var result = efem.PlaceToLoadPort(arm, armDevice.Wafer.OutLoadPort, armDevice.Wafer.OutSlot);
            if (result)
            {
                armDevice.Wafer.IsUnloaded = true;
                WeakReferenceMessenger.Default.Send<WaferInfo, string>(armDevice.Wafer, GlobalData.TOKEN_UPDATE_SLOT);
                lpDevice.Wafers.Add(armDevice.Wafer!);
                armDevice.Wafer = null;


            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");

            return result;

        }


        public bool PlaceToAlignerSequence(eARM arm)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            if (GlobalData.StopSequence)
            {
                return false;
            }
            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;

            if (armDevice.Wafer != null && !armDevice.Wafer.IsAligned && EFEMDevice.Aligner.Wafer == null)
            {
                var result = efem.PlaceToAligner(arm, armDevice.Wafer.InSlot);
                if (result)
                {
                    EFEMDevice.Aligner.Wafer = armDevice.Wafer;
                    armDevice.Wafer = null;
                }
                var msg = result ? "succeed" : "failed";
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}");
                return result;
            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");
            return true;

        }

        public bool PickFromAlignerSequence(eARM arm)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            if (GlobalData.StopSequence)
            {
                return false;
            }
            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;

            if (armDevice.Wafer == null && EFEMDevice.Aligner.Wafer != null)
            {
                var result = efem.PickFromAligner(arm, EFEMDevice.Aligner.Wafer.InSlot);
                if (result)
                {
                    armDevice.Wafer = EFEMDevice.Aligner.Wafer;
                    armDevice.Wafer.IsAligned = true;
                    EFEMDevice.Aligner.Wafer = null;
                }
                var msg = result ? "succeed" : "failed";
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}");
                return result;
            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");
            return true;
        }

        public bool PlaceToFlipperSequence(eARM arm)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            if (GlobalData.StopSequence)
            {
                return false;
            }
            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;

            if (armDevice.Wafer != null && EFEMDevice.Flipper.Wafer == null)
            {
                var result = efem.PlaceToFlipper(arm, armDevice.Wafer.InSlot);
                if (result)
                {
                    armDevice.Wafer.IsFliped = !armDevice.Wafer.IsFliped;
                    EFEMDevice.Flipper.Wafer = armDevice.Wafer;
                    armDevice.Wafer = null;
                }
                var msg = result ? "succeed" : "failed";
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}");
                return result;
            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");
            return true;
        }

        public bool PickFromFlipperSequence(eARM arm)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            if (GlobalData.StopSequence)
            {
                return false;
            }
            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;

            if (armDevice.Wafer == null && EFEMDevice.Flipper.Wafer != null)
            {
                var result = efem.PickFromFlipper(arm, EFEMDevice.Flipper.Wafer.InSlot);
                if (result)
                {
                    armDevice.Wafer = EFEMDevice.Flipper.Wafer;
                    EFEMDevice.Flipper.Wafer = null;
                }
                var msg = result ? "succeed" : "failed";
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}");
                return result;
            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");
            return true;
        }

        public bool PlaceToStageSequence(eARM arm)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            if (GlobalData.StopSequence)
            {
                return false;
            }
            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;

            if (armDevice.Wafer != null && !armDevice.Wafer.IsMeasured && EFEMDevice.Stage.Wafer == null)
            {
                var result = efem.PlaceToStage(arm, armDevice.Wafer.InSlot);
                if (result)
                {
                    EFEMDevice.Stage.Wafer = armDevice.Wafer;
                    armDevice.Wafer = null;
                }
                var msg = result ? "succeed" : "failed";
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}");
                return result;
            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");
            return true;

        }

        public bool PickFromStageSequence(eARM arm)
        {
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} start");
            if (GlobalData.StopSequence)
            {
                return false;
            }
            ARMDevice armDevice = arm == eARM.ARM1 ? EFEMDevice.ARM1 : EFEMDevice.ARM2;

            if (armDevice.Wafer == null && EFEMDevice.Stage.Wafer != null)
            {
                var result = efem.PickFromStage(arm, EFEMDevice.Stage.Wafer.InSlot);
                if (result)
                {
                    armDevice.Wafer = EFEMDevice.Stage.Wafer;
                    armDevice.Wafer.IsMeasured = true;
                    EFEMDevice.Stage.Wafer = null;
                }
                var msg = result ? "succeed" : "failed";
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}");
                return result;
            }

            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} finished");
            return true;
        }
    }
}
