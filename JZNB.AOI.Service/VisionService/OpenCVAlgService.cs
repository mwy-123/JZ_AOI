using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JZ.AOI.Common;
using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;

namespace JZNB.AOI.Service.VisionService
{
    //这是一个opencv算法服务,通过调用opencv算法实现
    public class OpenCVAlgService
    {
        //创建算法工具对象
        public static IntPtr CreateMeasuerTool()
        {
            IntPtr algTool = MeasureAB1.MeasureAB1_Create();
            return algTool;
        }

        //销毁算法工具对象
        public static int DeleteMeasureAB1(IntPtr algTool)
        {
            int ret = MeasureAB1.MeasureAB1_Delete(algTool);
            return ret;
        }

        public static int DefectDetectSetParam1(IntPtr algTool,out DieShiftPara detect_param)
        {
            try 
            {
                return MeasureAB1.DefectDetectSetParam1(algTool,out detect_param);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                detect_param = new DieShiftPara();
                return -1;
            }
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
        public static void CreateTemplate(IntPtr algTool, EveryDieNoMat sIdx,JZMat img,JZRect rect, ModePara modePara, JZMat template)
        {
            //TODO:调用opencv算法生成pattern
         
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
        public static int FindTemplateOne(IntPtr algTool, EveryDieNoMat sIdx,  JZMat img, JZMat template, out double x, out double y)
        {
            x = 0;
            y = 0;
            int res = MeasureAB1.MeasureAB1_TestFindTemplate(algTool, sIdx, img, template, out  x, out y);
            return res;
        }

        public static int MeasureAB1_CalBigImgAndAllRowsCols(IntPtr algTool,List<JZMat> imgs,int len, double[] stageX, double[] stageY, double scale,double pixelSize, double overlap, IntPtr outBigImg, double[] allRows, double[] allCols)
        {
            JZMat[] jZMats = imgs.ToArray();
            return MeasureAB1.MeasureAB1_CalBigImgAndAllRowsCols(algTool, jZMats, len, stageX, stageY, scale, pixelSize, overlap, outBigImg,allRows ,allCols);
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
        public static int FindTemplateOne(IntPtr algTool, EveryDieNoMat sIdx, JZMat img, JZMat template, Position2D position2D)
        {
            double x = 0;
            double y = 0;
            int res = MeasureAB1.MeasureAB1_TestFindTemplate(algTool, sIdx, img, template, out x, out y);
            position2D.X = x;
            position2D.Y = y;
            return res;
        }

        /// <summary>
        /// 获取图片左上角在stage中的机械位置(无翻转)
        /// </summary>
        /// <param name="With">图像宽（像素）</param>
        /// <param name="Height">图像高（像素）</param>
        /// <param name="stagePos">拍照的机械位置</param>
        /// <param name="scale">像素当量</param>
        /// <returns></returns>
        public static Position2D GetIamgeLeftTopPosOfStage(int With, int Height, Position2D stagePos, Position2D scale)
        {
            Position2D pos = new Position2D();
            pos.X = stagePos.X - With * scale.X / 2;
            pos.Y = stagePos.Y - Height * scale.Y / 2;
            return pos;
        }

        /// <summary>
        /// 获取模板在stage中的机械位置(无翻转)
        /// </summary>
        /// <param name="templatePos">模板匹配的中心位置（像素）</param>
        /// <param name="stagePos">拍照的机械位置</param>
        /// <param name="With">图像宽</param>
        /// <param name="Height">图像高</param>
        /// <param name="scale">像素当量</param>
        /// <returns></returns>
        public static Position2D GetTemplatePosOfStage(Position2D templatePos, Position2D stagePos, int With, int Height, Position2D scale)
        {
            Position2D pos = new Position2D();
            var leftTopPos = GetIamgeLeftTopPosOfStage(With, Height, stagePos, scale);
            pos.X = leftTopPos.X + templatePos.X * scale.X;
            pos.Y = leftTopPos.Y + templatePos.Y * scale.Y;
            return pos;
        }

        /// <summary>
        /// 计算两点连线相对于X轴的角度（弧度，范围 -π 到 π）
        /// </summary>
        
        public static double CalculateAngleRadians(Position2D leftPos, Position2D righrPos)
        {
            double deltaX = righrPos.X - leftPos.X;
            double deltaY = righrPos.Y - leftPos.Y;

            return Math.Atan2(deltaY, deltaX);
        }
        /// <summary>
        /// 计算两点连线相对于X轴的角度（弧度，范围 0 到 2π）
        /// </summary>
        public static double CalculateAngleRadians2PI(Position2D leftPos, Position2D righrPos)
        {
            double angle = CalculateAngleRadians(leftPos, righrPos) * (180.0 / Math.PI);

            // 将负角度转换为 0 到 2π 范围
            if(angle >0 && angle < 90)
            {
                angle = 90 - angle;
            }
            if(angle >90 && angle <180)
            {
                angle = (angle - 90)*-1 ;
            }
            return angle;
        }

        public static Bitmap DrawRectangle(FrameData img,Position2D pos, JZRect rect, Color color, int thickness = 1)
        {
            Bitmap bitmap = img.ToBitmap();
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                // 绘制红色长方形边框
                using (Pen redPen = new Pen(color, thickness)) // 1像素宽的红色画笔
                {
                    // 在坐标(50, 30)处绘制100x60的长方形边框
                    g.DrawRectangle(redPen, (float)pos.X, (float)pos.Y, rect.width, rect.height);
                }
            }
            return bitmap;
        }
    }
}
