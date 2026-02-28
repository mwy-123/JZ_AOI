using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Shapes;

namespace JZNB.AOI.Model.RecipeModel.Crack.AlgData
{
    /// <summary>
    /// algorithm 单个缺陷的信息,将于C++交互的结构图传换成类，方便显示
    /// </summary>
    [Serializable]
    public class AlgDefectInf : ObservableObject
    {
        /// <summary>
        /// 标志对位失败的缺陷
        /// </summary>
        public static string dieMissDefectType = "Die missing";

        /// <summary>
        /// 过滤掉的缺陷
        /// </summary>
        public static string FitlerDefectType = "已过滤";

        /// <summary>
        /// 专门保存对位信息的第一个缺陷
        /// </summary>
        public static string NotDefectType = "This is not a defect";
        /// <summary>
        /// 未定义的缺陷
        /// </summary>
        public static string notDefinedDefectType = "Not defined";
        /// <summary>
        /// 标志墨点缺陷
        /// </summary>
        public static string inkPointDefectType = "Inking";
        /// <summary>
        /// 针痕缺陷的前缀
        /// </summary>
        public static string inkNeedleMarkDefectType = "Prop_";
        /// <summary>
        /// Good缺陷
        /// </summary>
        public static string goodDefectType = "Good";
        /// <summary>
        /// Bad缺陷
        /// </summary>
        public static string badDefectType = "Bad";

        /// <summary>
        /// 正面
        /// </summary>
        public static string frontFace = "正面";

        /// <summary>
        /// 反面
        /// </summary>
        public static string backFace = "反面";

        public string strGuid;


        #region 属性
        /// <summary>
        /// 缺陷类型
        /// </summary>
        public string DefectType
        {
            get { return defectType; }
            set { defectType = value; OnPropertyChanged(); }
        }
        private string defectType = string.Empty;

        /// <summary>
        /// 初始缺陷类型
        /// </summary>
        public string OriginalDefectType
        {
            get { return originalDefectType; }
            set { originalDefectType = value; OnPropertyChanged(); }
        }
        private string originalDefectType = string.Empty;

        /// <summary>
        /// 朝向
        /// </summary>
        public string Face
        {
            get { return face; }
            set { face = value; OnPropertyChanged(); }
        }
        private string face = "正面";

        /// <summary>
        /// 未经过历史复判修改过的缺陷类型
        /// (被算法定义的,或是由于die missing inking等情况被软件定义的)
        /// </summary>
        public string RawDefectType
        {
            get { return defectTypeDefinedByAlgorithms; }
            set { defectTypeDefinedByAlgorithms = value; OnPropertyChanged(); }
        }
        private string defectTypeDefinedByAlgorithms = string.Empty;

        /// <summary>
        /// 被检测出的算法名称
        /// </summary>
        public string MethodFuncName
        {
            get { return methodFuncName; }
            set { methodFuncName = value; OnPropertyChanged(); }
        }
        private string methodFuncName = string.Empty;

        /// <summary>
        /// 分数
        /// </summary>
        public double Score
        {
            get { return score; }
            set { score = value; OnPropertyChanged(); }
        }
        private double score = -1;
        public double Scale = 0;
        /// <summary>
        /// 缺陷所属的Zone，由CAD获取
        /// </summary>
        public string Zone
        {
            get { return zone; }
            set { zone = value; OnPropertyChanged(); }
        }
        private string zone = string.Empty;

        /// <summary>
        /// 缺陷形状，矩形、圆形、多边形
        /// </summary>
        public string Shape
        {
            get { return shape; }
            set { shape = value; OnPropertyChanged(); }
        }
        private string shape = string.Empty;

        /// <summary>
        /// 平均灰度
        /// </summary>
        public double AvgGray
        {
            get { return avgGray; }
            set { avgGray = value; OnPropertyChanged(); }
        }
        private double avgGray = 0;

        /// <summary>
        /// 平均灰度
        /// </summary>
        public double MaxGray
        {
            get { return maxGray; }
            set { maxGray = value; OnPropertyChanged(); }
        }
        private double maxGray = 0;
        #endregion

        #region 构造函数
        public AlgDefectInf()
        {
            strGuid = Guid.NewGuid().ToString();
        }

        public AlgDefectInf(DefectInforStru stuct, double scale)
        {
            //defectType = stuct.Type;
            //Zone = stuct.Zone;
            //shape = stuct.Shape;
            //strength = stuct.strength;
            //offset = stuct.offset;
            //contourPos = stuct.Pos;
            //rectPos = stuct.RectPos;

            ////px单位，用于画图
            //defectPxWidth = stuct.Width;
            //defectPxHeight = stuct.Height;
            //pxRadius = stuct.Radius;
            //pxCenterPosInDie = stuct.Center;

            ////mm单位，用于记录
            //defectHeight = defectPxHeight * _scale * 1000;
            //defectWidth = defectPxWidth * _scale * 1000;
            //radius = pxRadius * _scale * 1000;
            //PhysicsCenterPosInDie = new PointF((float)(pxCenterPosInDie.X * _scale), (float)(pxCenterPosInDie.Y * _scale));


            ////不要删，随时可能会用上
            ////MinRectWidth = stuct.MinRectWidth * _scale * 1000;
            ////MinRectLength = stuct.MinRectLengh * _scale * 1000;

            //MinRectWidth = stuct.MinRectWidth;
            //MinRectLength = stuct.MinRectLengh;
            //DLRatio = stuct.DLRatio;
            //DFilling = stuct.DFilling;
            //strength = stuct.strength;
            //MethodFuncName = stuct.MethodFuncName;
            //AvgGray = stuct.AvgGray;
            //MaxGray = stuct.MaxGray;
            //MinGray = stuct.MinGray;
            //Area = stuct.Area;
            //Scale = _scale;
            //UpdateArea(stuct.Area, _scale);

            strGuid = Guid.NewGuid().ToString();
        }
        #endregion
    }
}
