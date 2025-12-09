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
        /// <summary>
        /// 生成open CV 视觉模板
        /// </summary>
        /// <param name="img">模板图像</param>
        /// <param name="unitRowColumn">单元行列号</param>
        /// <param name="dieRowColumn">die的行列号</param>
        /// <param name="roi">roi区域，模板在图像的区域</param>
        public void CreatePattern(JZMat img,Tuple<int,int> unitRowColumn, Tuple<int,int> dieRowColumn,RoiItem roi)
        {
            //TODO:调用opencv算法生成pattern
        }

        //
        public void TestRecognition(JZMat img, Tuple<int, int> unitRowColumn, Tuple<int, int> dieRowColumn, RoiItem roi)
        {
            //TODO:调用opencv算法生成pattern
        }
    }
}
