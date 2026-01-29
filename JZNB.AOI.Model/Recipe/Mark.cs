using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    public class Mark: ObservableObject
    {
        private int _index;
        public int Index
        {
            get => _index;
            set
            {
                SetProperty(ref _index, value);
            }

        }
        private string _name;
        public string Name
        {
            get => _name;
            set
            {
                SetProperty(ref _name, value);
            }
        }

        /// <summary>
        /// 标记点位相机键值
        /// </summary>
        public string CameraKey { get; set; }

        /// <summary>
        /// 镜头Key值
        /// </summary>
        public string LensKey { get; set; }

        public LightArg LightArg { get; set; } = new LightArg();
        public VisionArg VisionArg { get; set; } = new VisionArg();
        public ShapeModelFindArg FindShapeModelArg { get; set; } = new ShapeModelFindArg();
        public NCCModelFindArg FindNCCModelArg { get; set; } = new NCCModelFindArg();
        public CaliperNumber CaliperNumber { get; set; }
        public List<CaliperSave> CaliperSaves { get; set; } = new List<CaliperSave>();
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
