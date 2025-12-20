using HalconDotNet;
using JZNB.AOI.Algo.Model;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;

namespace JZNB.AOI.Algo
{
    public class AlgoEntry
    {
        public static string ModuleName { get; set; } = "Algo";


        /// <summary>
        /// 拼图后的路径
        /// </summary>
        public static string StitchingMapPath { get; set; } = "E:/Backup/项目/ab1项目/Algo/石峰/TieImg2D/TileImg.bmp";

        /// <summary>
        /// 拼图接口的输出图像旋转和平移信息
        /// </summary>
        public static string StitchingMapParamTuplePath { get; set; } = "E:/Backup/项目/ab1项目/Algo/石峰/TieImg2D/TileMat.tup";


        /// <summary>
        /// 从拼的大图中获取像素位置和物理位置
        /// </summary>
        /// <param name="stitchingMapPath"></param>
        /// <param name="stitchingMapParamTuplePath"></param>
        /// <param name="map"></param>
        /// <returns></returns>
        public static bool GetStitchingInfo(string stitchingMapPath, string stitchingMapParamTuplePath, out List<MapPixelInfo> map)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            map = new List<MapPixelInfo>();
            HObject? ho_ROI_0 = null;
            HObject? ho_ImageReduced = null;
            HObject? ho_Cross = null;
            HTuple? hv_ModelID = null;
            HTuple? hv_Row = null;
            HTuple? hv_Column = null; ;
            HTuple? hv_Angle = null;
            HTuple? hv_Score = null;
            HTuple? hv_mat = null;
            HTuple? hv_phyX = null;
            HTuple? hv_phyY = null;
            try
            {
                if (!File.Exists(stitchingMapPath))
                {
                    
                    str = Utils.TryFindResource("CannotFindMapFileStr", "Can not Find Map File");
                    LogService.Instance.Info($"{str}:{stitchingMapPath}", ModuleName);
                    return false;
                }

                if (!File.Exists(stitchingMapParamTuplePath))
                {

                    str = Utils.TryFindResource("CannotFindMapTupleFileStr", "Can not Find Map Tuple File");
                    LogService.Instance.Info($"{str}:{stitchingMapPath}", ModuleName);
                    return false;
                }

                HOperatorSet.ReadImage(out HObject ho_Tileimg,stitchingMapPath);
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    HOperatorSet.GenRectangle2(out ho_ROI_0, 120.806, 1926.5, (new HTuple(86.7034)).TupleRad()
                        , 39.7103, 41.6086);
                }

                HOperatorSet.ReduceDomain(ho_Tileimg, ho_ROI_0, out ho_ImageReduced);

                HOperatorSet.CreateShapeModel(ho_ImageReduced, "auto", -0.39, 0.79, "auto", "auto",
           "use_polarity", "auto", "auto", out hv_ModelID);

                HOperatorSet.FindShapeModel(ho_Tileimg, hv_ModelID, -0.39, 0.79, 0.5, 0, 0.5,
           "least_squares", 0, 0.1, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

                HOperatorSet.GenCrossContourXld(out ho_Cross, hv_Row, hv_Column, 60, 0.75);


                HOperatorSet.ReadTuple(stitchingMapParamTuplePath,out hv_mat);

                //HOperatorSet.AffineTransPoint2d(hv_mat, 2380, 2104, out hv_plcy, out hv_plcx);

                var rowLength = hv_Row.Length;
                var colLength = hv_Column.Length;
                if (rowLength != colLength)
                {
                    return false;
                }

                for (int i = 0; i < hv_Row.Length; i++)
                {

                    var pixX = hv_Row[i].D;
                    var pixY = hv_Column[i].D;
                    HOperatorSet.AffineTransPoint2d(hv_mat, pixX, pixY, out hv_phyX, out hv_phyY);
                    map.Add(new MapPixelInfo()
                    {
                        PixelX = pixX,
                        PixelY = pixY,
                        PhysicalX = hv_phyX.D,
                        PhysicalY = hv_phyY.D,
                    });

                }
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}");
                return true;

            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
                return false;
            }
            finally
            {
                ho_ROI_0?.Dispose();
                ho_ImageReduced?.Dispose();
                ho_Cross?.Dispose();
                hv_ModelID?.Dispose();
                hv_Row?.Dispose();
                hv_Column?.Dispose();
                hv_Angle?.Dispose();
                hv_Score?.Dispose();
                hv_mat?.Dispose();
                hv_phyX?.Dispose();
                hv_phyY?.Dispose();
            }


        }
    }
}
