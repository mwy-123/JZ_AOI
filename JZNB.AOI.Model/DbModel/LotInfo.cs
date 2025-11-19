using CommunityToolkit.Mvvm.ComponentModel;
using Dm.util;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel
{
    public class LotInfo : ObservableObject
    {

        private Guid _LotGuid;

        [SugarColumn(IsPrimaryKey = true)]
        public Guid LotGuid
        {
            get { return _LotGuid; }
            set { SetProperty(ref _LotGuid, value); OnPropertyChanged(); }
        }


        private Guid _PJGuid;

        [SugarColumn(IsPrimaryKey = true)]
        public Guid PJGuid
        {
            get { return _PJGuid; }
            set { SetProperty(ref _PJGuid, value); OnPropertyChanged(); }
        }

        private string _LotName = "";

        [SugarColumn(IsNullable = false)]
        public string LotName
        {
            get { return _LotName; }
            set { SetProperty(ref _LotName, value); OnPropertyChanged(); }
        }


        private DateTime _StartTime;

        public DateTime StartTime
        {
            get { return _StartTime; }
            set { SetProperty(ref _StartTime, value); OnPropertyChanged(); }
        }



        private DateTime _EndTime;

        public DateTime EndTime
        {
            get { return _EndTime; }
            set { SetProperty(ref _EndTime, value); OnPropertyChanged(); }
        }

        private string _State = eCommonState.Wait.ToString();

        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string State
        {
            get { return _State; }
            set { SetProperty(ref _State, value); OnPropertyChanged(); }
        }

        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToMany, nameof(CycleInfo.CycleGuid))]
        public List<CycleInfo>? CycleList { get; set; }

    }
}
