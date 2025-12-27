using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.VisionService
{
    public class SynthesisService
    {
        IHeightMeasureSensorService heightMeasureSensorService;
        public SynthesisService()
        {
            heightMeasureSensorService = NavContainer.NavService.Services.GetService<IHeightMeasureSensorService>();
        }
    }
}
