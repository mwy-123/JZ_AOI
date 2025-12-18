using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model
{
    public class UnitInfo : ObservableObject
    {
        private int _id;
        public int Id
        {
            get { return _id; }
            set { SetProperty(ref _id, value); }
        }

        private int _row;
        public int Row
        {
            get { return _row; }
            set { SetProperty(ref _row, value); }
        }

        private int _column;
        public int Column
        {
            get { return _column; }
            set { SetProperty(ref _column, value); }
        }

        public bool IsActive { get; set;}

        public double Width { get; set; }
        public double Height { get; set; }

        private Position2D _stagePosition;
        public Position2D StagePosition
        {
            get { return _stagePosition; }
            set { SetProperty(ref _stagePosition, value); }
        }

        private MarkPosition _leftTopPosition;

        [TemplateName("LeftTopPosition")]
        public MarkPosition LeftTopPosition
        {
            get { return _leftTopPosition; }
            set { SetProperty(ref _leftTopPosition, value); }
        }

        private MarkPosition _rightBottomPosition;

        [TemplateName("RightBottomPosition")]
        public MarkPosition RightBottomPosition
        {
            get { return _rightBottomPosition; }
            set { SetProperty(ref _rightBottomPosition, value); }

        }

        private MarkPosition _rightTopPosition;

        [TemplateName("RightTopPosition")]
        public MarkPosition RightTopPosition
        {
            get { return _rightTopPosition; }
            set { SetProperty(ref _rightTopPosition, value); }
        }

        private MarkPosition _leftBottomPosition;
        [TemplateName("LeftBottomPosition")]
        public MarkPosition LeftBottomPosition
        {
            get { return _leftBottomPosition; }
            set { SetProperty(ref _leftBottomPosition, value); }
        }


        private List<DieInfo> _dieInfos;
        public List<DieInfo> DieInfos
        {
            get { return _dieInfos; }
            set { SetProperty(ref _dieInfos, value); }
        }

    }
    public class DieInfo : ObservableObject
    {
        private int _index;
        public int Index
        {
            get { return _index; }
            set { SetProperty(ref _index, value); }
        }

        private int _row;
        public int Row
        {
            get { return _row; }
            set { SetProperty(ref _row, value); }
        }

        private int _column;
        public int Column
        {
            get { return _column; }
            set { SetProperty(ref _column, value); }
        }

        private Position2D _diePosition;
        public Position2D DiePosition
        {
            get { return _diePosition; }
            set { SetProperty(ref _diePosition, value); }
        }

        private MarkPosition _leftTopPosition;

        [TemplateName ("LeftTopPosition")]
        public MarkPosition LeftTopPosition
        {
            get { return _leftTopPosition; }
            set { SetProperty(ref _leftTopPosition, value); }
        }

        private MarkPosition _rightBottomPosition;

        [TemplateName("RightBottomPosition")]
        public MarkPosition RightBottomPosition
        {
            get { return _rightBottomPosition; }
            set { SetProperty(ref _rightBottomPosition, value); }

        }
        private MarkPosition _rightTopPosition;

        [TemplateName("RightTopPosition")]
        public MarkPosition RightTopPosition
        {
            get { return _rightTopPosition; }
            set { SetProperty(ref _rightTopPosition, value); }
        }

        private MarkPosition _leftBottomPosition;
        [TemplateName("LeftBottomPosition")]
        public MarkPosition LeftBottomPosition
        {
            get { return _leftBottomPosition; }
            set { SetProperty(ref _leftBottomPosition, value); }
        }

        private bool _isGood;
        public bool IsGood
        {
            get { return _isGood; }
            set { SetProperty(ref _isGood, value); }
        }

        // Die 偏移量
        private Position2D _dieShift;
        public Position2D DieShift
        {
            get { return _dieShift; }
            set { SetProperty(ref _dieShift, value); }
        }

        // soh 厚度
        private double _soh;
        public double SOH
        {
            get { return _soh; }
            set { SetProperty(ref _soh, value); }
        }

        private UnitInfo _unitInfo;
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
    }
}
