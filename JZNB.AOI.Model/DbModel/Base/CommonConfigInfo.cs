using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{
    public class CommonConfigInfo : ObservableObject
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int Id { get; set; }


        private bool simulation = false;

        public bool Simulation
        {
            get { return simulation; }
            set { SetProperty(ref simulation, value); OnPropertyChanged(); }
        }


        private bool english = true;
       
        public bool English
        {
            get { return english; }
            set { SetProperty(ref english, value); OnPropertyChanged(); }
        }


    }
}
