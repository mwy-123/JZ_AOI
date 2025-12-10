using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;

namespace JZNB.AOI.Service.VisionService
{
    //这是一个opencv算法服务,通过调用opencv算法实现
    public class OpenCVAlgService
    {
        //创建算法工具对象
        public IntPtr CreateMeasuerTool()
        {
            IntPtr algTool = MeasureAB1.MeasureAB1_Create();
            return algTool;
        }

        //销毁算法工具对象
        public int DeleteMeasureAB1(IntPtr algTool)
        {
            int ret = MeasureAB1.MeasureAB1_Delete(algTool);
            return ret;
        }

        /// <summary>
        /// 创建视觉模板
        /// </summary>
        /// <param name="algTool">MeasureAB1 的对象</param>
        /// <param name="sIdx"></param>
        /// <param name="img"></param>
        /// <param name="rect"></param>
        /// <param name="modePara"></param>
        /// <param name="template"></param>
        public void CreateTemplate(IntPtr algTool, EveryDieNoMat sIdx,JZMat img,JZRect rect, ModePara modePara,out JZMat template)
        {
            //TODO:调用opencv算法生成pattern
            template = new JZMat();
            MeasureAB1.MeasureAB1_TestCreateTemplate(algTool, sIdx, img, rect, modePara, template);
        }


        /// <summary>
        /// 模板匹配，找到一个结果,返回成功0，失败-1
        /// </summary>
        /// <param name="algTool">算法工具</param>
        /// <param name="sIdx"></param>
        /// <param name="img"></param>
        /// <param name="template"></param>
        /// <param name="x">匹配成功的结果的中心X像素</param>
        /// <param name="y">匹配成功的结果的中心Y像素</param>
        /// <returns></returns>
        public int FindTemplateOne(IntPtr algTool, EveryDieNoMat sIdx,  JZMat img, JZMat template, out double x, out double y)
        {
            x = 0;
            y = 0;
            int res = MeasureAB1.MeasureAB1_TestFindTemplate(algTool, sIdx, img, template, out  x, out y);
            return res;
        }
    }
}
