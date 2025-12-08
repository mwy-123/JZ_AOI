using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;

namespace JZNB.AOI.Service.VisionService
{
    //这是一个opencv算法服务,通过调用opencv算法实现
    public class OpenCVAlgService
    {
        public void CreatePattern(JZMat img,Tuple<int,int> unitRowColumn, Tuple<int,int> dieRowColumn,RoiItem roi)
        {
            //TODO:调用opencv算法生成pattern
        }
    }
}
