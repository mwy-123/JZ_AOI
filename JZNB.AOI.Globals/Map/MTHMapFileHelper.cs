using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Map;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Xml.Serialization;

namespace JZNB.AOI.Globals.Map
{
    public class MTHMapFileHelper : BaseMapFileHelper
    {
        public new string ModuleName { get; set; } = "MTHMapFileHelper";

        private string goodDieCode = "000";
        private string noDieCode = "___";
        private string ngDieCode = "007";

        //public new string NoDieCode { get; set; } = "___";
        //public new string UninspectedDieCode { get; set; } = "@@@";

        //public new string NGDieCode { get; set; } = "TTT";
        public override void SetBinCodes()
        {
            base.SetBinCodes();

            BinCodes.SetBinCode(eBinCodeDie.GoodDie, new BinCode()
            {               
                Code = goodDieCode,
                DieType = BinCodes.GoodDie.DieType,
                ColorBrush = BinCodes.GoodDie.ColorBrush,
            });

            BinCodes.SetBinCode(eBinCodeDie.NoDie, new BinCode()
            {               
                Code = noDieCode,
                DieType = BinCodes.NoDie.DieType,
                ColorBrush = BinCodes.NoDie.ColorBrush,
            });

            BinCodes.SetBinCode(eBinCodeDie.NgDie, new BinCode()
            {               
                Code = ngDieCode,
                DieType = BinCodes.NgDie.DieType,
                ColorBrush = BinCodes.NgDie.ColorBrush,
            });

        }

        public override bool LoadMapFromFile(string filePath, out MapEntity map)
        {
            map = new MapEntity();
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
                var strList = File.ReadAllLines(filePath).ToList();
                string? strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("DEVICE") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    map.Device = strMatchLine.Split(':')[1];
                }
                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("LOT") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    map.Lot = strMatchLine.Split(':')[1];
                }
                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("WAFER") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    map.WaferID = strMatchLine.Split(':')[1];
                }
                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("FNLOC") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont) && Enum.TryParse(strcont, out NotchDirection temp))
                    {
                        map.Notch = temp;
                    }
                }
                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("ROWCT") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont))
                        map.RowCount = int.Parse(strcont);
                }
                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("COLCT") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont))
                        map.ColCount = int.Parse(strcont);
                }
                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("BCEQU") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    map.BCEQU = strMatchLine.Split(':')[1];
                }
                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("REFPX") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont))
                        map.REFPX = int.Parse(strcont);
                }
                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("REFPY") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont))
                        map.REFPY = int.Parse(strcont);
                }

                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("DUTMS") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont))
                        map.DUTMS = strcont;
                }

                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("XDIES") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont))
                        map.DieWidth = Math.Round(double.Parse(strcont), 5);
                }
                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("YDIES") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont))
                        map.DieHeight = double.Parse(strcont);
                }

                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("InnerDiameter") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont))
                        map.InnerDiameter = double.Parse(strcont);
                }
                //默认值
                double tempWidth = map.ColCount * map.DieWidth;
                double tempHeight = map.RowCount * map.DieHeight;
                map.WaferDiameter = tempWidth > tempHeight ? tempWidth : tempHeight;

                strMatchLine = strList.FirstOrDefault((strtemp) => { return strtemp.Contains("WaferDiameter") && strtemp.Contains(":"); });
                if (!string.IsNullOrEmpty(strMatchLine))
                {
                    string strcont = strMatchLine.Split(':')[1];
                    if (!string.IsNullOrEmpty(strcont))
                        map.WaferDiameter = double.Parse(strcont);
                }

                var strMatchLines = strList.Where((strtemp) => { return strtemp.Contains("RowData") && strtemp.Contains(":"); }).ToArray();
                if (strMatchLines.Count() == 0)
                {
                    return false;
                }
                //int firstLine = strList.IndexOf(strMatchLine);
                string[] dieRows = new string[strMatchLines.Count()];
                strMatchLines.CopyTo(dieRows, 0);
                map.DieMaps = new List<List<MapDie>>();
                for (int i = 0; i < map.RowCount; i++)
                {
                    string[] bins = dieRows.ElementAt(i).Split(':')[1].Split(new char[] { }, StringSplitOptions.RemoveEmptyEntries);
                    List<MapDie> oneRowDieMaps = new List<MapDie>();
                    for (int k = 0; k < map.ColCount; k++)
                    {
                        BinCode code = BinCodes.NoDie;
                        var bin = bins[k];
                        if (bin == BinCodes.GoodDie.Code)
                        {
                            code = BinCodes.GoodDie;
                        }
                        else if (bin == BinCodes.NoDie.Code)
                        {
                            code = BinCodes.NoDie;
                        }
                        else if (bin == BinCodes.NgDie.Code)
                        {
                            code = BinCodes.NgDie;
                        }
                        //剩下的是aoi ng的或者上有ng的
                        else
                        {
                            //if (InputMapType == EnumMapType.InputAOIMap && ngDieCodes.Contains(bins[k]))
                            //{
                            //    customerMapBinCode = BinCodes.aoiNgDie;
                            //    customerMapBadBinStr = 'T';
                            //}
                            //else
                            //{
                            //    customerMapBinCode = BinCodes.badDie;
                            //    isCustomerBadBin = true;
                            //    customerMapBadBinStr = '0';
                            //}
                        }
                        if (code != BinCodes.NoDie)
                        {
                            EnableDieCount++;
                        }
                        oneRowDieMaps.Add(new MapDie
                        {
                            MapBinCode = code,
                            MapBadBinChar = MapBadBinChar,
                            JZMapBinCode = code == BinCodes.NoDie ? BinCodes.NoDie : BinCodes.GoodDie,
                            Column = (int)k + 1,
                            Row = (int)i + 1,
                        });
                    }
                    map.DieMaps.Add(oneRowDieMaps);
                }
                //RotNotchToJz();
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;

            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {ex}", ModuleName);
                return false;
            }

        }

        public override bool SaveMapToFile(string filePath, MapEntity map)
        {
            try
            {
               

                StringBuilder strList = new StringBuilder();
                strList.AppendLine($"DEVICE:{map.Device}");
                strList.AppendLine($"LOT:{map.Lot}");
                strList.AppendLine($"WAFER:{map.WaferID}");
                strList.AppendLine($"FNLOC:{(int)map.Notch}");
                strList.AppendLine($"ROWCT:{map.RowCount}");
                strList.AppendLine($"COLCT:{map.ColCount}");
                strList.AppendLine($"BCEQU:{map.BCEQU}");
                strList.AppendLine($"REFPX:{map.REFPX}");
                strList.AppendLine($"REFPY:{map.REFPY}");
                strList.AppendLine($"DUTMS:mm");
                //strList.AppendLine($"DIECT:{map.DieCount}");
                strList.AppendLine($"XDIES:{map.DieWidth}");
                strList.AppendLine($"YDIES:{map.DieHeight}");

                //strList.AppendLine($"COMMENT:{map.Comment}");
                //strList.AppendLine($"DieWidth:{map.DieWidth}");
                //strList.AppendLine($"DieHeight:{map.DieHeight}");

                //strList.AppendLine($"WaferDiameter:{map.WaferDiameter}");
                //strList.AppendLine($"InnerDiameter:{map.InnerDiameter}");

                //strList.AppendLine($"HorizontalEdgeLoss:{map.HorizontalEdgeLoss}");
                //strList.AppendLine($"VerticalEdgeLoss:{map.VerticalEdgeLoss}");
                if (map.DieMaps != null && map.DieMaps!.Count > 0)
                {
                    map.DieMaps.ForEach(m =>
                    {

                        var strs = m.Select(m => m.MapBinCode.Code).ToList();
                        var line = string.Join(" ", strs);
                        strList.AppendLine($"RowData:{line}");
                    });
                }
                using (StreamWriter sw = new StreamWriter(filePath, false, Encoding.Default))
                {
                    sw.WriteLine(strList.ToString());
                }

                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {ex}", ModuleName);
                return false;
            }
        }

    }
}
