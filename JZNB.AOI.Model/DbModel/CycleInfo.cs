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
    public class CycleInfo : ObservableObject
    {

        private Guid _CycleGuid;

        [SugarColumn(IsPrimaryKey = true)]
        public Guid CycleGuid
        {
            get { return _CycleGuid; }
            set { SetProperty(ref _CycleGuid, value); OnPropertyChanged(); }
        }

        private Guid _LotGuid;

        [SugarColumn(IsPrimaryKey = true)]
        public Guid LotGuid
        {
            get { return _LotGuid; }
            set { SetProperty(ref _LotGuid, value); OnPropertyChanged(); }
        }


        private string _CycleName = "";

        [SugarColumn(IsNullable = false)]
        public string CycleName
        {
            get { return _CycleName; }
            set { SetProperty(ref _CycleName, value); OnPropertyChanged(); }
        }

        private int _CycleTime;

        [SugarColumn(IsNullable = false)]
        public int CycleTime
        {
            get { return _CycleTime; }
            set { SetProperty(ref _CycleTime, value); OnPropertyChanged(); }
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
        
    }
}
