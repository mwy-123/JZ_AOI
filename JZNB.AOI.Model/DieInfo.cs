using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.RecipeModel.Crack;
using NetTaste;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.SqlTypes;
using JZNB.AOI.Model.Recipe;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model
{
    public class UnitInfo : ObservableObject
    {
        private int _id;
        /// <summary>
        ///  Unit ID
        /// </summary>
        public int Id
        {
            get { return _id; }
            set { SetProperty(ref _id, value); }
        }

        private int _row;
        /// <summary>
        ///  Unit 行号
        /// </summary>
        public int Row
        {
            get { return _row; }
            set { SetProperty(ref _row, value); }
        }

        private int _column;
        /// <summary>
        ///  Unit 列号
        /// </summary>
        public int Column
        {
            get { return _column; }
            set { SetProperty(ref _column, value); }
        }

        //是否处理完成
        public bool IsProcessed { get; set;} = false;
        /// <summary>
        ///  Unit 是否激活
        /// </summary>
        public bool IsActive { get; set;}

        /// <summary>
        ///  Unit 宽度
        /// </summary>
        public double Width { get; set; }

        /// <summary>
        ///  Unit 高度
        /// </summary>
        public double Height { get; set; }

        private Position2D _stagePosition = new Position2D();

        /// <summary>
        ///  Unit 位置
        /// </summary>
        public Position2D StagePosition
        {
            get { return _stagePosition; }
            set { SetProperty(ref _stagePosition, value); }
        }


        /// <summary>
        ///  Unit 左上方点位参数
        /// </summary>
        private MarkPosition _leftTopPosition = new MarkPosition("LeftTopPosition");
        [XmlIgnore]
        public MarkPosition LeftTopPosition
        {
            get { return _leftTopPosition; }
            set { SetProperty(ref _leftTopPosition, value); }
        }

        /// <summary>
        ///  Unit 右下方点位
        /// </summary>
        private MarkPosition _rightBottomPosition = new MarkPosition("RightBottomPosition");

        public MarkPosition RightBottomPosition
        {
            get { return _rightBottomPosition; }
            set { SetProperty(ref _rightBottomPosition, value); }

        }

        private MarkPosition _rightTopPosition = new MarkPosition("RightTopPosition");
        
        public MarkPosition RightTopPosition
        {
            get { return _rightTopPosition; }
            set { SetProperty(ref _rightTopPosition, value); }
        }

        private MarkPosition _leftBottomPosition = new MarkPosition("LeftBottomPosition");
        public MarkPosition LeftBottomPosition
        {
            get { return _leftBottomPosition; }
            set { SetProperty(ref _leftBottomPosition, value); }
        }

        private List<DieInfo> _dieInfos;
        [XmlIgnore]
        public List<DieInfo> DieInfos
        {
            get { return _dieInfos; }
            set { SetProperty(ref _dieInfos, value); }
        }
        public override string ToString()
        {
            return $"{Row}-{Column}";
        }

        // 使用序列化实现深拷贝的替代方法（如果需要）
        public UnitInfo DeepCopyBySerialization()
        {
            if (this == null) return null;
            try
            {         // 使用 JSON 序列化进行深拷贝（需要引用 Newtonsoft.Json 或 System.Text.Json）
                string xmlStr = "";
                using (var stringWriter = new StringWriter())
                {
                    var serializer = new XmlSerializer(typeof(UnitInfo));
                    var namespaces = new XmlSerializerNamespaces();
                    namespaces.Add("", "");

                    serializer.Serialize(stringWriter, this, namespaces);
                    xmlStr = stringWriter.ToString();
                }
                if(xmlStr !="")
                {
                    using (var stringReader = new StringReader(xmlStr))
                    {
                        var serializer = new XmlSerializer(typeof(UnitInfo));
                        return (UnitInfo)serializer.Deserialize(stringReader);
                    }
                }
                else
                {
                    return null;
                }
/*                var json = Newtonsoft.Json.JsonConvert.SerializeObject(this);
                return Newtonsoft.Json.JsonConvert.DeserializeObject<UnitInfo>(json);*/

            }
            catch(Exception e)
            {
                return null;
            }
   
        }

    }
    public class DieInfo : ObservableObject
    {
        private int _index;
        /// <summary>
        ///  Die序号
        /// </summary>
        public int Index
        {
            get { return _index; }
            set { SetProperty(ref _index, value); }
        }

        //是否处理完成
        public bool IsProcessedDieShift { get; set; } = false;

        private DieShiftValue dieShiftValue = new DieShiftValue();
        public DieShiftValue DieShiftBaseValue
        {
            get { return dieShiftValue; }
            set { SetProperty(ref dieShiftValue, value); }
        }
        private DieShiftValue dieShiftOffsetValue = new DieShiftValue();
        public DieShiftValue DieShiftOffsetValue
        {
            get { return dieShiftOffsetValue; }
            set { SetProperty(ref dieShiftOffsetValue, value); }
        }
        private Position2D _diePosition;



        /// <summary>
        ///  Die 机械坐标
        /// </summary>
        public Position2D DiePosition
        {
            get { return _diePosition; }
            set { SetProperty(ref _diePosition, value); }
        }
        
        private MarkPosition _leftTopPosition =new MarkPosition("LeftTopPosition");
        /// <summary>
        ///  Die 左上方点位数据
        /// </summary>
        public MarkPosition LeftTopPosition
        {
            get { return _leftTopPosition; }
            set { SetProperty(ref _leftTopPosition, value); }
        }

        private MarkPosition _rightBottomPosition= new MarkPosition("RightBottomPosition");
        /// <summary>
        ///  Die 右下方点位数据
        /// </summary>
        public MarkPosition RightBottomPosition
        {
            get { return _rightBottomPosition; }
            set { SetProperty(ref _rightBottomPosition, value); }

        }

        private MarkPosition _rightTopPosition= new MarkPosition("RightTopPosition");
        /// <summary>
        ///  Die 右上方点位数据
        /// </summary>
        public MarkPosition RightTopPosition
        {
            get { return _rightTopPosition; }
            set { SetProperty(ref _rightTopPosition, value); }
        }

        private MarkPosition _leftBottomPosition = new MarkPosition("LeftBottomPosition");

        /// <summary>
        ///  Die 左下方点位数据
        /// </summary>
        public MarkPosition LeftBottomPosition
        {
            get { return _leftBottomPosition; }
            set { SetProperty(ref _leftBottomPosition, value); }
        }

        //DieShift 参数

        private DieShiftArgs _dieShiftArgs = new DieShiftArgs();
        public DieShiftArgs DieShiftArgs
        {
            get { return _dieShiftArgs; }
            set { SetProperty(ref _dieShiftArgs, value); }
        }

        private MarkPosition referenceMark1 = new MarkPosition("ReferenceMark1");
        public MarkPosition ReferenceMark1
        {
            get { return referenceMark1; }
            set { SetProperty(ref referenceMark1, value); }
        }
        private MarkPosition referenceMark2 = new MarkPosition("ReferenceMark2");
        public MarkPosition ReferenceMark2
        {
            get { return referenceMark2; }
            set { SetProperty(ref referenceMark2, value); }
        }


        private DieCrackData crackSelectDieData = new();
        /// <summary>
        /// Crack Die需要的数据
        /// 计算Die宽高  包括Die中心相对s于Unit中心位置距离
        /// </summary>
        public DieCrackData CrackSelectDieData
        {
            get { return crackSelectDieData; }
            set { SetProperty(ref crackSelectDieData, value); }
        }


        private bool _isGood;
        /// <summary>
        ///  Die 是否正常
        /// </summary>
        public bool IsGood
        {
            get { return _isGood; }
            set { SetProperty(ref _isGood, value); }
        }

        // Die 偏移量
        private Position2D _dieShift;
        /// <summary>
        ///  Die 偏移量
        /// </summary>
        public Position2D DieShift
        {
            get { return _dieShift; }
            set { SetProperty(ref _dieShift, value); }
        }

        // soh 厚度
        private double _soh;
        /// <summary>
        ///  Die soh 厚度
        /// </summary>
        public double SOH
        {
            get { return _soh; }
            set { SetProperty(ref _soh, value); }
        }

        private UnitInfo _unitInfo;
        //所属Unit
        public UnitInfo UnitInfo
        {
            get { return _unitInfo; }
            set { SetProperty(ref _unitInfo, value); }
        }
        //待数据结构确定
        private int _crack;
        public int Crack
        {
            get { return _crack; }
            set { SetProperty(ref _crack, value); }
        }
        public override string ToString()
        {
            return Index.ToString();
        }
        // 使用序列化实现深拷贝的替代方法
        public DieInfo DeepCopyBySerialization()
        {
            if (this == null) return null;
            try
            {         // 使用 JSON 序列化进行深拷贝（需要引用 Newtonsoft.Json 或 System.Text.Json）
                string xmlStr = "";
                using (var stringWriter = new StringWriter())
                {
                    var serializer = new XmlSerializer(typeof(DieInfo));
                    var namespaces = new XmlSerializerNamespaces();
                    namespaces.Add("", "");

                    serializer.Serialize(stringWriter, this, namespaces);
                    xmlStr = stringWriter.ToString();
                }
                if (xmlStr != "")
                {
                    using (var stringReader = new StringReader(xmlStr))
                    {
                        var serializer = new XmlSerializer(typeof(DieInfo));
                        return (DieInfo)serializer.Deserialize(stringReader);
                    }
                }
                else
                {
                    return null;
                }
                /*                var json = Newtonsoft.Json.JsonConvert.SerializeObject(this);
                                return Newtonsoft.Json.JsonConvert.DeserializeObject<UnitInfo>(json);*/

            }
            catch (Exception e)
            {
                return null;
            }

        }
    }

    public class DieShiftValue : Position2D
    {
        private double r;
        public double R
        {
            get { return r; }
            set 
            {
                SetProperty(ref r, value);
            }
        }

        private double distance;
        public double Distance
        {
            get { return distance; }
            set 
            {
                SetProperty(ref distance, value);
            }
        }
    }

    public class DieGapValue : ObservableObject
    {
        private List<double> _gapX;
        public List<double> GapX
        {
            get { return _gapX; }
            set { SetProperty(ref _gapX, value); }
        } 
        private List<double> _gapY;
        public List<double> GapY
        {
            get { return _gapY; }
            set { SetProperty(ref _gapY, value); }
        }
    }
}
