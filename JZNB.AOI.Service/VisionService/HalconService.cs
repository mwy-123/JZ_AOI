using HalconDotNet;
using JZ.AOI.Common;
using System.IO;
using System.Windows;


namespace JZNB.AOI.Service.VisionService
{
    public class HalconService
    {
        public static bool CreateShapeModel(string imagePath,string modelPath,Rect rect)
        {
            bool result = true;
            HObject ho_Image, ho_ROI, ho_ImageReduced;
            HTuple hv_ModelID = new HTuple();

            HOperatorSet.GenEmptyObj(out ho_Image);
            HOperatorSet.GenEmptyObj(out ho_ROI);
            HOperatorSet.GenEmptyObj(out ho_ImageReduced);
            try
            {
                ho_Image.Dispose(); ho_ROI.Dispose(); ho_ImageReduced.Dispose(); hv_ModelID.Dispose();
                HOperatorSet.ReadImage(out ho_Image, imagePath);
               
                HOperatorSet.GenRectangle1(out ho_ROI, rect.TopLeft.Y, rect.TopLeft.X, rect.BottomRight.Y, rect.BottomRight.X);

                HOperatorSet.ReduceDomain(ho_Image, ho_ROI, out ho_ImageReduced);

                //创建边缘模板(精度高，易漏)
                HOperatorSet.CreateShapeModel(ho_ImageReduced, "auto", -3.14, 6.28, "auto", "auto", "use_polarity", "auto", "auto", out hv_ModelID);
                HOperatorSet.WriteShapeModel(hv_ModelID, modelPath);
            }
            catch (Exception ex)
            {
                result = false;
            }
            finally
            {
                ho_Image.Dispose();
                ho_ROI.Dispose();
                ho_ImageReduced.Dispose();
                hv_ModelID.Dispose();
                //GC.Collect();
            }
            return result;
        }
        public static bool CreateShapeModel(string imagePath, string modelPath, HObject region)
        {
            bool result = true;
            HObject ho_Image, ho_ROI, ho_ImageReduced;
            HTuple hv_ModelID = new HTuple();

            HOperatorSet.GenEmptyObj(out ho_Image);
            HOperatorSet.GenEmptyObj(out ho_ROI);
            HOperatorSet.GenEmptyObj(out ho_ImageReduced);
            try
            {
                ho_Image.Dispose(); ho_ROI.Dispose(); ho_ImageReduced.Dispose(); hv_ModelID.Dispose();
                HOperatorSet.ReadImage(out ho_Image, imagePath);
                HOperatorSet.ReduceDomain(ho_Image, region,out ho_ImageReduced);

                //创建边缘模板(精度高，易漏)
                HOperatorSet.CreateShapeModel(ho_ImageReduced, "auto", -3.14, 6.28, "auto", "auto", "use_polarity", "auto", "auto", out hv_ModelID);
                HOperatorSet.WriteShapeModel(hv_ModelID, modelPath);
            }
            catch (Exception ex)
            {
                result = false;
            }
            finally
            {
                ho_Image.Dispose();
                ho_ROI.Dispose();
                ho_ImageReduced.Dispose();
                hv_ModelID.Dispose();
                //GC.Collect();
            }
            return result;
        }
        public static List<ShapeMatchResult> TestFindAll(string imagePath,string modelPath)
        {
            //查找
            HObject ho_Image;
            HOperatorSet.GenEmptyObj(out ho_Image);
            ho_Image.Dispose();
            HOperatorSet.ReadImage(out ho_Image, imagePath);


            HTuple hv_Row = new HTuple(), hv_Column = new HTuple();
            HTuple hv_Angle = new HTuple(), hv_Score = new HTuple();


            HTuple hv_ModelID = new HTuple();
            HOperatorSet.ReadShapeModel(modelPath, out hv_ModelID);

            hv_Row.Dispose(); hv_Column.Dispose(); hv_Angle.Dispose(); hv_Score.Dispose();
            HOperatorSet.FindShapeModel(ho_Image, hv_ModelID, -0.39, 0.79, 0.5, 0, 0.5, "least_squares", 0, 0.9, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

            List<ShapeMatchResult> UnitsResult = new List<ShapeMatchResult>();
            if (hv_Row.Length > 0)
            {
                for (int i = 0; i < hv_Row.Length; i++)
                {
                    ShapeMatchResult res = new ShapeMatchResult();
                    res.Row = hv_Row[i];
                    res.Column = hv_Column[i];
                    res.Angle = hv_Angle[i];
                    res.Score = hv_Score[i];
                    res.Scale = 1;
                    res.ModelIndex = 0;
                    UnitsResult.Add(res);
                }
            }
            //DrawRes(imagePath, hv_ModelID, hv_Column, hv_Row, hv_Angle);
            hv_Row.Dispose();
            hv_Column.Dispose();
            hv_Angle.Dispose();
            hv_Score.Dispose();

            hv_ModelID.Dispose();
            ho_Image.Dispose();
            return UnitsResult;
        }
        public static bool TestFindOne(string imagePath, string modelPath,out ShapeMatchResult unitsResult)
        {
            //查找
            HObject ho_Image;
            HOperatorSet.GenEmptyObj(out ho_Image);
            ho_Image.Dispose();
            HOperatorSet.ReadImage(out ho_Image, imagePath);

            HTuple hv_Row = new HTuple(), hv_Column = new HTuple();
            HTuple hv_Angle = new HTuple(), hv_Score = new HTuple();

            HTuple hv_ModelID = new HTuple();
            HOperatorSet.ReadShapeModel(modelPath, out hv_ModelID);

            hv_Row.Dispose(); hv_Column.Dispose(); hv_Angle.Dispose(); hv_Score.Dispose();
            HOperatorSet.FindShapeModel(ho_Image, hv_ModelID, -0.39, 0.79, 0.5, 0, 0.5, "least_squares", 1, 0.9, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

            hv_Row.Dispose();
            hv_Column.Dispose();
            hv_Angle.Dispose();
            hv_Score.Dispose();

            hv_ModelID.Dispose();
            ho_Image.Dispose();

            unitsResult = new ShapeMatchResult();
            if(hv_Row.Length > 0)
            {
                unitsResult.Row = hv_Row[0];
                unitsResult.Column = hv_Column[0];
                unitsResult.Angle = hv_Angle[0];
                unitsResult.Score = hv_Score[0];
                unitsResult.Scale = 1;
                unitsResult.ModelIndex = 0;

                return true;
            }
            else
            {
                return false;
            }
            
            //DrawRes(imagePath, hv_ModelID, hv_Column, hv_Row, hv_Angle);
   
        
        }

        public static bool ReadTupele(string path,out HTuple hv_Tuples)
        {
            hv_Tuples = new HTuple();
            if (File.Exists(path) == false)
            {
                return false;
            }
            // Initialize local and output iconic variables 
            try
            {
                hv_Tuples.Dispose();
                HOperatorSet.ReadTuple(path, out hv_Tuples);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
            
        }

        /// <summary>
        /// 拼图坐标转换接口
        /// </summary>
        /// <param name="AffineMat">平移矩阵</param>
        /// <param name="ImgRow">图像行坐标:Y</param>
        /// <param name="ImgCol">图像列坐标:X</param>
        /// <param name="PlcY">PlcY坐标</param>
        /// <param name="PlcX">PlcX坐标</param>
        /// <returns>成功true，失败返回false</returns>
        public static bool TileImgTrans(HTuple AffineMat, double ImgRow, double ImgCol, out double PlcY, out double PlcX)
        {
            PlcY = -1; PlcX = -1;
            try
            {
                HTuple PlcRow, PlcCol;
                HOperatorSet.AffineTransPoint2d(AffineMat, ImgRow, ImgCol, out PlcRow, out PlcCol);
                PlcX = PlcCol.D;
                PlcY = PlcRow.D;
                return true;
            }
            catch (Exception)
            {

                return false;
            }
        }
    }

    public class ShapeMatchResult
    {
        public double Row { get; set; }          // 行坐标
        public double Column { get; set; }       // 列坐标
        public double Angle { get; set; }        // 角度（弧度）
        public double Score { get; set; }        // 匹配分数
        public double Scale { get; set; }        // 缩放比例（如果使用缩放）
        public int ModelIndex { get; set; }      // 模型索引
    }
}
