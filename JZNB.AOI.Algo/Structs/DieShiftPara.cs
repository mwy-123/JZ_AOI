
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{

    [StructLayout(LayoutKind.Sequential), Serializable]
    public struct DieShiftPara
    {
		public int print_flag ;                 //是否打印参数
		public int ref_die_row_left ;
		public int ref_die_col_left ;
		public int ref_die_row_right ;
		public int ref_die_col_right ;

		public int TopLeftIndexSiteRow ;            //每个die内的左上角和右下角的子行号和子列号
		public int TopLeftIndexSiteCol ;
		public int BottomRightIndexSiteRow ;
		public int BottomRightIndexSiteCol ;

		public int XAxisDirectMechineImage ;  //x轴方向机械和图像一致
		public int YAxisDirectMechineImage ; //y轴方向机械和图像相反

		public double pixel_size ;                       //像素当量mm/像素

		public int TopLeftMatchMethod ;                        //匹配定位算法分支流程选择
		public int TopLeftMatchMoveRow ;                    //匹配位置移动到目标位置的行像素数
		public int TopLeftMatchMoveCol ;                      //匹配位置移动到目标位置的列像素数
		public int TopLeftModelIndex ;
		public int TopLeftModelX ;                                 //模板匹配选取的矩形区域
		public int TopLeftModelY ;
		public int TopLeftModelWidth ;
		public int TopLeftModelHeight ;
		//string TopLeftModelPath;                               //模板文件路径和名称

		public int BottomRightMatchMethod ;                //匹配定位算法分支流程选择
		public int BottomRightMatchMoveRow ;            //匹配位置移动到目标位置的行像素数
		public int BottomRightMatchMoveCol ;              //匹配位置移动到目标位置的列像素数
		public int BottomRightModelIndex ;
		public int BottomRightModelX ;                          //模板匹配选取的矩形区域
		public int BottomRightModelY ;
		public int BottomRightModelWidth ;
		public int BottomRightModelHeight ;
		//string BottomRightModelPath;                       //模板文件路径和名称
	}
}