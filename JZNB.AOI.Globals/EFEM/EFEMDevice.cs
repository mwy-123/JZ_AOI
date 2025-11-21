using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace JZNB.AOI.Globals.EFEM
{
    public static class EFEMDevice
    {      
        public static LoadPortDevice LP1 = new LoadPortDevice("LP1");
        public static LoadPortDevice LP2 = new LoadPortDevice("LP2");
        public static ARMDevice ARM1 = new ARMDevice("ARM1");
        public static ARMDevice ARM2 = new ARMDevice("ARM2");
        public static AlignerDevice Aligner = new AlignerDevice();
        public static StageDevice Stage = new StageDevice();
        public static FlipperDevice Flipper = new FlipperDevice();
        public static EFEMIOState EFEMIOState = new EFEMIOState();


    }
}
