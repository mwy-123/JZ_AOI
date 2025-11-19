using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel
{
    public class ProcessJob: ObservableObject
    {

        private Guid _PJGuid;

        [SugarColumn(IsPrimaryKey = true)]
        public Guid PJGuid
        {
            get { return _PJGuid; }
            set { SetProperty(ref _PJGuid, value); OnPropertyChanged(); }
        }

        private Guid _CJGuid;

        [SugarColumn(IsPrimaryKey = true)]
        public Guid CJGuid
        {
            get { return _CJGuid; }
            set { SetProperty(ref _PJGuid, value); OnPropertyChanged(); }
        }


        private string _PJName;

        [SugarColumn(IsNullable = false)]
        public string PJName
        {
            get { return _PJName; }
            set { SetProperty(ref _PJName, value); OnPropertyChanged(); }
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

        private string _RecipeName = "";

        [SugarColumn(IsNullable = false)]
        public string RecipeName
        {
            get { return _RecipeName; }
            set { SetProperty(ref _RecipeName, value); OnPropertyChanged(); }
        }
       

        private string _State = ePJState.QUEUED.ToString();

        [SugarColumn(IsNullable = false,DefaultValue ="")]
        public string State
        {
            get { return _State; }
            set { SetProperty(ref _State, value); OnPropertyChanged(); }
        }

        private string _Creator = "";

        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string Creator
        {
            get { return _Creator; }
            set { SetProperty(ref _Creator, value); OnPropertyChanged(); }
        }

        private string _MaterialOrder = eProcessOrderMgmt.ARRIVAL.ToString();

        public string MaterialOrder
        {
            get { return _MaterialOrder; }
            set { SetProperty(ref _MaterialOrder, value); OnPropertyChanged(); }
        }

        [SugarColumn(IsIgnore = true)]
        public LotInfo? Lot { get; set; }

    }
}
