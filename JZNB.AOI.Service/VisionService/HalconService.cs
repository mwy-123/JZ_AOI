using HalconDotNet;
using JZ.AOI.Common;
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
                HOperatorSet.CreateShapeModel(ho_ImageReduced, "auto", -0.39, 0.79, "auto", "auto", "use_polarity", "auto", "auto", out hv_ModelID);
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
