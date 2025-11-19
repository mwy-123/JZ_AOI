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
    public partial class ControlJob:ObservableObject
    {

        private Guid _CJGuid;

        [SugarColumn(IsPrimaryKey = true)]
        public Guid CJGuid
        {
            get { return _CJGuid; }
            set { SetProperty(ref _CJGuid, value);OnPropertyChanged(); }
        }


        private string _CJName="";

        [SugarColumn(IsNullable =false)]
        public string CJName
        {
            get { return _CJName; }
            set { SetProperty(ref _CJName, value);OnPropertyChanged(); }
        }


        private DateTime _StartTime;

        public DateTime StartTime
        {
            get { return _StartTime; }
            set { SetProperty(ref _StartTime, value);OnPropertyChanged(); }
        }



        private DateTime _EndTime;

        public DateTime EndTime
        {
            get { return _EndTime; }
            set { SetProperty(ref _EndTime, value); OnPropertyChanged(); }
        }

        private bool _AutoStart ;

        public bool AutoStart
        {
            get { return _AutoStart; }
            set { SetProperty(ref _AutoStart, value);OnPropertyChanged(); }
        }

        private string _State = eCommonState.Wait.ToString();//eControlJobState

        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string State
        {
            get { return _State; }
            set { SetProperty(ref _State, value);OnPropertyChanged(); }
        }

        private string _Creator="";

        [SugarColumn(IsNullable = false, DefaultValue = "")]
        public string Creator
        {
            get { return _Creator; }
            set { SetProperty(ref _Creator, value);OnPropertyChanged(); }
        }

        [SugarColumn(IsIgnore = true)]
        [Navigate(NavigateType.OneToMany, nameof(ProcessJob.PJGuid))]
        public List<ProcessJob>? PJList { get; set; }

    }
}
