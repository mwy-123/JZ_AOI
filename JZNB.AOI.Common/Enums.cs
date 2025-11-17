
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace JZNB.AOI.Common
{
    public enum eEAPState
    {
        OFFLINE,
        REMOTE
    }
<<<<<<< HEAD
    public enum eWaferVisualState
    {
        NoWafer,
        InCarrier,
        InProcess,
        Processed,
    }

    public enum eLoadPort
    {
        LP1,
        LP2
=======
    public enum WaferSize
    {
        [Display(Name = "4 inch")]
        _4Inch,
        [Display(Name = "6 inch")]
        _6Inch,
        [Display(Name = "8 inch")]
        _8Inch,
        [Display(Name = "12 inch")]
        _12Inch
    }
    public enum FiducialType
    {
        [Display(Name = "Notch")]
        Notch = 1,
        [Display(Name = "Flat")]
        Flat = 2
>>>>>>> 3694247adc1b3dff2bda4cf21618ca1a0182cbea
    }

}
