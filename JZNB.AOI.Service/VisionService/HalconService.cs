using HalconDotNet;
using JZ.AOI.Common;
using JZNB.AOI.Model;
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

                //**************************临时加的**********************************
                HOperatorSet.GaussFilter(ho_Image, out ho_Image, 3);
                HOperatorSet.Emphasize(ho_Image, out ho_Image, 7, 7, 1.5);
                HOperatorSet.ScaleImageMax(ho_Image, out ho_Image);
                //HOperatorSet.ReduceDomain(ho_Image, region, out ho_ImageReduced);

                //HOperatorSet.Threshold(ho_ImageReduced, out HObject region1, 235, 255);
                //HOperatorSet.DilationCircle(region1, out region1, 2);
                //HOperatorSet.ErosionCircle(region1, out region1, 2);
                //HOperatorSet.FillUp(region1, out region1);

                //HOperatorSet.Connection(region1, out HObject connectedRegions);

                //HOperatorSet.SelectShape(connectedRegions, out HObject selectedRegions, "area", "and", 3000, 99999);
                //HOperatorSet.ClosingCircle(selectedRegions, out selectedRegions, 15);

                //HOperatorSet.Union1(selectedRegions, out HObject regionUnion);

                //HOperatorSet.AreaCenter(regionUnion, out HTuple area, out HTuple row, out HTuple column);

                //**************************临时加的**********************************

                HOperatorSet.ReduceDomain(ho_Image, region, out ho_ImageReduced);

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
        public static bool CreateNccModel(string imagePath, string modelPath, HObject region)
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
                HOperatorSet.ReduceDomain(ho_Image, region, out ho_ImageReduced);

                HOperatorSet.CreateNccModel(ho_ImageReduced, "auto", -3.14, 6.28, "auto", "use_polarity", out hv_ModelID);
                HOperatorSet.WriteNccModel(hv_ModelID, modelPath);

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
        public static bool CreateNccModel(string imagePath, string modelPath, Rect rect)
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
                HOperatorSet.Rgb1ToGray(ho_Image, out ho_Image);
                HOperatorSet.GenRectangle1(out ho_ROI, rect.TopLeft.Y, rect.TopLeft.X, rect.BottomRight.Y, rect.BottomRight.X);

                HOperatorSet.ReduceDomain(ho_Image, ho_ROI, out ho_ImageReduced);

                HOperatorSet.CreateNccModel(ho_ImageReduced, "auto", -0.39, 0.79, "auto", "use_polarity", out hv_ModelID);
                HOperatorSet.WriteNccModel(hv_ModelID, modelPath);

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

        public static List<ShapeMatchResult> TestFindAllNCC(string imagePath,string modelPath, double sorce = 0.5)
        {
            if(File.Exists(modelPath) == false)
            {
                return new List<ShapeMatchResult>();
            }
            //查找
            HObject ho_Image;
            HOperatorSet.GenEmptyObj(out ho_Image);
            ho_Image.Dispose();
            HOperatorSet.ReadImage(out ho_Image, imagePath);
            HOperatorSet.Rgb1ToGray(ho_Image, out ho_Image);

            HTuple hv_Row = new HTuple(), hv_Column = new HTuple();
            HTuple hv_Angle = new HTuple(), hv_Score = new HTuple();


            HTuple hv_ModelID = new HTuple();
            
            HOperatorSet.ReadNccModel(modelPath, out hv_ModelID);

            hv_Row.Dispose(); hv_Column.Dispose(); hv_Angle.Dispose(); hv_Score.Dispose();
            //HOperatorSet.FindNccModel(ho_Image, hv_ModelID, -0.39, 0.79, sorce, 0, 0.5,"true", 0, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);
            HOperatorSet.FindNccModel(ho_Image, hv_ModelID, new HTuple(-Math.PI),
                   new HTuple(2 * Math.PI), sorce, 0, 0.5,"true", 0, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);
     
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
            ;

        }
        public static List<ShapeMatchResult> TestFindAllShape(string imagePath,string modelPath,double score = 0.5)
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
            HOperatorSet.FindShapeModel(ho_Image, hv_ModelID, -0.39, 0.79, score, 0, 0.5, "least_squares", 3, 0.1, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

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
        public static bool TestFindOne(string imagePath, string modelPath,out ShapeMatchResult unitsResult,out double score)
        {
            score = 0;
            //查找
            unitsResult = new ShapeMatchResult();
            if (!File.Exists(modelPath) || !File.Exists(imagePath))
            {
                return false;
            }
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
            try
            {
                score = hv_Score.D;

            }
            catch
            {
                score = 0;
                return false;
            }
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
        public static bool ReadShapeModel(string path, out HTuple hv_Tuples)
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


        // 坐标变换计算类
        /// <summary>
        /// 建立坐标系并计算目标线段的角度和中点
        /// </summary>
        /// <param name="basePoints">基准点集合（必须包含恰好2个点）</param>
        /// <param name="targetPoints">目标点集合（必须包含恰好2个点）</param>
        /// <param name="IsYAxisReflection">当前计算是否绕Y镜像，默认不镜像</param>
        /// <returns>变换结果，包含角度和中点坐标</returns>
        /// <exception cref="ArgumentException">当点集合不包含恰好2个点时抛出</exception>
        public static TransformResult CalculateLineInNewCoordinate(List<Model.Point> basePoints, List<Model.Point> targetPoints, bool IsYAxisReflection = false,bool isAngle = false)
        {
            // 检查输入参数
            if (basePoints.Count != 2 || targetPoints.Count != 2)
            {
                throw new ArgumentException("每个集合必须包含恰好2个点");
            }

            Model.Point base1 = basePoints[0];
            Model.Point base2 = basePoints[1];
            Model.Point target1 = targetPoints[0];
            Model.Point target2 = targetPoints[1];

            // 建立新坐标系
            // 1. 计算原点（基准线段中点）
            Model.Point origin = new Model.Point((base1.X + base2.X) / 2.0, (base1.Y + base2.Y) / 2.0);

            // 2. 计算X轴方向（基准线段方向：从点0到点1）
            Model.Point xAxis = (base2 - base1).Normalize();
            Model.Point yAxis = new Model.Point();

            if (!IsYAxisReflection)
            {
                // 3. 计算Y轴方向（垂直于X轴，正方向为下到上）
                yAxis = new Model.Point(xAxis.Y, -xAxis.X);  // 顺时针旋转90度，使Y正方向为下到上

            }
            else
            {
                // 3. 计算Y轴方向（垂直于X轴，正方向为下到上）
                yAxis = new Model.Point(-xAxis.Y, xAxis.X);  // 逆时针旋转90度，使Y正方向为下到上
            }
            // 将目标点转换到新坐标系的内部函数
            Model.Point TransformPoint(Model.Point p)
            {
                Model.Point relative = p - origin;
                double newX = relative.X * xAxis.X + relative.Y * xAxis.Y;  // 点积计算新X坐标
                double newY = relative.X * yAxis.X + relative.Y * yAxis.Y;  // 点积计算新Y坐标
                return new Model.Point(newX, newY);
            }

            Model.Point newTarget1 = TransformPoint(target1);
            Model.Point newTarget2 = TransformPoint(target2);

            // 计算目标线段在新坐标系下的中点
            Model.Point midpoint = new Model.Point((newTarget1.X + newTarget2.X) / 2.0,
                                      (newTarget1.Y + newTarget2.Y) / 2.0);

            // 计算目标线段在新坐标系下的角度
            Model.Point direction = newTarget2 - newTarget1;
            double angle = Math.Atan2(direction.Y, direction.X);
            //角度
            double angleDegree = angle * (180 / Math.PI);
            if(isAngle)
            {
                return new TransformResult(angleDegree, midpoint);
            }
            else
            {
                return new TransformResult(angle, midpoint);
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
