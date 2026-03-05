using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using SqlSugar;
using SqlSugar.SplitTableExtensions;
using System.IO;
using System.Windows;
using static System.Formats.Asn1.AsnWriter;


namespace JZNB.AOI.Service.VisionService
{
    public class HalconService
    {
        public static bool CreateShapeModel(string imagePath, string modelPath, Rect rect)
        {
            bool result = true;
            HObject ho_Image, ho_ROI, ho_ImageReduced;
            HTuple hv_ModelID = new HTuple();
            HTuple? channels = null;

            HOperatorSet.GenEmptyObj(out ho_Image);
            HOperatorSet.GenEmptyObj(out ho_ROI);
            HOperatorSet.GenEmptyObj(out ho_ImageReduced);
            try
            {
                ho_Image.Dispose(); ho_ROI.Dispose(); ho_ImageReduced.Dispose(); hv_ModelID.Dispose();
                HOperatorSet.ReadImage(out ho_Image, imagePath);
                HOperatorSet.CountChannels(ho_Image, out channels);
                if (channels.I == 3)
                {
                    HOperatorSet.Rgb1ToGray(ho_Image, out ho_Image);
                }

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
                channels?.Dispose();
                ho_Image.Dispose();
                ho_ROI.Dispose();
                ho_ImageReduced.Dispose();
                hv_ModelID.Dispose();
                //GC.Collect();
            }
            return result;
        }


        public static bool CreateShapeModel(string imagePath, string modelPath, string modelImagePath, Rect rect)
        {
            bool result = true;
            HObject ho_Image, ho_ROI, ho_ImageReduced;
            HTuple hv_ModelID = new HTuple();
            HObject? ho_ImageCroped = null;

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

                //创建边缘模板(精度高，易漏)
                HOperatorSet.CreateShapeModel(ho_ImageReduced, "auto", -3.14, 6.28, "auto", "auto", "use_polarity", "auto", "auto", out hv_ModelID);
                HOperatorSet.WriteShapeModel(hv_ModelID, modelPath);
                HOperatorSet.CropDomain(ho_ImageReduced, out ho_ImageCroped);
                HOperatorSet.WriteImage(ho_ImageCroped, "bmp", 0, modelImagePath);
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


        public static bool CreateNccModel(string imagePath, string modelPath, string modelImagePath, Rect rect)
        {
            bool result = true;
            HObject ho_Image, ho_ROI, ho_ImageReduced;
            HTuple hv_ModelID = new HTuple();
            HObject? ho_ImageCroped = null;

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
                HOperatorSet.CropDomain(ho_ImageReduced, out ho_ImageCroped);
                HOperatorSet.WriteImage(ho_ImageCroped, "bmp", 0, modelImagePath);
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

        public static List<ShapeMatchResult> FindAllShape(string imagePath, string modelPath, ShapeModelFindArg shapeModelFindArg)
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
            HOperatorSet.FindShapeModel(ho_Image, hv_ModelID, shapeModelFindArg.AngleStart, shapeModelFindArg.AngleExtent, shapeModelFindArg.MinScore, 0, shapeModelFindArg.MaxOverlop, shapeModelFindArg.SubPixel, shapeModelFindArg.NumLevels, shapeModelFindArg.Greediness, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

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
        public static List<ShapeMatchResult> FindAllShape(string imagePath, ShapeModelFindArg shapeModelFindArg)
        {
            //查找
            HObject ho_Image;
            HOperatorSet.GenEmptyObj(out ho_Image);
            ho_Image.Dispose();
            HOperatorSet.ReadImage(out ho_Image, imagePath);

            HTuple hv_Row = new HTuple(), hv_Column = new HTuple();
            HTuple hv_Angle = new HTuple(), hv_Score = new HTuple();


            HTuple hv_ModelID = new HTuple();
            HOperatorSet.ReadShapeModel(shapeModelFindArg.ModelPath, out hv_ModelID);

            hv_Row.Dispose(); hv_Column.Dispose(); hv_Angle.Dispose(); hv_Score.Dispose();
           // HOperatorSet.FindShapeModel(ho_Image, hv_ModelID, shapeModelFindArg.AngleStart, shapeModelFindArg.AngleExtent, shapeModelFindArg.MinScore, 0, shapeModelFindArg.MaxOverlop, shapeModelFindArg.SubPixel, shapeModelFindArg.NumLevels, shapeModelFindArg.Greediness, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);
            HOperatorSet.FindShapeModel(ho_Image, hv_ModelID, shapeModelFindArg.AngleStart, shapeModelFindArg.AngleExtent, shapeModelFindArg.MinScore, 0, shapeModelFindArg.MaxOverlop, shapeModelFindArg.SubPixel, 0, shapeModelFindArg.Greediness, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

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
        public static List<ShapeMatchResult> FindAllShape(string imagePath, string modelPath, double score = 0.5)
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
        public static bool FindOneShapeModel(string imagePath, string modelPath, out ShapeMatchResult result, out double score)
        {
            score = 0;
            //查找
            result = new ShapeMatchResult();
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

            result = new ShapeMatchResult();
            if (hv_Row.Length > 0)
            {
                result.Row = hv_Row[0];
                result.Column = hv_Column[0];
                result.Angle = hv_Angle[0];
                result.Score = hv_Score[0];
                result.Scale = 1;
                result.ModelIndex = 0;

                return true;
            }
            else
            {
                return false;
            }

            //DrawRes(imagePath, hv_ModelID, hv_Column, hv_Row, hv_Angle);


        }
        public static bool FindOneShapeModel(FrameData imageData, ShapeModelFindArg shapeModelFindArg, out ShapeMatchResult result, out double score)
        {
            score = 0;
            //查找
            result = new ShapeMatchResult();
            if (shapeModelFindArg == null)
            {
                return false;
            }
            if (!File.Exists(shapeModelFindArg.ModelPath))
            {
                return false;
            }
            HObject ho_Image;
            HTuple hv_Row = new HTuple(), hv_Column = new HTuple();
            HTuple hv_Angle = new HTuple(), hv_Score = new HTuple();
            HTuple hv_ModelID = new HTuple();
            HOperatorSet.GenEmptyObj(out ho_Image);
            ho_Image.Dispose();
            hv_ModelID.Dispose();
            try
            {
                ho_Image = imageData.ToHImage();
                HOperatorSet.ReadShapeModel(shapeModelFindArg.ModelPath, out hv_ModelID);
            }
            catch
            {
                //todo 日志报错
                return false;
            }

            hv_Row.Dispose(); hv_Column.Dispose(); hv_Angle.Dispose(); hv_Score.Dispose();
            HOperatorSet.FindShapeModel(ho_Image, hv_ModelID, shapeModelFindArg.AngleStart, shapeModelFindArg.AngleExtent, shapeModelFindArg.MinScore, shapeModelFindArg.NumMatcher, shapeModelFindArg.MaxOverlop, shapeModelFindArg.SubPixel, shapeModelFindArg.NumLevels, shapeModelFindArg.Greediness, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);
            try
            {
                score = hv_Score.D;
            }
            catch
            {
                score = 0;
                return false;
            }



            if (hv_Row.Length > 0)
            {
                result.Row = hv_Row[0];
                result.Column = hv_Column[0];
                result.Angle = hv_Angle[0];
                result.Score = hv_Score[0];
                result.Scale = 1;
                result.ModelIndex = 0;

                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();

                hv_ModelID.Dispose();
                ho_Image.Dispose();
                return true;
            }
            else
            {
                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();

                hv_ModelID.Dispose();
                ho_Image.Dispose();
                return false;
            }

            //DrawRes(imagePath, hv_ModelID, hv_Column, hv_Row, hv_Angle);


        }
        public static bool FindOneShapeModel(ShapeModelFindArg shapeModelFindArg, out ShapeMatchResult result, out double score)
        {
            score = 0;
            //查找
            result = new ShapeMatchResult();
            if (shapeModelFindArg == null)
            {
                return false;
            }
            if (!File.Exists(shapeModelFindArg.ModelPath) || !File.Exists(shapeModelFindArg.ImagePath))
            {
                return false;
            }
            HObject ho_Image;
            HOperatorSet.GenEmptyObj(out ho_Image);
            ho_Image.Dispose();
            HOperatorSet.ReadImage(out ho_Image, shapeModelFindArg.ImagePath);

            HTuple hv_Row = new HTuple(), hv_Column = new HTuple();
            HTuple hv_Angle = new HTuple(), hv_Score = new HTuple();

            HTuple hv_ModelID = new HTuple();

            HOperatorSet.ReadShapeModel(shapeModelFindArg.ModelPath, out hv_ModelID);

            hv_Row.Dispose(); hv_Column.Dispose(); hv_Angle.Dispose(); hv_Score.Dispose();
            HOperatorSet.FindShapeModel(ho_Image, hv_ModelID, shapeModelFindArg.AngleStart, shapeModelFindArg.AngleExtent, shapeModelFindArg.MinScore, shapeModelFindArg.NumMatcher, shapeModelFindArg.MaxOverlop, shapeModelFindArg.SubPixel, shapeModelFindArg.NumLevels, shapeModelFindArg.Greediness, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

            hv_ModelID.Dispose();
            ho_Image.Dispose();
            try
            {
                score = hv_Score.D;
            }
            catch
            {
                score = 0;
                return false;
            }
            if (hv_Row.Length > 0)
            {
                result.Row = hv_Row[0];
                result.Column = hv_Column[0];
                result.Angle = hv_Angle[0];
                result.Score = hv_Score[0];
                result.Scale = 1;
                result.ModelIndex = 0;

                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return true;
            }
            else
            {
                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return false;
            }

            //DrawRes(imagePath, hv_ModelID, hv_Column, hv_Row, hv_Angle);


        }


        public static List<ShapeMatchResult> FindAllNCC(string imagePath, string modelPath, double sorce = 0.5)
        {
            if (File.Exists(modelPath) == false)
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
                   new HTuple(2 * Math.PI), sorce, 0, 0.5, "true", 0, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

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
        public static List<ShapeMatchResult> FindAllNCC(string imagePath, NCCModelFindArg nccModelFindArg)
        {
            if (File.Exists(nccModelFindArg.ModelPath) == false)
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

            HOperatorSet.ReadNccModel(nccModelFindArg.ModelPath, out hv_ModelID);

            hv_Row.Dispose(); hv_Column.Dispose(); hv_Angle.Dispose(); hv_Score.Dispose();
            //HOperatorSet.FindNccModel(ho_Image, hv_ModelID, -0.39, 0.79, sorce, 0, 0.5,"true", 0, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);
            HOperatorSet.FindNccModel(ho_Image, hv_ModelID, new HTuple(-Math.PI),
                   new HTuple(2 * Math.PI), nccModelFindArg.MinScore, 0, nccModelFindArg.MaxOverlop, nccModelFindArg.SubPixel, 0, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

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
        public static bool FindOneNCCModel(string imagePath, string modelPath, out ShapeMatchResult result, out double sorce, double minSorce = 0.5)
        {
            result = new ShapeMatchResult();
            sorce = 0;
            if (File.Exists(modelPath) == false)
            {
                return false;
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
            HOperatorSet.FindNccModel(ho_Image, hv_ModelID, new HTuple(-Math.PI), new HTuple(2 * Math.PI), minSorce, 1, 0.5, "true", 0, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

            hv_Row.Dispose();
            hv_Column.Dispose();
            hv_Angle.Dispose();
            hv_Score.Dispose();

            hv_ModelID.Dispose();
            ho_Image.Dispose();
            try
            {
                sorce = hv_Score.D;
            }
            catch
            {
                sorce = 0;
                return false;
            }
            if (hv_Row.Length > 0)
            {
                result.Row = hv_Row[0];
                result.Column = hv_Column[0];
                result.Angle = hv_Angle[0];
                result.Score = hv_Score[0];
                result.Scale = 1;
                result.ModelIndex = 0;

                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return true;
            }
            else
            {
                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return false;
            }

            //DrawRes(imagePath, hv_ModelID, hv_Column, hv_Row, hv_Angle);



        }

        public static bool FindOneNCCModel(string imagePath, string modelPath, NCCModelFindArg modelFindArg, out ShapeMatchResult result, out double sorce)
        {
            result = new ShapeMatchResult();
            sorce = 0;
            if (File.Exists(modelPath) == false)
            {
                return false;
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
            try
            {
                HOperatorSet.ReadNccModel(modelPath, out hv_ModelID);
                hv_Row.Dispose(); hv_Column.Dispose(); hv_Angle.Dispose(); hv_Score.Dispose();
                //HOperatorSet.FindNccModel(ho_Image, hv_ModelID, -0.39, 0.79, sorce, 0, 0.5,"true", 0, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);
                HOperatorSet.FindNccModel(ho_Image, hv_ModelID, modelFindArg.AngleStart, modelFindArg.AngleExtent, modelFindArg.MinScore, 1, modelFindArg.MaxOverlop, modelFindArg.SubPixel, modelFindArg.NumLevels, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);
            }
            catch (Exception ex)
            {
                sorce = 0;

                hv_ModelID.Dispose();
                ho_Image.Dispose();
                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return false;
            }


            hv_ModelID.Dispose();
            ho_Image.Dispose();
            try
            {
                sorce = hv_Score.D;
            }
            catch
            {
                sorce = 0;
                return false;
            }
            if (hv_Row.Length > 0)
            {
                result.Row = hv_Row[0];
                result.Column = hv_Column[0];
                result.Angle = hv_Angle[0];
                result.Score = hv_Score[0];
                result.Scale = 1;
                result.ModelIndex = 0;

                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return true;
            }
            else
            {
                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return false;
            }

            //DrawRes(imagePath, hv_ModelID, hv_Column, hv_Row, hv_Angle);
        }

        public static bool FindOneNCCModel(FrameData imageData, NCCModelFindArg modelFindArg, out ShapeMatchResult result, out double sorce)
        {
            result = new ShapeMatchResult();
            sorce = 0;
            if (File.Exists(modelFindArg.ModelPath) == false)
            {
                return false;
            }
            //查找
            HObject ho_Image;
            HOperatorSet.GenEmptyObj(out ho_Image);
            HTuple hv_Row = new HTuple(), hv_Column = new HTuple();
            HTuple hv_Angle = new HTuple(), hv_Score = new HTuple();
            HTuple hv_ModelID = new HTuple();
            try
            {
                ho_Image.Dispose();
                ho_Image = imageData.ToHImage();
                HOperatorSet.Rgb1ToGray(ho_Image, out ho_Image);
                HOperatorSet.ReadNccModel(modelFindArg.ModelPath, out hv_ModelID);
                hv_Row.Dispose(); hv_Column.Dispose(); hv_Angle.Dispose(); hv_Score.Dispose();
                //HOperatorSet.FindNccModel(ho_Image, hv_ModelID, -0.39, 0.79, sorce, 0, 0.5,"true", 0, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);
                HOperatorSet.FindNccModel(ho_Image, hv_ModelID, modelFindArg.AngleStart, modelFindArg.AngleExtent, modelFindArg.MinScore, 1, modelFindArg.MaxOverlop, modelFindArg.SubPixel, modelFindArg.NumLevels, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);
            }
            catch (Exception ex)
            {
                sorce = 0;

                hv_ModelID.Dispose();
                ho_Image.Dispose();
                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return false;
            }


            hv_ModelID.Dispose();
            ho_Image.Dispose();
            try
            {
                sorce = hv_Score.D;
            }
            catch
            {
                sorce = 0;
                return false;
            }
            if (hv_Row.Length > 0)
            {
                result.Row = hv_Row[0];
                result.Column = hv_Column[0];
                result.Angle = hv_Angle[0];
                result.Score = hv_Score[0];
                result.Scale = 1;
                result.ModelIndex = 0;

                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return true;
            }
            else
            {
                hv_Row.Dispose();
                hv_Column.Dispose();
                hv_Angle.Dispose();
                hv_Score.Dispose();
                return false;
            }

            //DrawRes(imagePath, hv_ModelID, hv_Column, hv_Row, hv_Angle);
        }


        /// <summary>
        /// 创建模板
        /// </summary>
        /// <param name="image">图片</param>
        /// <param name="region">区域</param>
        /// <param name="createModelInfo">创建模板参数</param>
        /// <param name="modelHandle">返回模板句柄</param>
        /// <returns></returns>
        public static bool CreateShapeModel(HObject image, HObject region, CreateModelInfo createModelInfo, out HTuple modelHandle)
        {
            HTuple modelId = new HTuple();
            HObject reduceImage = new HObject();
            modelHandle = null;
            try
            {
                if (image == null || region == null || createModelInfo == null)
                {
                    LogService.Instance.Error("创建模板失败：输入参数无效");
                    return false;
                }

                HOperatorSet.ReduceDomain(image, region, out reduceImage);


                HOperatorSet.CreateShapeModel(
                    reduceImage,
                    GetNumLevelsValue(createModelInfo.NumLevelsType),
                    createModelInfo.AngleStart,
                    createModelInfo.AngleEnd,
                    "auto",
                    "auto",
                    createModelInfo.MetricType.ToString(),
                    "auto",
                    "auto",
                    out modelId);

                modelHandle = modelId.Clone();
                LogService.Instance.Info($"形状模板创建成功，模板ID: {modelId}");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"创建形状模板失败: {ex.Message}");
                return false;
            }
            finally
            {
                modelId?.Dispose();
                reduceImage?.Dispose();
            }
        }

        /// <summary>
        /// 转换方法
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        private static HTuple GetNumLevelsValue(NumLevelsType type)
        {
            switch (type)
            {
                case NumLevelsType.Auto:
                    return new HTuple("auto");
                case NumLevelsType.Level3:
                    return new HTuple(3);
                case NumLevelsType.Level4:
                    return new HTuple(4);
                case NumLevelsType.Level5:
                    return new HTuple(5);
                default:
                    return new HTuple("auto");
            }
        }


        /// <summary>
        ///     匹配模板
        /// </summary>
        /// <param name="image">图片</param>
        /// <param name="findModelParam">匹配模板参数</param>
        /// <param name="result">匹配1结果</param>
        /// <returns></returns>
        public static bool FindShapeModel(HObject image, FindModelParam findModelParam, out ShapeMatchResult result)
        {
            result = null;
            HObject searchImage = null;
            bool needDisposeSearchImage = false;

            try
            {
                #region 1. 参数验证
                if (image == null || !image.IsInitialized())
                {
                    LogService.Instance.Error("输入图像为空或未初始化");
                    return false;
                }

                if (findModelParam == null)
                {
                    LogService.Instance.Error("模板参数为空");
                    return false;
                }

                // 获取模板句柄
                HTuple modelHandle = findModelParam.ShapeModeHandle;
                if (!findModelParam.IsValidHandle(modelHandle))
                {
                    LogService.Instance.Error($"模板 [{findModelParam.ModelName}] 句柄无效");
                    return false;
                }
                #endregion

                HOperatorSet.CopyObj(image, out searchImage, 1, -1);

                #region 3. 执行模板匹配
                HOperatorSet.FindShapeModel(
                    searchImage,
                    modelHandle,
                    -Math.PI,           // AngleStart: 起始角度 (-180°)
                    2 * Math.PI,        // AngleExtent: 角度范围 (360°)
                    0.5,                // MinScore: 最小匹配分数
                    1,                  // NumMatches: 最大匹配数量
                    0.5,                // MaxOverlap: 最大重叠率
                    "least_squares",    // SubPixel: 亚像素精度模式
                    0,                  // NumLevels: 金字塔层数 (0=使用创建时的值)
                    0.9,                // Greediness: 贪婪度 (0-1, 越高越快但可能漏检)
                    out HTuple row,
                    out HTuple column,
                    out HTuple angle,
                    out HTuple score);
                #endregion

                #region 4. 处理匹配结果
                if (row.Length > 0 && score.Length > 0)
                {
                    result = new ShapeMatchResult
                    {
                        Row = row.D,
                        Column = column.D,
                        Angle = angle.D,
                        Score = score.D,
                        Scale = 1.0,
                        ModelIndex = 0
                    };

                    LogService.Instance.Info($"模板 [{findModelParam.ModelName}] 匹配成功，" +
                        $"位置: ({result.Row:F2}, {result.Column:F2}), " +
                        $"角度: {result.Angle * 180 / Math.PI:F2}°, " +
                        $"分数: {result.Score:F3}");

                    return true;
                }
                else
                {
                    LogService.Instance.Warn($"模板 [{findModelParam.ModelName}] 未找到匹配结果");
                    return false;
                }
                #endregion
            }
            catch (HalconException hex)
            {
                LogService.Instance.Error($"模板匹配Halcon错误: {hex.GetErrorMessage()}");
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"模板匹配失败: {ex.Message}");
                return false;
            }
            finally
            {
                searchImage?.Dispose();
            }
        }


        /// <summary>
        /// 根据匹配结果计算机械坐标偏移量
        /// </summary>
        /// <param name="templatePos">模板匹配返回的像素中心坐标</param>
        /// <param name="CreateModePos">创建模板时的区域轮廓中心</param>
        /// <param name="stagePos">当前机械坐标</param>
        /// <param name="homMat2D">像素到机械的变换矩阵</param>
        /// <returns></returns>
        public static Position2D GetPixePosToStagePos(Position2D templatePos, Position2D CreateModePos, Position2D stagePos, HTuple homMat2D)
        {
            HTuple mechOffsetX, mechOffsetY;
            //1、计算像素差值
            double pixeDiffX = templatePos.X - CreateModePos.X;
            double pixeDiffY = templatePos.Y - CreateModePos.Y;

            //2、计算机械坐标差值
            HOperatorSet.AffineTransPoint2d(homMat2D, pixeDiffY, pixeDiffX, out mechOffsetY, out mechOffsetX);

            Position2D newStafePos = new Position2D();
            newStafePos.X = mechOffsetX + stagePos.X;
            newStafePos.Y = mechOffsetY + stagePos.Y;
            return newStafePos;
        }

        public static bool ReadTupele(string path, out HTuple hv_Tuples)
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



        public static (double x, double y) GetMarkeLocal(HObject Image, RoiItem shapeModeRoi, HTuple shapeModeHandle, List<RoiItem> caliperRoi, int caliperCount, HWindow hWindow)
        {
            // 模板创建时的参考位置（原始位置）
            double refRow = shapeModeRoi.Row;
            double refCol = shapeModeRoi.Col;
            double refAngle = 0;  //创建模板的角度  为0
            HTuple matchRow = new HTuple(), matchCol = new HTuple(), matchAngle = new HTuple(), matchScore = new HTuple();
            HObject hv_rec5 = new HObject();
            HObject cross = new HObject(); HObject intersectionPoint = new HObject();
            try
            {
                hv_rec5.Dispose();
                HOperatorSet.FindShapeModel(
                   Image,                          // 输入图像
                   shapeModeHandle,                // 模板句柄
                   new HTuple(-Math.PI),           // 起始角度
                   new HTuple(2 * Math.PI),        // 角度范围
                   new HTuple(0.5),                // 最小匹配分数
                   new HTuple(1),                  // 最大匹配数量
                   new HTuple(0.5),                // 最大重叠
                   "least_squares",                // 子像素精度
                   new HTuple(0),                  // 金字塔层级
                   new HTuple(0.9),                // 贪婪度
                   out matchRow,
                   out matchCol,
                   out matchAngle,
                   out matchScore);

                // 验证匹配结果
                if (matchScore.Length == 0 || matchScore.D < 0.5)
                {
                    LogService.Instance.Error($"模板匹配失败，分数: {(matchScore.Length > 0 ? matchScore.D.ToString("F3") : "无")}");
                    return (double.NaN, double.NaN);
                }

                // 获取匹配到的位置和角度
                double foundRow = matchRow.D;
                double foundCol = matchCol.D;
                double foundAngle = matchAngle.D;

                // 计算从原始位置到匹配位置的刚性变换矩阵
                HTuple homMat2D;
                HOperatorSet.VectorAngleToRigid(
                    refRow, refCol, 0,           // 原始位置和角度
                    foundRow, foundCol, foundAngle,     // 匹配后的位置和角度
                    out homMat2D);

                // 存储两组边缘点（对应两条直线）
                List<HTuple> allResultRows = new List<HTuple>();
                List<HTuple> allResultCols = new List<HTuple>();

                foreach (var roi in caliperRoi)
                {
                    double row, col, phi, length1, length2;
                    TransformRectangle2(homMat2D, roi.Row, roi.Col, roi.Phi, roi.Length1, roi.Length2, out row, out col, out phi, out length1, out length2);
                    HOperatorSet.GenRectangle2(out HObject rectangle1, row, col, phi, length1, length2);



                    // 创建变换后的临时 ROI（不修改原始 ROI）
                    RoiItem transformedRoi = new RoiItem
                    {
                        Row = row,
                        Col = col,
                        Phi = phi,
                        Length1 = length1,
                        Length2 = length2,
                        RoiType = RoiType.RotatedRectangle
                    };

                    RakeCaliperInfo rakeCaliperInfo = new RakeCaliperInfo();

                    rakeCaliperInfo.Elements = caliperCount;
                    rakeCaliperInfo.Select = EdgeSelect.First;
                    rakeCaliperInfo.Transition = EdgeTransition.Negative;
                    rakeCaliperInfo.SetRakeParam(transformedRoi);

                    // 调用rake卡尺工具检测边缘
                    HObject regions;
                    HTuple resultRow, resultCol;
                    rake(Image, out regions, rakeCaliperInfo, out resultRow, out resultCol);


                    // 存储边缘点
                    allResultRows.Add(resultRow);
                    allResultCols.Add(resultCol);

                    HObject ho_RegionLines = new HObject();

                    HOperatorSet.SetColor(hWindow, "green");
                    HOperatorSet.GenCrossContourXld(out cross, resultRow, resultCol, 10, 0);
                    HOperatorSet.DispObj(cross, hWindow);

                    HOperatorSet.GenContourPolygonXld(out ho_RegionLines, resultRow, resultCol);
                    // 释放资源
                    regions.Dispose();
                    resultRow.Dispose();
                    resultCol.Dispose();

                }

                // 调用公共方法计算交点
                if (FitLinesAndCalculateIntersection(allResultRows, allResultCols, out double x, out double y))
                {
                    LogService.Instance.Info($"直线交点计算成功: Stage_X={x:F4}, Stage_Y={y:F4}");
                    HOperatorSet.SetColor(hWindow, "red");
                    HOperatorSet.GenCrossContourXld(out intersectionPoint, y, x, 6, 1.23);
                    HOperatorSet.DispObj(intersectionPoint, hWindow);
                    return (x, y);
                }
                else
                {
                    LogService.Instance.Error($"直线交点计算失败");
                    return (double.NaN, double.NaN);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex}");
                return (double.NaN, double.NaN);
            }
            finally
            {
                matchRow.Dispose();
                matchCol.Dispose();
                matchAngle.Dispose();
                matchScore.Dispose();
            }
        }

        public static (double x, double y) GetMarkeLocal(HObject Image, CaliperInfo caliperInfo/*, HWindow hWindow*/)
        {
            // 参数验证
            if (caliperInfo == null)
            {
                LogService.Instance.Error("CaliperInfo 不能为空");
                return (double.NaN, double.NaN);
            }

            if (caliperInfo.RakeParams == null || caliperInfo.RakeParams.Count < 2)
            {
                LogService.Instance.Error("卡尺ROI数量不足，需要至少2个卡尺来拟合两条直线");
                return (double.NaN, double.NaN);
            }

            // 从 CaliperInfo 中提取参数
            RoiItem shapeModeRoi = caliperInfo.ShapeModeRoi;
            HTuple shapeModeHandle = caliperInfo.shapeModeHandle;

            // 模板创建时的参考位置（原始位置）
            double refRow = shapeModeRoi.Row;
            double refCol = shapeModeRoi.Col;

            HTuple matchRow, matchCol, matchAngle, matchScore;
            // 形状模板匹配
            HOperatorSet.FindShapeModel(
                       Image,                          // 输入图像
                       shapeModeHandle,                // 模板句柄
                       new HTuple(-Math.PI),           // 起始角度
                       new HTuple(2 * Math.PI),        // 角度范围
                       new HTuple(0.3),                // 最小匹配分数
                       new HTuple(1),                  // 最大匹配数量
                       new HTuple(0.5),                // 最大重叠
                       "least_squares",                // 子像素精度
                       new HTuple(0),                  // 金字塔层级
                       new HTuple(0.9),                // 贪婪度
                       out matchRow,
                       out matchCol,
                       out matchAngle,
                       out matchScore);

            // 验证匹配结果
            if (matchScore.Length == 0 || matchScore.D < 0.3)
            {
                LogService.Instance.Error($"模板匹配失败，分数: {(matchScore.Length > 0 ? matchScore.D.ToString("F3") : "无")}");
                matchRow.Dispose();
                matchCol.Dispose();
                matchAngle.Dispose();
                matchScore.Dispose();
                return (double.NaN, double.NaN);
            }

            HOperatorSet.GetShapeModelContours(out HObject hv_Model, shapeModeHandle, 1);
            HTuple hv_HomMat2D = new HTuple();
            hv_HomMat2D.Dispose();
            //计算从"原始位置"到"匹配位置"的变换矩阵
            HOperatorSet.VectorAngleToRigid(0, 0, 0, matchRow, matchCol, matchAngle, out hv_HomMat2D);

            HObject ho_ContoursAffineTrans = new HObject();
            ho_ContoursAffineTrans.Dispose();
            //将模板轮廓按照变换矩阵进行旋转和平移
            HOperatorSet.AffineTransContourXld(hv_Model, out ho_ContoursAffineTrans,
                hv_HomMat2D);


            // 获取匹配到的位置和角度
            double foundRow = matchRow.D;
            double foundCol = matchCol.D;
            double foundAngle = matchAngle.D;

            // 计算从原始位置到匹配位置的刚性变换矩阵
            HTuple homMat2D;
            HOperatorSet.VectorAngleToRigid(
                refRow, refCol, 0,                      // 原始位置和角度
                foundRow, foundCol, foundAngle,         // 匹配后的位置和角度
                out homMat2D);

            // 存储两组边缘点（对应两条直线）
            List<HTuple> allResultRows = new List<HTuple>();
            List<HTuple> allResultCols = new List<HTuple>();

            try
            {
                // 遍历每个 RakeParam 进行边缘检测
                foreach (var rakeParam in caliperInfo.RakeParams)
                {
                    if (rakeParam.RoiItem == null)
                    {
                        LogService.Instance.Warn("RakeParam 中的 RoiItem 为空，跳过");
                        continue;
                    }

                    var roi = rakeParam.RoiItem;

                    // 对 ROI 进行仿射变换
                    double row, col, phi, length1, length2;
                    TransformRectangle2(homMat2D, roi.Row, roi.Col, roi.Phi, roi.Length1, roi.Length2,
                        out row, out col, out phi, out length1, out length2);

                    HOperatorSet.GenRectangle2(out HObject rectangle1, row, col, phi, length1, length2);


                    // 创建变换后的临时 ROI（不修改原始 ROI）
                    RoiItem transformedRoi = new RoiItem
                    {
                        Row = row,
                        Col = col,
                        Phi = phi,
                        Length1 = length1,
                        Length2 = length2,
                        RoiType = RoiType.RotatedRectangle
                    };

                    if (rakeParam.RakeInfo == null)
                    {
                        LogService.Instance.Error("当前卡尺参数为空");
                        return (double.NaN, double.NaN);
                    }

                    RakeCaliperInfo rakeCaliperInfo = (RakeCaliperInfo)rakeParam.RakeInfo!.Clone();
                    rakeCaliperInfo.SetRakeParam(transformedRoi);

                    // 调用 rake 卡尺工具检测边缘
                    HObject regions;
                    HTuple resultRow, resultCol;
                    rake(Image, out regions, rakeCaliperInfo, out resultRow, out resultCol);

                    // 存储边缘点（注意：这里不能立即释放 resultRow 和 resultCol）
                    allResultRows.Add(resultRow);
                    allResultCols.Add(resultCol);

                    HOperatorSet.GenCrossContourXld(out HObject cross12, resultRow, resultCol, 10, 0);

                    // 释放 regions
                    regions.Dispose();
                }

                // 调用公共方法计算交点
                if (FitLinesAndCalculateIntersection(allResultRows, allResultCols, out double x, out double y))
                {
                    LogService.Instance.Info($"直线交点计算成功: Stage_X={x:F4}, Stage_Y={y:F4}");
                    return (x, y);
                }
                else
                {
                    LogService.Instance.Error($"直线交点计算失败");
                    return (double.NaN, double.NaN);
                }
            }
            finally
            {
                // 统一释放资源
                matchRow.Dispose();
                matchCol.Dispose();
                matchAngle.Dispose();
                matchScore.Dispose();
                homMat2D.Dispose();
                shapeModeHandle.Dispose();

                // 释放边缘点结果
                foreach (var row in allResultRows)
                {
                    row?.Dispose();
                }
                foreach (var col in allResultCols)
                {
                    col?.Dispose();
                }
            }
        }

        public static (double x, double y) GetMarkeLocal(FrameData FrameData, CaliperInfo caliperInfo/*, HWindow hWindow*/)
        {
            // 参数验证
            if (caliperInfo == null)
            {
                LogService.Instance.Error("CaliperInfo 不能为空");
                return (double.NaN, double.NaN);
            }

            if (caliperInfo.RakeParams == null || caliperInfo.RakeParams.Count < 2)
            {
                LogService.Instance.Error("卡尺ROI数量不足，需要至少2个卡尺来拟合两条直线");
                return (double.NaN, double.NaN);
            }

            // 从 CaliperInfo 中提取参数
            RoiItem shapeModeRoi = caliperInfo.ShapeModeRoi;
            HTuple shapeModeHandle = caliperInfo.shapeModeHandle;
            HObject Image;
            Image = FrameData.ToHObject();
            // 模板创建时的参考位置（原始位置）
            double refRow = shapeModeRoi.Row;
            double refCol = shapeModeRoi.Col;

            HTuple matchRow, matchCol, matchAngle, matchScore;
            // 形状模板匹配
            HOperatorSet.FindShapeModel(
                       Image,                          // 输入图像
                       shapeModeHandle,                // 模板句柄
                       new HTuple(-Math.PI),           // 起始角度
                       new HTuple(2 * Math.PI),        // 角度范围
                       new HTuple(0.5),                // 最小匹配分数
                       new HTuple(1),                  // 最大匹配数量
                       new HTuple(0.5),                // 最大重叠
                       "least_squares",                // 子像素精度
                       new HTuple(0),                  // 金字塔层级
                       new HTuple(0.9),                // 贪婪度
                       out matchRow,
                       out matchCol,
                       out matchAngle,
                       out matchScore);

            // 验证匹配结果
            if (matchScore.Length == 0 || matchScore.D < 0.5)
            {
                LogService.Instance.Error($"模板匹配失败，分数: {(matchScore.Length > 0 ? matchScore.D.ToString("F3") : "无")}");
                matchRow.Dispose();
                matchCol.Dispose();
                matchAngle.Dispose();
                matchScore.Dispose();
                Image.Dispose();
                return (double.NaN, double.NaN);
            }

            // 获取匹配到的位置和角度
            double foundRow = matchRow.D;
            double foundCol = matchCol.D;
            double foundAngle = matchAngle.D;

            // 计算从原始位置到匹配位置的刚性变换矩阵
            HTuple homMat2D;
            HOperatorSet.VectorAngleToRigid(
                refRow, refCol, 0,                      // 原始位置和角度
                foundRow, foundCol, foundAngle,         // 匹配后的位置和角度
                out homMat2D);

            // 存储两组边缘点（对应两条直线）
            List<HTuple> allResultRows = new List<HTuple>();
            List<HTuple> allResultCols = new List<HTuple>();

            try
            {
                // 遍历每个 RakeParam 进行边缘检测
                foreach (var rakeParam in caliperInfo.RakeParams)
                {
                    if (rakeParam.RoiItem == null)
                    {
                        LogService.Instance.Warn("RakeParam 中的 RoiItem 为空，跳过");
                        continue;
                    }

                    var roi = rakeParam.RoiItem;

                    // 对 ROI 进行仿射变换
                    double row, col, phi, length1, length2;
                    TransformRectangle2(homMat2D, roi.Row, roi.Col, roi.Phi, roi.Length1, roi.Length2,
                        out row, out col, out phi, out length1, out length2);

                    HOperatorSet.GenRectangle2(out HObject rectangle, row, col, phi, length1, length2);

                    // 创建变换后的临时 ROI（不修改原始 ROI）
                    RoiItem transformedRoi = new RoiItem
                    {
                        Row = row,
                        Col = col,
                        Phi = phi,
                        Length1 = length1,
                        Length2 = length2,
                        RoiType = RoiType.RotatedRectangle
                    };

                    if (rakeParam.RakeInfo == null)
                    {
                        LogService.Instance.Error("当前卡尺参数为空");
                        return (double.NaN, double.NaN);
                    }

                    RakeCaliperInfo rakeCaliperInfo = (RakeCaliperInfo)rakeParam.RakeInfo!.Clone();
                    rakeCaliperInfo.SetRakeParam(transformedRoi);

                    // 调用 rake 卡尺工具检测边缘
                    HObject regions;
                    HTuple resultRow, resultCol;
                    rake(Image, out regions, rakeCaliperInfo, out resultRow, out resultCol);

                    // 存储边缘点（注意：这里不能立即释放 resultRow 和 resultCol）
                    allResultRows.Add(resultRow);
                    allResultCols.Add(resultCol);


                    HOperatorSet.GenCrossContourXld(out HObject cross123, resultRow, resultCol, 10, 0);

                    // 释放 regions
                    regions.Dispose();
                }

                // 调用公共方法计算交点
                if (FitLinesAndCalculateIntersection(allResultRows, allResultCols, out double x, out double y))
                {
                    LogService.Instance.Info($"直线交点计算成功: Stage_X={x:F4}, Stage_Y={y:F4}");
                    return (x, y);
                }
                else
                {
                    LogService.Instance.Error($"直线距离计算失败");
                    return (double.NaN, double.NaN);
                }
            }
            finally
            {
                // 统一释放资源
                matchRow.Dispose();
                matchCol.Dispose();
                matchAngle.Dispose();
                matchScore.Dispose();
                homMat2D.Dispose();
                shapeModeHandle.Dispose();
                Image.Dispose();

                // 释放边缘点结果
                foreach (var row in allResultRows)
                {
                    row?.Dispose();
                }
                foreach (var col in allResultCols)
                {
                    col?.Dispose();
                }
            }
        }

        public static (double x, double y, HObject cont1, HObject cont2) GetMarkeLocalgap(FrameData FrameData, CaliperInfo caliperInfo/*, HWindow hWindow*/)
        {
            HObject contour1 = null;
            HObject contour2 = null;
            // 参数验证
            if (caliperInfo == null)
            {
                LogService.Instance.Error("CaliperInfo 不能为空");
                return (double.NaN, double.NaN, contour1, contour2);
            }

            if (caliperInfo.RakeParams == null || caliperInfo.RakeParams.Count < 2)
            {
                LogService.Instance.Error("卡尺ROI数量不足，需要至少2个卡尺来拟合两条直线");
                return (double.NaN, double.NaN, contour1, contour2);
            }

            // 从 CaliperInfo 中提取参数
            RoiItem shapeModeRoi = caliperInfo.ShapeModeRoi;
            HTuple shapeModeHandle = caliperInfo.shapeModeHandle;
            HObject Image;
            Image = FrameData.ToHObject();
            // 模板创建时的参考位置（原始位置）
            double refRow = shapeModeRoi.Row;
            double refCol = shapeModeRoi.Col;

            HTuple matchRow, matchCol, matchAngle, matchScore;
            // 形状模板匹配
            HOperatorSet.FindShapeModel(
                       Image,                          // 输入图像
                       shapeModeHandle,                // 模板句柄
                       new HTuple(-Math.PI),           // 起始角度
                       new HTuple(2 * Math.PI),        // 角度范围
                       new HTuple(0.5),                // 最小匹配分数
                       new HTuple(1),                  // 最大匹配数量
                       new HTuple(0.5),                // 最大重叠
                       "least_squares",                // 子像素精度
                       new HTuple(0),                  // 金字塔层级
                       new HTuple(0.9),                // 贪婪度
                       out matchRow,
                       out matchCol,
                       out matchAngle,
                       out matchScore);

            // 验证匹配结果
            if (matchScore.Length == 0 || matchScore.D < 0.5)
            {
                LogService.Instance.Error($"模板匹配失败，分数: {(matchScore.Length > 0 ? matchScore.D.ToString("F3") : "无")}");
                matchRow.Dispose();
                matchCol.Dispose();
                matchAngle.Dispose();
                matchScore.Dispose();
                Image.Dispose();
                return (double.NaN, double.NaN, contour1, contour2);
            }

            // 获取匹配到的位置和角度
            double foundRow = matchRow.D;
            double foundCol = matchCol.D;
            double foundAngle = matchAngle.D;

            // 计算从原始位置到匹配位置的刚性变换矩阵
            HTuple homMat2D;
            HOperatorSet.VectorAngleToRigid(
                refRow, refCol, 0,                      // 原始位置和角度
                foundRow, foundCol, foundAngle,         // 匹配后的位置和角度
                out homMat2D);

            // 存储两组边缘点（对应两条直线）
            List<HTuple> allResultRows = new List<HTuple>();
            List<HTuple> allResultCols = new List<HTuple>();

            try
            {
                // 遍历每个 RakeParam 进行边缘检测
                foreach (var rakeParam in caliperInfo.RakeParams)
                {
                    if (rakeParam.RoiItem == null)
                    {
                        LogService.Instance.Warn("RakeParam 中的 RoiItem 为空，跳过");
                        continue;
                    }

                    var roi = rakeParam.RoiItem;

                    // 对 ROI 进行仿射变换
                    double row, col, phi, length1, length2;
                    TransformRectangle2(homMat2D, roi.Row, roi.Col, roi.Phi, roi.Length1, roi.Length2,
                        out row, out col, out phi, out length1, out length2);

                    // 创建变换后的临时 ROI（不修改原始 ROI）
                    RoiItem transformedRoi = new RoiItem
                    {
                        Row = row,
                        Col = col,
                        Phi = phi,
                        Length1 = length1,
                        Length2 = length2,
                        RoiType = RoiType.RotatedRectangle
                    };

                    if (rakeParam.RakeInfo == null)
                    {
                        LogService.Instance.Error("当前卡尺参数为空");
                        return (double.NaN, double.NaN, contour1, contour2);
                    }

                    RakeCaliperInfo rakeCaliperInfo = (RakeCaliperInfo)rakeParam.RakeInfo!.Clone();
                    rakeCaliperInfo.SetRakeParam(transformedRoi);

                    // 调用 rake 卡尺工具检测边缘
                    HObject regions;
                    HTuple resultRow, resultCol;
                    rake(Image, out regions, rakeCaliperInfo, out resultRow, out resultCol);

                    // 存储边缘点（注意：这里不能立即释放 resultRow 和 resultCol）
                    allResultRows.Add(resultRow);
                    allResultCols.Add(resultCol);

                    // 释放 regions
                    regions.Dispose();
                }

                // 调用公共方法计算交点
                if (FitLinesAndCalculateDistance(allResultRows, allResultCols, out double x, out double y, out contour1, out contour2))
                {
                    //LogService.Instance.Info($"直线距离计算成功: X={x:F4}");
                    return (x, y, contour1, contour2);
                }
                else
                {
                    LogService.Instance.Error($"直线距离计算失败");
                    return (double.NaN, double.NaN, contour1, contour2);
                }
            }
            finally
            {
                // 统一释放资源
                matchRow.Dispose();
                matchCol.Dispose();
                matchAngle.Dispose();
                matchScore.Dispose();
                homMat2D.Dispose();
                shapeModeHandle.Dispose();
                Image.Dispose();

                // 释放边缘点结果
                foreach (var row in allResultRows)
                {
                    row?.Dispose();
                }
                foreach (var col in allResultCols)
                {
                    col?.Dispose();
                }
            }
        }

        /// <summary>
        /// 对旋转矩形进行仿射变换，返回变换后的矩形参数
        /// </summary>
        /// <param name="homMat2D">仿射变换矩阵</param>
        /// <param name="rectRow">原始矩形中心Row</param>
        /// <param name="rectCol">原始矩形中心Col</param>
        /// <param name="rectPhi">原始矩形角度(弧度)</param>
        /// <param name="rectLength1">原始矩形主轴半长</param>
        /// <param name="rectLength2">原始矩形副轴半长</param>
        /// <param name="newRow">输出：新矩形中心Row</param>
        /// <param name="newCol">输出：新矩形中心Col</param>
        /// <param name="newPhi">输出：新矩形角度(弧度)</param>
        /// <param name="newLength1">输出：新矩形主轴半长</param>
        /// <param name="newLength2">输出：新矩形副轴半长</param>
        public static void TransformRectangle2(
            HTuple homMat2D,
            double rectRow, double rectCol, double rectPhi, double rectLength1, double rectLength2,
            out double newRow, out double newCol, out double newPhi, out double newLength1, out double newLength2)
        {
            // 计算矩形主轴方向端点（距中心 Length1）
            HTuple endRow1 = rectRow - rectLength1 * Math.Sin(rectPhi);
            HTuple endCol1 = rectCol + rectLength1 * Math.Cos(rectPhi);

            // 计算矩形副轴方向端点（距中心 Length2）
            HTuple endRow2 = rectRow - rectLength2 * Math.Cos(rectPhi);
            HTuple endCol2 = rectCol - rectLength2 * Math.Sin(rectPhi);

            // 对三个关键点进行仿射变换
            HTuple newCenterRow, newCenterCol;
            HTuple newEndRow1, newEndCol1;
            HTuple newEndRow2, newEndCol2;

            HOperatorSet.AffineTransPoint2d(homMat2D, rectRow, rectCol, out newCenterRow, out newCenterCol);
            HOperatorSet.AffineTransPoint2d(homMat2D, endRow1, endCol1, out newEndRow1, out newEndCol1);
            HOperatorSet.AffineTransPoint2d(homMat2D, endRow2, endCol2, out newEndRow2, out newEndCol2);

            // 计算变换后的矩形参数
            newRow = newCenterRow.D;
            newCol = newCenterCol.D;

            // 新的 Length1（主轴半长）
            double diffRow1 = newEndRow1.D - newCenterRow.D;
            double diffCol1 = newEndCol1.D - newCenterCol.D;
            newLength1 = Math.Sqrt(diffRow1 * diffRow1 + diffCol1 * diffCol1);

            // 新的 Length2（副轴半长）
            double diffRow2 = newEndRow2.D - newCenterRow.D;
            double diffCol2 = newEndCol2.D - newCenterCol.D;
            newLength2 = Math.Sqrt(diffRow2 * diffRow2 + diffCol2 * diffCol2);

            // 新的角度 Phi
            newPhi = Math.Atan2(-diffRow1, diffCol1);

            endRow1.Dispose();
            endCol1.Dispose();
            endRow2.Dispose();
            endCol2.Dispose();

            newCenterRow.Dispose();
            newCenterCol.Dispose();
            newEndRow1.Dispose();
            newEndCol1.Dispose();
            newEndRow2.Dispose();
            newEndCol2.Dispose();
        }


        /// <summary>
        /// 根据两组边缘点拟合直线并计算交点
        /// </summary>
        /// <param name="allResultRows">边缘点行坐标列表（至少2组）</param>
        /// <param name="allResultCols">边缘点列坐标列表（至少2组）</param>
        /// <param name="x">输出：交点X坐标（列坐标）</param>
        /// <param name="y">输出：交点Y坐标（行坐标）</param>
        /// <returns>是否成功计算交点</returns>
        public static bool FitLinesAndCalculateIntersection(
            List<HTuple> allResultRows,
            List<HTuple> allResultCols,
            out double x,
            out double y)
        {
            // 初始化输出参数
            x = double.NaN;
            y = double.NaN;

            // ========== 验证边缘点数量 ==========
            if (allResultRows == null || allResultCols == null)
            {
                return false;
            }

            if (allResultRows.Count < 2 || allResultCols.Count < 2)
            {
                return false;
            }

            // 检查每组边缘点是否足够拟合直线（至少需要2个点）
            if (allResultRows[0].Length < 2 || allResultRows[1].Length < 2)
            {
                return false;
            }

            HObject contour1 = null;
            HObject contour2 = null;
            HObject contour3 = null;
            HObject contour4 = null;

            HObject contour5 = null;
            HObject contour6 = null;
            HObject contour7 = null;
            HObject contour8 = null;

            HObject contour9 = null;
            HObject contour10 = null;

            // ========== 拟合两条直线（亚像素级别） ==========
            HTuple rowBegin1 = null, colBegin1 = null, rowEnd1 = null, colEnd1 = null, nr1 = null, nc1 = null, dist1 = null;
            HTuple rowBegin2 = null, colBegin2 = null, rowEnd2 = null, colEnd2 = null, nr2 = null, nc2 = null, dist2 = null;
            HTuple rowBegin3 = null, colBegin3 = null, rowEnd3 = null, colEnd3 = null, nr3 = null, nc3 = null, dist3 = null;
            HTuple rowBegin4 = null, colBegin4 = null, rowEnd4 = null, colEnd4 = null, nr4 = null, nc4 = null, dist4 = null;

            HTuple rowBegin5 = null, colBegin5 = null, rowEnd5 = null, colEnd5 = null, nr5 = null, nc5 = null, dist5 = null;
            HTuple rowBegin6 = null, colBegin6 = null, rowEnd6 = null, colEnd6 = null, nr6 = null, nc6 = null, dist6 = null;
            HTuple rowBegin7 = null, colBegin7 = null, rowEnd7 = null, colEnd7 = null, nr7 = null, nc7 = null, dist7 = null;
            HTuple rowBegin8 = null, colBegin8 = null, rowEnd8 = null, colEnd8 = null, nr8 = null, nc8 = null, dist8 = null;

            HTuple rowBegin9 = null, colBegin9 = null, rowEnd9 = null, colEnd9 = null, nr9 = null, nc9 = null, dist9 = null;
            HTuple rowBegin10 = null, colBegin10 = null, rowEnd10 = null, colEnd10 = null, nr10 = null, nc10 = null, dist10 = null;


            HTuple intersectRow = new HTuple(), intersectCol = new HTuple(), isParallel = new HTuple();
            HTuple intersectRow1 = new HTuple(), intersectCol1 = new HTuple(), isParallel1 = new HTuple();

            HTuple intersectRow3 = new HTuple(), intersectCol3 = new HTuple(), isParallel3 = new HTuple();
            HTuple intersectRow4 = new HTuple(), intersectCol4 = new HTuple(), isParallel4 = new HTuple();

            try
            {
                // 拟合第一条直线
                HOperatorSet.GenContourPolygonXld(out contour1, allResultRows[0], allResultCols[0]);
                HOperatorSet.FitLineContourXld(
                    contour1,
                    "tukey",           // 鲁棒拟合算法，对异常点不敏感
                    -1,                // 最大迭代次数
                    0, 5, 2,           // 参数
                    out rowBegin1, out colBegin1,
                    out rowEnd1, out colEnd1,
                    out nr1, out nc1, out dist1);

                // 拟合第二条直线
                HOperatorSet.GenContourPolygonXld(out contour2, allResultRows[1], allResultCols[1]);
                HOperatorSet.FitLineContourXld(
                    contour2,
                    "tukey",
                    -1,
                    0, 5, 2,
                    out rowBegin2, out colBegin2,
                    out rowEnd2, out colEnd2,
                    out nr2, out nc2, out dist2);

                if ((allResultRows.Count == 4 && allResultCols.Count == 4) || (allResultRows.Count == 8 && allResultCols.Count == 8))
                {
                    // 拟合第二条直线
                    HOperatorSet.GenContourPolygonXld(out contour3, allResultRows[2], allResultCols[2]);
                    HOperatorSet.FitLineContourXld(
                        contour3,
                        "tukey",
                        -1,
                        0, 5, 2,
                        out rowBegin3, out colBegin3,
                        out rowEnd3, out colEnd3,
                        out nr3, out nc3, out dist3);


                    // 拟合第二条直线
                    HOperatorSet.GenContourPolygonXld(out contour4, allResultRows[3], allResultCols[3]);
                    HOperatorSet.FitLineContourXld(
                        contour4,
                        "tukey",
                        -1,
                        0, 5, 2,
                        out rowBegin4, out colBegin4,
                        out rowEnd4, out colEnd4,
                        out nr4, out nc4, out dist4);
                }


                if (allResultRows.Count == 8 && allResultCols.Count == 8)
                {
                    // 拟合第二条直线
                    HOperatorSet.GenContourPolygonXld(out contour5, allResultRows[4], allResultCols[4]);
                    HOperatorSet.FitLineContourXld(
                        contour5,
                        "tukey",
                        -1,
                        0, 5, 2,
                        out rowBegin5, out colBegin5,
                        out rowEnd5, out colEnd5,
                        out nr5, out nc5, out dist5);


                    // 拟合第二条直线
                    HOperatorSet.GenContourPolygonXld(out contour6, allResultRows[5], allResultCols[5]);
                    HOperatorSet.FitLineContourXld(
                        contour6,
                        "tukey",
                        -1,
                        0, 5, 2,
                        out rowBegin6, out colBegin6,
                        out rowEnd6, out colEnd6,
                        out nr6, out nc6, out dist6);

                    HOperatorSet.GenContourPolygonXld(out contour7, allResultRows[6], allResultCols[6]);
                    HOperatorSet.FitLineContourXld(
                        contour7,
                        "tukey",
                        -1,
                        0, 5, 2,
                        out rowBegin7, out colBegin7,
                        out rowEnd7, out colEnd7,
                        out nr7, out nc7, out dist7);

                    HOperatorSet.GenContourPolygonXld(out contour8, allResultRows[7], allResultCols[7]);
                    HOperatorSet.FitLineContourXld(
                        contour8,
                        "tukey",
                        -1,
                        0, 5, 2,
                        out rowBegin8, out colBegin8,
                        out rowEnd8, out colEnd8,
                        out nr8, out nc8, out dist8);
                }


                double rowPos = 0, colPos = 0;
                switch (allResultRows.Count)
                {
                    case 2:
                        // ========== 计算两条直线的交点（亚像素级别） ==========

                        HOperatorSet.IntersectionLines(
                            rowBegin1.D, colBegin1.D, rowEnd1.D, colEnd1.D,
                            rowBegin2.D, colBegin2.D, rowEnd2.D, colEnd2.D,
                            out intersectRow, out intersectCol, out isParallel);

                        rowPos = intersectRow;
                        colPos = intersectCol;

                        // 检查是否平行（无交点）
                        if (isParallel.I == 1)
                        {
                            return false;
                        }

                        break;
                    case 4:
                        HOperatorSet.IntersectionLines(
                            rowBegin3.D, colBegin3.D, rowEnd3.D, colEnd3.D,
                            rowBegin4.D, colBegin4.D, rowEnd4.D, colEnd4.D,
                            out intersectRow1, out intersectCol1, out isParallel1);

                        HOperatorSet.IntersectionLines(
                            rowBegin1.D, colBegin1.D, rowEnd1.D, colEnd1.D,
                            rowBegin2.D, colBegin2.D, rowEnd2.D, colEnd2.D,
                            out intersectRow, out intersectCol, out isParallel);

                        rowPos = (intersectRow1 + intersectRow) / 2;
                        colPos = (intersectCol1 + intersectCol) / 2;

                        break;

                    case 8:
                        HOperatorSet.IntersectionLines(
                            rowBegin3.D, colBegin3.D, rowEnd3.D, colEnd3.D,
                            rowBegin4.D, colBegin4.D, rowEnd4.D, colEnd4.D,
                            out intersectRow1, out intersectCol1, out isParallel1);


                        HOperatorSet.IntersectionLines(
                            rowBegin1.D, colBegin1.D, rowEnd1.D, colEnd1.D,
                            rowBegin2.D, colBegin2.D, rowEnd2.D, colEnd2.D,
                            out intersectRow, out intersectCol, out isParallel);


                        HOperatorSet.IntersectionLines(
                            rowBegin5.D, colBegin5.D, rowEnd5.D, colEnd5.D,
                            rowBegin6.D, colBegin6.D, rowEnd6.D, colEnd6.D,
                            out intersectRow3, out intersectCol3, out isParallel3);


                        HOperatorSet.IntersectionLines(
                            rowBegin7.D, colBegin7.D, rowEnd7.D, colEnd7.D,
                            rowBegin8.D, colBegin8.D, rowEnd8.D, colEnd8.D,
                            out intersectRow4, out intersectCol4, out isParallel4);


                        //拟合两条直线  找交点

                        // 假设你有一组点的行、列坐标数组（比如2个点或多个点）
                        double[] rowPoints = new double[] { intersectRow, intersectRow4 }; // 点的行坐标
                        double[] colPoints = new double[] { intersectCol, intersectCol4 };  // 点的列坐标


                        HOperatorSet.GenContourPolygonXld(out contour9, rowPoints, colPoints);
                        HOperatorSet.FitLineContourXld(
                            contour9,
                            "tukey",
                            -1,
                            0, 5, 2,
                            out rowBegin9, out colBegin9,
                            out rowEnd9, out colEnd9,
                            out nr9, out nc9, out dist9);


                        double[] rowPoints1 = new double[] { intersectRow1, intersectRow3 }; // 点的行坐标
                        double[] colPoints1 = new double[] { intersectCol1, intersectCol3 };  // 点的列坐标


                        HOperatorSet.GenContourPolygonXld(out contour10, rowPoints1, colPoints1);
                        HOperatorSet.FitLineContourXld(
                            contour10,
                            "tukey",
                            -1,
                            0, 5, 2,
                            out rowBegin10, out colBegin10,
                            out rowEnd10, out colEnd10,
                            out nr10, out nc10, out dist10);

                        HOperatorSet.IntersectionLines(
                            rowBegin9.D, colBegin9.D, rowEnd9.D, colEnd9.D,
                            rowBegin10.D, colBegin10.D, rowEnd10.D, colEnd10.D,
                            out intersectRow, out intersectCol, out isParallel);

                        rowPos = intersectRow;
                        colPos = intersectCol;

                        // 检查是否平行（无交点）
                        if (isParallel.I == 1)
                        {
                            return false;
                        }
                        break;
                }

                HOperatorSet.GenCrossContourXld(out HObject cross, rowPos, colPos, 20, 0);

                // 设置输出值 (Column = X, Row = Y)
                x = colPos;
                y = rowPos;

                return true;
            }
            catch (HalconException ex)
            {
                return false;
            }
            catch (Exception ex)
            {
                return false;
            }
            finally
            {

                contour1?.Dispose();
                contour2?.Dispose();
                contour3?.Dispose();
                contour4?.Dispose();
                contour5?.Dispose();
                contour6?.Dispose();
                contour7?.Dispose();
                contour8?.Dispose();
                contour9?.Dispose();
                contour10?.Dispose();

                intersectRow?.Dispose();
                intersectCol?.Dispose();
                isParallel?.Dispose();
                intersectRow1?.Dispose();
                intersectCol1?.Dispose();
                isParallel1?.Dispose();

                intersectRow3?.Dispose();
                intersectCol3?.Dispose();
                isParallel3?.Dispose();
                intersectRow4?.Dispose();
                intersectCol4?.Dispose();
                isParallel4?.Dispose();

                rowBegin1?.Dispose();
                colBegin1?.Dispose();
                rowEnd1?.Dispose();
                colEnd1?.Dispose();
                nr1?.Dispose();
                nc1?.Dispose();
                dist1?.Dispose();
                rowBegin2?.Dispose();
                colBegin2?.Dispose();
                rowEnd2?.Dispose();
                colEnd2?.Dispose();
                nr2?.Dispose();
                nc2?.Dispose();
                dist2?.Dispose();
                rowBegin3?.Dispose();
                colBegin3?.Dispose();
                rowEnd3?.Dispose();
                colEnd3?.Dispose();
                nr3?.Dispose();
                nc3?.Dispose();
                dist3?.Dispose();
                rowBegin4?.Dispose();
                colBegin4?.Dispose();
                rowEnd4?.Dispose();
                colEnd4?.Dispose();
                nr4?.Dispose();
                nc4?.Dispose();
                dist4?.Dispose();


                rowBegin5?.Dispose();
                colBegin5?.Dispose();
                rowEnd5?.Dispose();
                colEnd5?.Dispose();
                nr5?.Dispose();
                nc5?.Dispose();
                dist5?.Dispose();

                rowBegin6?.Dispose();
                colBegin6?.Dispose();
                rowEnd6?.Dispose();
                colEnd6?.Dispose();
                nr6?.Dispose();
                nc6?.Dispose();
                dist6?.Dispose();

                rowBegin7?.Dispose();
                colBegin7?.Dispose();
                rowEnd7?.Dispose();
                colEnd7?.Dispose();
                nr7?.Dispose();
                nc7?.Dispose();
                dist7?.Dispose();

                rowBegin8?.Dispose();
                colBegin8?.Dispose();
                rowEnd8?.Dispose();
                colEnd8?.Dispose();
                nr8?.Dispose();
                nc8?.Dispose();
                dist8?.Dispose();

                rowBegin4?.Dispose();
                colBegin4?.Dispose();
                rowEnd4?.Dispose();
                colEnd4?.Dispose();
                nr4?.Dispose();
                nc4?.Dispose();
                dist4?.Dispose();

                rowBegin4?.Dispose();
                colBegin4?.Dispose();
                rowEnd4?.Dispose();
                colEnd4?.Dispose();
                nr4?.Dispose();
                nc4?.Dispose();
                dist4?.Dispose();
            }
        }

        /// <summary>
        /// 根据两组边缘点拟合直线并测量两条直线距离
        /// 方式：取线1上10个点 -> 过点作垂线 -> 与线2求交 -> 点到点距离 -> 均值
        /// </summary>
        /// <param name="allResultRows">边缘点行坐标列表（至少2组）</param>
        /// <param name="allResultCols">边缘点列坐标列表（至少2组）</param>
        /// <param name="x">输出：两条直线的平均距离（像素）</param>
        /// <param name="y">输出：占位（可不用）</param>
        /// <returns>是否成功计算距离</returns>
        public static bool FitLinesAndCalculateDistance(
            List<HTuple> allResultRows,
            List<HTuple> allResultCols,
            out double x,
            out double y, out HObject cout1, out HObject cout2)
        {
            // 输出初始化
            x = double.NaN;
            y = double.NaN;
            cout1 = null;
            cout2 = null;
            // ========== 参数检查 ==========
            if (allResultRows == null || allResultCols == null)
                return false;

            if (allResultRows.Count < 2 || allResultCols.Count < 2)
                return false;

            if (allResultRows[0].Length < 2 || allResultRows[1].Length < 2)
                return false;

            HObject contour1 = null;
            HObject contour2 = null;

            try
            {
                // ========== 拟合两条直线 ==========
                HTuple rowBegin1, colBegin1, rowEnd1, colEnd1, nr1, nc1, dist1;
                HTuple rowBegin2, colBegin2, rowEnd2, colEnd2, nr2, nc2, dist2;

                HOperatorSet.GenContourPolygonXld(out contour1, allResultRows[0], allResultCols[0]);
                HOperatorSet.FitLineContourXld(
                    contour1,
                    "tukey",
                    -1,
                    0, 5, 2,
                    out rowBegin1, out colBegin1,
                    out rowEnd1, out colEnd1,
                    out nr1, out nc1, out dist1);

                HOperatorSet.GenContourPolygonXld(out contour2, allResultRows[1], allResultCols[1]);
                HOperatorSet.FitLineContourXld(
                    contour2,
                    "tukey",
                    -1,
                    0, 5, 2,
                    out rowBegin2, out colBegin2,
                    out rowEnd2, out colEnd2,
                    out nr2, out nc2, out dist2);

                // ========== 线1方向(等价于斜率)与垂线方向 ==========
                // 方向向量 d1 = (dr1, dc1)
                double dr1 = rowEnd1.D - rowBegin1.D;
                double dc1 = colEnd1.D - colBegin1.D;

                // 线1退化为点：无法定义斜率/方向
                if (Math.Abs(dr1) < 1e-12 && Math.Abs(dc1) < 1e-12)
                    return false;

                // 垂直方向向量 n1 = (-dc1, dr1) （与斜率求垂线等价）
                double nRow = -dc1;
                double nCol = dr1;

                const int sampleCount = 10;
                double sumDistance = 0.0;

                // ========== 取10个点，做10条垂线与线2求交 ==========
                for (int i = 0; i < sampleCount; i++)
                {
                    double t = (sampleCount == 1) ? 0.5 : (double)i / (sampleCount - 1);

                    // 线1上的点 Pi
                    double rowP = rowBegin1.D + t * dr1;
                    double colP = colBegin1.D + t * dc1;

                    // 垂线第二点 Pi2（任意非零长度即可）
                    double rowP2 = rowP + nRow;
                    double colP2 = colP + nCol;

                    // 求垂线与线2交点 Qi
                    HOperatorSet.IntersectionLines(
                        rowP, colP, rowP2, colP2,
                        rowBegin2.D, colBegin2.D, rowEnd2.D, colEnd2.D,
                        out HTuple intersectRow, out HTuple intersectCol, out HTuple isParallel);

                    try
                    {
                        //失败直接返回 false
                        if (isParallel.I == 1)
                            return false;

                        double rowQ = intersectRow.D;
                        double colQ = intersectCol.D;

                        // 点到点距离
                        double dRow = rowQ - rowP;
                        double dCol = colQ - colP;
                        double d = Math.Sqrt(dRow * dRow + dCol * dCol);

                        sumDistance += d;
                    }
                    finally
                    {
                        intersectRow?.Dispose();
                        intersectCol?.Dispose();
                        isParallel?.Dispose();
                    }
                }

                // 平均距离（像素）
                x = sumDistance / sampleCount;
                y = 0; // 占位

                cout1 = contour1;
                cout2 = contour2;
                return true;
            }
            catch (HalconException)
            {
                return false;
            }
            catch
            {
                return false;
            }
            finally
            {
                contour1?.Dispose();
                contour2?.Dispose();
            }
        }

        /// <summary>
        /// 计算旋转矩形（仿射矩形） 四个顶点坐标和四条边中点坐标
        /// </summary>
        /// <param name="hv_CenterY">旋转矩形中心的行坐标（Y 轴）</param>
        /// <param name="hv_CenterX">旋转矩形中心的列坐标（X 轴）</param>
        /// <param name="hv_Phi">旋转角（弧度制，绕中心旋转的角度）</param>
        /// <param name="hv_Len1">矩形边长</param>
        /// <param name="hv_Len2">矩形边长</param>
        /// <param name="hv_CornerY">矩形 4 个顶点的行 坐标（按左上→右上→右下→左下顺序）</param>
        /// <param name="hv_CornerX">矩形 4 个顶点的列 坐标（按左上→右上→右下→左下顺序）</param></param>
        /// <param name="hv_LineCenterY">矩形 4 条边的中点行坐标（按上边→右边→下边→左边顺序）</param>
        /// <param name="hv_LineCenterX">矩形 4 条边的中点列坐标（按上边→右边→下边→左边顺序）</param>
        public static void GetRectangle2Pos(HTuple hv_CenterY, HTuple hv_CenterX, HTuple hv_Phi,
    HTuple hv_Len1, HTuple hv_Len2, out HTuple hv_CornerY, out HTuple hv_CornerX,
    out HTuple hv_LineCenterY, out HTuple hv_LineCenterX)
        {



            // Local iconic variables 

            // Local control variables 

            HTuple hv_RowT = null, hv_ColT = null, hv_Cos = null;
            HTuple hv_Sin = null;
            // Initialize local and output iconic variables 
            //矩形端点坐标变量、边中心坐标变量初始化
            hv_CornerX = new HTuple();
            hv_CornerY = new HTuple();
            hv_LineCenterX = new HTuple();
            hv_LineCenterY = new HTuple();

            //临时变量初始化
            hv_RowT = 0;
            hv_ColT = 0;

            //判断仿射矩形是否有效
            if ((int)((new HTuple(hv_Len1.TupleLessEqual(0))).TupleOr(new HTuple(hv_Len2.TupleLessEqual(
                0)))) != 0)
            {

                return;
            }

            //计算仿射矩形角度的正弦值、余弦值
            HOperatorSet.TupleCos(hv_Phi, out hv_Cos);
            HOperatorSet.TupleSin(hv_Phi, out hv_Sin);

            //矩形第一个端点坐标
            hv_ColT = (hv_CenterX - (hv_Len1 * hv_Cos)) - (hv_Len2 * hv_Sin);
            hv_RowT = hv_CenterY - (((-hv_Len1) * hv_Sin) + (hv_Len2 * hv_Cos));
            hv_CornerY = hv_CornerY.TupleConcat(hv_RowT);
            hv_CornerX = hv_CornerX.TupleConcat(hv_ColT);

            //矩形第二个端点坐标
            hv_ColT = (hv_CenterX + (hv_Len1 * hv_Cos)) - (hv_Len2 * hv_Sin);
            hv_RowT = hv_CenterY - ((hv_Len1 * hv_Sin) + (hv_Len2 * hv_Cos));
            hv_CornerY = hv_CornerY.TupleConcat(hv_RowT);
            hv_CornerX = hv_CornerX.TupleConcat(hv_ColT);

            //矩形第三个端点坐标
            hv_ColT = (hv_CenterX + (hv_Len1 * hv_Cos)) + (hv_Len2 * hv_Sin);
            hv_RowT = hv_CenterY - ((hv_Len1 * hv_Sin) - (hv_Len2 * hv_Cos));
            hv_CornerY = hv_CornerY.TupleConcat(hv_RowT);
            hv_CornerX = hv_CornerX.TupleConcat(hv_ColT);

            //矩形第四个端点坐标
            hv_ColT = (hv_CenterX - (hv_Len1 * hv_Cos)) + (hv_Len2 * hv_Sin);
            hv_RowT = hv_CenterY - (((-hv_Len1) * hv_Sin) - (hv_Len2 * hv_Cos));
            hv_CornerY = hv_CornerY.TupleConcat(hv_RowT);
            hv_CornerX = hv_CornerX.TupleConcat(hv_ColT);

            //矩形第一条边中心坐标
            if (hv_LineCenterY == null)
                hv_LineCenterY = new HTuple();
            hv_LineCenterY[0] = ((hv_CornerY.TupleSelect(0)) + (hv_CornerY.TupleSelect(1))) * 0.5;
            if (hv_LineCenterX == null)
                hv_LineCenterX = new HTuple();
            hv_LineCenterX[0] = ((hv_CornerX.TupleSelect(0)) + (hv_CornerX.TupleSelect(1))) * 0.5;

            //矩形第二条边中心坐标
            if (hv_LineCenterY == null)
                hv_LineCenterY = new HTuple();
            hv_LineCenterY[1] = ((hv_CornerY.TupleSelect(1)) + (hv_CornerY.TupleSelect(2))) * 0.5;
            if (hv_LineCenterX == null)
                hv_LineCenterX = new HTuple();
            hv_LineCenterX[1] = ((hv_CornerX.TupleSelect(1)) + (hv_CornerX.TupleSelect(2))) * 0.5;

            //矩形第三条边中心坐标
            if (hv_LineCenterY == null)
                hv_LineCenterY = new HTuple();
            hv_LineCenterY[2] = ((hv_CornerY.TupleSelect(3)) + (hv_CornerY.TupleSelect(2))) * 0.5;
            if (hv_LineCenterX == null)
                hv_LineCenterX = new HTuple();
            hv_LineCenterX[2] = ((hv_CornerX.TupleSelect(3)) + (hv_CornerX.TupleSelect(2))) * 0.5;

            //矩形第四边中心坐标
            if (hv_LineCenterY == null)
                hv_LineCenterY = new HTuple();
            hv_LineCenterY[3] = ((hv_CornerY.TupleSelect(3)) + (hv_CornerY.TupleSelect(0))) * 0.5;
            if (hv_LineCenterX == null)
                hv_LineCenterX = new HTuple();
            hv_LineCenterX[3] = ((hv_CornerX.TupleSelect(3)) + (hv_CornerX.TupleSelect(0))) * 0.5;

            //返回

            return;
        }



        /// <summary>
        /// 绘制箭头
        /// </summary>
        /// <param name="ho_Arrow">out  箭头轮廓</param>
        /// <param name="hv_Row1">起始行坐标</param>
        /// <param name="hv_Column1">起始列坐标</param>
        /// <param name="hv_Row2">结束行坐标</param>
        /// <param name="hv_Column2">结束列坐标</param>
        /// <param name="hv_HeadLength">箭头（箭羽）的长度</param>
        /// <param name="hv_HeadWidth">箭头（箭羽）的宽度</param>
        public static void GenArrowContour_xld(out HObject ho_Arrow, HTuple hv_Row1, HTuple hv_Column1,
            HTuple hv_Row2, HTuple hv_Column2, HTuple hv_HeadLength, HTuple hv_HeadWidth)
        {
            // Stack for temporary objects 
            HObject[] OTemp = new HObject[20];

            // Local iconic variables 

            HObject ho_TempArrow = null;

            // Local control variables 

            HTuple hv_Length = new HTuple(), hv_ZeroLengthIndices = new HTuple();
            HTuple hv_DR = new HTuple(), hv_DC = new HTuple(), hv_HalfHeadWidth = new HTuple();
            HTuple hv_RowP1 = new HTuple(), hv_ColP1 = new HTuple();
            HTuple hv_RowP2 = new HTuple(), hv_ColP2 = new HTuple();
            HTuple hv_Index = new HTuple();
            // Initialize local and output iconic variables 
            HOperatorSet.GenEmptyObj(out ho_Arrow);
            HOperatorSet.GenEmptyObj(out ho_TempArrow);

            ho_Arrow.Dispose();
            HOperatorSet.GenEmptyObj(out ho_Arrow);
            //
            //Calculate the arrow length
            hv_Length.Dispose();
            HOperatorSet.DistancePp(hv_Row1, hv_Column1, hv_Row2, hv_Column2, out hv_Length);
            //
            //Mark arrows with identical start and end point
            //(set Length to -1 to avoid division-by-zero exception)
            hv_ZeroLengthIndices.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_ZeroLengthIndices = hv_Length.TupleFind(
                    0);
            }
            if ((int)(new HTuple(hv_ZeroLengthIndices.TupleNotEqual(-1))) != 0)
            {
                if (hv_Length == null)
                    hv_Length = new HTuple();
                hv_Length[hv_ZeroLengthIndices] = -1;
            }
            //
            //Calculate auxiliary variables.
            hv_DR.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_DR = (1.0 * (hv_Row2 - hv_Row1)) / hv_Length;
            }
            hv_DC.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_DC = (1.0 * (hv_Column2 - hv_Column1)) / hv_Length;
            }
            hv_HalfHeadWidth.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_HalfHeadWidth = hv_HeadWidth / 2.0;
            }
            //
            //Calculate end points of the arrow head.
            hv_RowP1.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_RowP1 = (hv_Row1 + ((hv_Length - hv_HeadLength) * hv_DR)) + (hv_HalfHeadWidth * hv_DC);
            }
            hv_ColP1.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_ColP1 = (hv_Column1 + ((hv_Length - hv_HeadLength) * hv_DC)) - (hv_HalfHeadWidth * hv_DR);
            }
            hv_RowP2.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_RowP2 = (hv_Row1 + ((hv_Length - hv_HeadLength) * hv_DR)) - (hv_HalfHeadWidth * hv_DC);
            }
            hv_ColP2.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_ColP2 = (hv_Column1 + ((hv_Length - hv_HeadLength) * hv_DC)) + (hv_HalfHeadWidth * hv_DR);
            }
            //
            //Finally create output XLD contour for each input point pair
            for (hv_Index = 0; (int)hv_Index <= (int)((new HTuple(hv_Length.TupleLength())) - 1); hv_Index = (int)hv_Index + 1)
            {
                if ((int)(new HTuple(((hv_Length.TupleSelect(hv_Index))).TupleEqual(-1))) != 0)
                {
                    //Create_ single points for arrows with identical start and end point
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        ho_TempArrow.Dispose();
                        HOperatorSet.GenContourPolygonXld(out ho_TempArrow, hv_Row1.TupleSelect(hv_Index),
                            hv_Column1.TupleSelect(hv_Index));
                    }
                }
                else
                {
                    //Create arrow contour
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        ho_TempArrow.Dispose();
                        HOperatorSet.GenContourPolygonXld(out ho_TempArrow, ((((((((((hv_Row1.TupleSelect(
                            hv_Index))).TupleConcat(hv_Row2.TupleSelect(hv_Index)))).TupleConcat(
                            hv_RowP1.TupleSelect(hv_Index)))).TupleConcat(hv_Row2.TupleSelect(hv_Index)))).TupleConcat(
                            hv_RowP2.TupleSelect(hv_Index)))).TupleConcat(hv_Row2.TupleSelect(hv_Index)),
                            ((((((((((hv_Column1.TupleSelect(hv_Index))).TupleConcat(hv_Column2.TupleSelect(
                            hv_Index)))).TupleConcat(hv_ColP1.TupleSelect(hv_Index)))).TupleConcat(
                            hv_Column2.TupleSelect(hv_Index)))).TupleConcat(hv_ColP2.TupleSelect(
                            hv_Index)))).TupleConcat(hv_Column2.TupleSelect(hv_Index)));
                    }
                }
                {
                    HObject ExpTmpOutVar_0;
                    HOperatorSet.ConcatObj(ho_Arrow, ho_TempArrow, out ExpTmpOutVar_0);
                    ho_Arrow.Dispose();
                    ho_Arrow = ExpTmpOutVar_0;
                }
            }
            ho_TempArrow.Dispose();

            hv_Length.Dispose();
            hv_ZeroLengthIndices.Dispose();
            hv_DR.Dispose();
            hv_DC.Dispose();
            hv_HalfHeadWidth.Dispose();
            hv_RowP1.Dispose();
            hv_ColP1.Dispose();
            hv_RowP2.Dispose();
            hv_ColP2.Dispose();
            hv_Index.Dispose();

            return;
        }



        /// <summary>
        /// 边缘检测工具，类似于Halcon中的rake工具
        /// 它沿着指定的直线方向，在多个位置放置测量矩形，检测边缘并返回边缘点坐标
        /// </summary>
        /// <param name="ho_Image">输入参数 待检测的输入图像</param>
        /// <param name="ho_Regions">输出参数 显示区域对象，包含所有测量矩形和箭头的XLD轮廓</param>
        /// <param name="rakeCaliperInfo">rake卡尺工具参数</param>
        /// <param name="hv_ResultRow">输出参数 检测到的边缘点行坐标数组</param>
        /// <param name="hv_ResultColumn">输出参数 检测到的边缘点列坐标数组</param>
        public static void rake(HObject ho_Image, out HObject ho_Regions, RakeCaliperInfo rakeCaliperInfo, out HTuple hv_ResultRow, out HTuple hv_ResultColumn)
        {

            // Stack for temporary objects 
            HObject[] OTemp = new HObject[20];

            // Local iconic variables 

            HObject ho_RegionLines, ho_Rectangle = null;
            HObject ho_Arrow1 = null;

            // Local control variables 
            HObject image = new HObject();
            HTuple hv_Width = new HTuple(), hv_Height = new HTuple();
            HTuple hv_ATan = new HTuple(), hv_i = new HTuple(), hv_RowC = new HTuple();
            HTuple hv_ColC = new HTuple(), hv_Distance = new HTuple();
            HTuple hv_RowL2 = new HTuple(), hv_RowL1 = new HTuple();
            HTuple hv_ColL2 = new HTuple(), hv_ColL1 = new HTuple();
            HTuple hv_MsrHandle_Measure = new HTuple(), hv_RowEdge = new HTuple();
            HTuple hv_ColEdge = new HTuple(), hv_Amplitude = new HTuple();
            HTuple hv_tRow = new HTuple(), hv_tCol = new HTuple();
            HTuple hv_t = new HTuple(), hv_Number = new HTuple(), hv_j = new HTuple();
            HTuple hv_DetectWidth = new HTuple(), hv_Select = new HTuple();
            HTuple hv_Transition = new HTuple(), hv_RowArray = new HTuple();
            HTuple hv_ColumnArray = new HTuple(), hv_CurrentAmplitude = new HTuple();
            HTuple hv_AbsAmplitude = new HTuple();
            // Initialize local and output iconic variables 
            HOperatorSet.GenEmptyObj(out ho_Regions);
            HOperatorSet.GenEmptyObj(out ho_RegionLines);
            HOperatorSet.GenEmptyObj(out ho_Rectangle);
            HOperatorSet.GenEmptyObj(out ho_Arrow1);
            hv_ResultRow = new HTuple();
            hv_ResultColumn = new HTuple();
            HObject hv_emphaImage = new HObject();

            //声明局部变量
            hv_Width.Dispose();
            hv_Width = 0;
            hv_Height.Dispose();
            hv_Height = 0;
            hv_ATan.Dispose();
            hv_ATan = 0;
            hv_i.Dispose();
            hv_i = 0;
            hv_RowC.Dispose();
            hv_RowC = 0;
            hv_ColC.Dispose();
            hv_ColC = 0;
            hv_Distance.Dispose();
            hv_Distance = 0;
            hv_RowL2.Dispose();
            hv_RowL2 = 0;
            hv_RowL1.Dispose();
            hv_RowL1 = 0;
            hv_ColL2.Dispose();
            hv_ColL2 = 0;
            hv_ColL1.Dispose();
            hv_ColL1 = 0;
            hv_MsrHandle_Measure.Dispose();
            hv_MsrHandle_Measure = 0;
            hv_RowEdge.Dispose();
            hv_RowEdge = new HTuple();
            hv_ColEdge.Dispose();
            hv_ColEdge = new HTuple();
            hv_Amplitude.Dispose();
            hv_Amplitude = new HTuple();
            hv_tRow.Dispose();
            hv_tRow = 0;
            hv_tCol.Dispose();
            hv_tCol = 0;
            hv_t.Dispose();
            hv_t = 0;
            hv_Number.Dispose();
            hv_Number = 0;
            hv_j.Dispose();
            hv_j = 0;
            hv_Select.Dispose();
            hv_Transition.Dispose();

            HOperatorSet.CopyImage(ho_Image, out image);

            //获取图像尺寸
            hv_Width.Dispose(); hv_Height.Dispose();
            HOperatorSet.GetImageSize(image, out hv_Width, out hv_Height);
            HOperatorSet.Emphasize(image, out hv_emphaImage, 15, 15, 2.0);
            image.Dispose();
            HOperatorSet.ScaleImage(hv_emphaImage, out image, 1.3, -20);

            //产生一个空显示对象，用于显示
            ho_Regions.Dispose();
            HOperatorSet.GenEmptyObj(out ho_Regions);

            //初始化边缘坐标数组
            hv_ResultRow.Dispose();
            hv_ResultRow = new HTuple();
            hv_ResultColumn.Dispose();
            hv_ResultColumn = new HTuple();

            //产生直线XLD
            hv_RowArray.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_RowArray = new HTuple();
                hv_RowArray = hv_RowArray.TupleConcat(rakeCaliperInfo.Row1, rakeCaliperInfo.Row2);
            }
            hv_ColumnArray.Dispose();
            using (HDevDisposeHelper dh = new HDevDisposeHelper())
            {
                hv_ColumnArray = new HTuple();
                hv_ColumnArray = hv_ColumnArray.TupleConcat(rakeCaliperInfo.Column1, rakeCaliperInfo.Column2);
            }
            ho_RegionLines.Dispose();
            HOperatorSet.GenContourPolygonXld(out ho_RegionLines, hv_RowArray, hv_ColumnArray);

            //存储到显示对象
            {
                HObject ExpTmpOutVar_0;
                HOperatorSet.ConcatObj(ho_Regions, ho_RegionLines, out ExpTmpOutVar_0);
                ho_Regions.Dispose();
                ho_Regions = ExpTmpOutVar_0;
            }

            //角度赋值
            hv_ATan.Dispose();
            hv_ATan = rakeCaliperInfo.Phi + Math.PI / 2.0;

            //根据检测直线按顺序产生测量区域矩形，并存储到显示对象
            HTuple end_val70 = rakeCaliperInfo.Elements;
            HTuple step_val70 = 1;
            for (hv_i = 1; hv_i.Continue(end_val70, step_val70); hv_i = hv_i.TupleAdd(step_val70))
            {
                //如果只有一个测量矩形，作为卡尺工具，宽度为检测直线的长度
                if (rakeCaliperInfo.Elements == 1)
                {
                    hv_RowC.Dispose();
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        hv_RowC = (rakeCaliperInfo.Row1 + rakeCaliperInfo.Row2) * 0.5;
                    }
                    hv_ColC.Dispose();
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        hv_ColC = (rakeCaliperInfo.Column1 + rakeCaliperInfo.Column2) * 0.5;
                    }

                    // 转换为 double 进行判断
                    double rowC = hv_RowC.D;  // .D 获取 double 值
                    double colC = hv_ColC.D;
                    double width = hv_Width.D;
                    double height = hv_Height.D;

                    //判断是否超出图像，超出不检测边缘
                    if (rowC < 0 || rowC > height - 1 || colC < 0 || colC > width - 1)
                    {
                        continue;  // 超出边界，跳过
                    }


                    hv_Distance.Dispose();
                    HOperatorSet.DistancePp(rakeCaliperInfo.Row1, rakeCaliperInfo.Column1, rakeCaliperInfo.Row2, rakeCaliperInfo.Column2, out hv_Distance);
                    hv_DetectWidth.Dispose();
                    hv_DetectWidth = new HTuple(hv_Distance);
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        ho_Rectangle.Dispose();
                        HOperatorSet.GenRectangle2ContourXld(out ho_Rectangle, hv_RowC, hv_ColC,
                            hv_ATan, rakeCaliperInfo.DetectHeight / 2, hv_Distance / 2);
                    }
                }
                else
                {
                    //如果有多个测量矩形，产生该测量矩形XLD
                    hv_RowC.Dispose();
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        //绘制测量矩形中心点行坐标 = 起点行坐标 + (终点行坐标 - 起点行坐标) * (i - 1) / (测量矩形个数 - 1)
                        hv_RowC = rakeCaliperInfo.Row1 + (((rakeCaliperInfo.Row2 - rakeCaliperInfo.Row1) * (hv_i - 1)) / (rakeCaliperInfo.Elements - 1));
                    }
                    hv_ColC.Dispose();
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        //绘制测量矩形中心点列坐标 = 起点列坐标 + (终点列坐标 - 起点列坐标) * (i - 1) / (测量矩形个数 - 1)
                        hv_ColC = rakeCaliperInfo.Column1 + (((rakeCaliperInfo.Column2 - rakeCaliperInfo.Column1) * (hv_i - 1)) / (rakeCaliperInfo.Elements - 1));
                    }

                    // 转换为 double 进行判断
                    double rowC = hv_RowC.D;  // .D 获取 double 值
                    double colC = hv_ColC.D;
                    double width = hv_Width.D;
                    double height = hv_Height.D;

                    //判断是否超出图像，超出不检测边缘
                    if (rowC < 0 || rowC > height - 1 || colC < 0 || colC > width - 1)
                    {
                        continue;  // 超出边界，跳过
                    }

                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        ho_Rectangle.Dispose();
                        HOperatorSet.GenRectangle2ContourXld(out ho_Rectangle, hv_RowC, hv_ColC,
                            hv_ATan, rakeCaliperInfo.DetectWidth, rakeCaliperInfo.DetectHeight);
                    }
                }

                //把测量矩形XLD存储到显示对象
                {
                    HObject ExpTmpOutVar_0;
                    HOperatorSet.ConcatObj(ho_Regions, ho_Rectangle, out ExpTmpOutVar_0);
                    ho_Regions.Dispose();
                    ho_Regions = ExpTmpOutVar_0;
                }

                if ((int)(new HTuple(hv_i.TupleEqual(1))) != 0)
                {
                    //在第一个测量矩形绘制一个箭头XLD，用于指示边缘检测方向
                    hv_RowL2.Dispose();
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        hv_RowL2 = hv_RowC + ((rakeCaliperInfo.DetectWidth / 2) * (((-hv_ATan)).TupleSin()
                            ));
                    }
                    hv_RowL1.Dispose();
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        hv_RowL1 = hv_RowC - ((rakeCaliperInfo.DetectWidth / 2) * (((-hv_ATan)).TupleSin()
                            ));
                    }
                    hv_ColL2.Dispose();
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        hv_ColL2 = hv_ColC + ((rakeCaliperInfo.DetectWidth / 2) * (((-hv_ATan)).TupleCos()
                            ));
                    }
                    hv_ColL1.Dispose();
                    using (HDevDisposeHelper dh = new HDevDisposeHelper())
                    {
                        hv_ColL1 = hv_ColC - ((rakeCaliperInfo.DetectWidth / 2) * (((-hv_ATan)).TupleCos()
                            ));
                    }
                    ho_Arrow1.Dispose();
                    GenArrowContour_xld(out ho_Arrow1, hv_RowL1, hv_ColL1, hv_RowL2, hv_ColL2,
                        1, 5);

                    //把XLD存储到显示对象
                    {
                        HObject ExpTmpOutVar_0;
                        HOperatorSet.ConcatObj(ho_Regions, ho_Arrow1, out ExpTmpOutVar_0);
                        ho_Regions.Dispose();
                        ho_Regions = ExpTmpOutVar_0;
                    }
                }

                HOperatorSet.GenRectangle2(out HObject rectangle, hv_RowC, hv_ColC, hv_ATan, rakeCaliperInfo.DetectWidth,
                        rakeCaliperInfo.DetectHeight);

                //产生测量对象句柄
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    hv_MsrHandle_Measure.Dispose();
                    HOperatorSet.GenMeasureRectangle2(hv_RowC, hv_ColC, hv_ATan, rakeCaliperInfo.DetectWidth,
                        rakeCaliperInfo.DetectHeight, hv_Width, hv_Height, "nearest_neighbor",
                        out hv_MsrHandle_Measure);
                }


                hv_Transition = rakeCaliperInfo.GetTransitionString();
                hv_Select = rakeCaliperInfo.GetSelectString();


                //检测边缘
                //ho_Image ：输入图像，要进行边缘检测的图像
                //MsrHandle_Measure ：测量句柄，由 gen_measure_rectangle2 或 gen_measure_arc 等算子创建的测量区域
                //Sigma ：高斯滤波的标准差，用于图像平滑 值越大，平滑效果越强，噪声抑制越好，但边缘定位精度降低
                //Threshold ：边缘检测阈值
                //Transition ：边缘过渡类型  'negative' ：从亮到暗的边缘
                //Select ：边缘选择策略  'first' ：选择第一个检测到的边缘
                //RowEdge ：检测到的边缘点的行坐标（Y坐标）
                //ColEdge ：检测到的边缘点的列坐标（X坐标）
                //Amplitude ：边缘的幅值（梯度强度） 边缘幅值实际上是 图像梯度的大小 ，它反映了图像在某个位置上灰度值变化的剧烈程度。
                //Distance ：边缘点到测量线起点的距离
                hv_RowEdge.Dispose(); hv_ColEdge.Dispose(); hv_Amplitude.Dispose(); hv_Distance.Dispose();
                HOperatorSet.MeasurePos(ho_Image, hv_MsrHandle_Measure, rakeCaliperInfo.Sigma, rakeCaliperInfo.Threshold,
                    hv_Transition, hv_Select, out hv_RowEdge, out hv_ColEdge,
                    out hv_Amplitude, out hv_Distance);

                HObject cross1 = new HObject();
                HOperatorSet.GenCrossContourXld(out cross1, hv_RowEdge, hv_ColEdge, 3, 3.14);


                //清除测量对象句柄
                HOperatorSet.CloseMeasure(hv_MsrHandle_Measure);

                //临时变量初始化
                //tRow，tCol保存找到指定边缘的坐标
                hv_tRow.Dispose();
                hv_tRow = 0;
                hv_tCol.Dispose();
                hv_tCol = 0;
                //t保存边缘的幅度绝对值
                hv_t.Dispose();
                hv_t = 0;

                //找到的边缘必须至少为1个
                hv_Number.Dispose();
                HOperatorSet.TupleLength(hv_RowEdge, out hv_Number);
                if ((int)(new HTuple(hv_Number.TupleLess(1))) != 0)
                {
                    continue;
                }

                //有多个边缘时，选择幅度绝对值最大的边缘
                HTuple end_val163 = hv_Number - 1;
                HTuple step_val163 = 1;
                for (hv_j = 0; hv_j.Continue(end_val163, step_val163); hv_j = hv_j.TupleAdd(step_val163))
                {
                    hv_CurrentAmplitude.Dispose();
                    HOperatorSet.TupleSelect(hv_Amplitude, hv_j, out hv_CurrentAmplitude);
                    hv_AbsAmplitude.Dispose();
                    HOperatorSet.TupleAbs(hv_CurrentAmplitude, out hv_AbsAmplitude);
                    if ((int)(new HTuple(hv_AbsAmplitude.TupleGreater(hv_t))) != 0)
                    {
                        hv_tRow.Dispose();
                        HOperatorSet.TupleSelect(hv_RowEdge, hv_j, out hv_tRow);
                        hv_tCol.Dispose();
                        HOperatorSet.TupleSelect(hv_ColEdge, hv_j, out hv_tCol);
                        hv_t.Dispose();
                        hv_t = new HTuple(hv_AbsAmplitude);
                    }
                }

                //把找到的边缘保存在输出数组
                if ((int)(new HTuple(hv_t.TupleGreater(0))) != 0)
                {
                    {
                        HTuple ExpTmpOutVar_0;
                        HOperatorSet.TupleConcat(hv_ResultRow, hv_tRow, out ExpTmpOutVar_0);
                        hv_ResultRow.Dispose();
                        hv_ResultRow = ExpTmpOutVar_0;
                    }
                    {
                        HTuple ExpTmpOutVar_0;
                        HOperatorSet.TupleConcat(hv_ResultColumn, hv_tCol, out ExpTmpOutVar_0);
                        hv_ResultColumn.Dispose();
                        hv_ResultColumn = ExpTmpOutVar_0;
                    }
                }
            }

            ho_RegionLines.Dispose();
            ho_Rectangle.Dispose();
            ho_Arrow1.Dispose();

            hv_Width.Dispose();
            hv_Height.Dispose();
            hv_ATan.Dispose();
            hv_i.Dispose();
            hv_RowC.Dispose();
            hv_ColC.Dispose();
            hv_Distance.Dispose();
            hv_RowL2.Dispose();
            hv_RowL1.Dispose();
            hv_ColL2.Dispose();
            hv_ColL1.Dispose();
            hv_MsrHandle_Measure.Dispose();
            hv_RowEdge.Dispose();
            hv_ColEdge.Dispose();
            hv_Amplitude.Dispose();
            hv_tRow.Dispose();
            hv_tCol.Dispose();
            hv_t.Dispose();
            hv_Number.Dispose();
            hv_j.Dispose();
            hv_DetectWidth.Dispose();
            hv_Select.Dispose();
            hv_Transition.Dispose();
            hv_RowArray.Dispose();
            hv_ColumnArray.Dispose();
            hv_CurrentAmplitude.Dispose();
            hv_AbsAmplitude.Dispose();

            return;
        }


        #region 工具方法实现

        public static HObject GenerateCrossMarker(double row, double col, double size = 10, double angle = 0.785398)
        {
            HOperatorSet.GenCrossContourXld(out HObject cross, row, col, size, angle);
            return cross;
        }

        public static HObject GenerateCrossMarkers(double[] rows, double[] cols, double size = 6, double angle = 0.785398)
        {
            if (rows == null || cols == null || rows.Length == 0 || rows.Length != cols.Length)
            {
                HOperatorSet.GenEmptyObj(out HObject empty);
                return empty;
            }

            HOperatorSet.GenCrossContourXld(out HObject crosses,
                new HTuple(rows), new HTuple(cols), size, angle);
            return crosses;
        }

        #endregion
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
            double res = 0;

            if (angle < 0)
            {
                angle = angle * -1;
                if (angle > 0 && angle < 90)
                {
                    res = 90 - angle;
                }
                else if (angle > 90 && angle < 180)
                {
                    res = (angle - 90) * -1;
                }
                res = res * -1;
            }
            else
            {
                if (angle > 0 && angle < 90)
                {
                    res = 90 - angle;
                }
                else if (angle > 90 && angle < 180)
                {
                    res = (angle - 90) * -1;
                }

            }
            // 将负角度转换为 0 到 2π 范围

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
