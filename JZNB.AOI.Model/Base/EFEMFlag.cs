using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Base
{
    public class EFEMFlag
    {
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
        public bool IsSetTowerLed { get; set; }
        public bool IsSetBuzzer { get; set; }

        public bool IsSetModeNow { get; set; }
        public bool IsSetModeLP1 { get; set; }
        public bool IsSetModeLP2 { get; set; }

        public bool IsGetModeNow { get; set; }
        public bool IsGetModeLP1 { get; set; }
        public bool IsGetModeLP2 { get; set; }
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
        public bool IsSetFFUSpeed { get; set; }
        public bool IsARM1_Present { get; set; }
        public bool IsARM2_Present { get; set; }
        public bool IsAligner_Present { get; set; }


        #endregion
    }
}
