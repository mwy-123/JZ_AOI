using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Tower
{
    public class TowerState
    {
        public Action<eTowerState>? ChangeTowerStateAction;


        private bool foupOn;

        public bool FoupOn
        {
            get { return foupOn; }
            set
            {
                foupOn = value;
                if (value)
                {
                    ChangeTowerStateAction?.Invoke(eTowerState.FOUPON);
                }

            }
        }


        private bool foupOff;

        public bool FoupOff
        {
            get { return foupOff; }
            set
            {
                foupOff = value;
                if (value)
                {
                    ChangeTowerStateAction?.Invoke(eTowerState.FOUPOFF);
                }
               
            }
        }


        private bool idle;

        public bool Idle
        {
            get { return idle; }
            set 
            { 
                idle = value;
                if (value)
                {
                    ChangeTowerStateAction?.Invoke(eTowerState.IDLE);
                }
            }
        }

        private bool run;

        public bool Run
        {
            get { return run; }
            set
            { 
                run = value;
                if (value)
                {
                    ChangeTowerStateAction?.Invoke(eTowerState.RUN);
                }
            }
        }

        private bool succeed;

        public bool Succeed
        {
            get { return succeed; }
            set
            {
                succeed = value;
                if (value)
                {
                    ChangeTowerStateAction?.Invoke(eTowerState.SUCCEED);
                }
            }
        }
        private bool alarm;

        public bool Alarm
        {
            get { return alarm; }
            set 
            { 
                alarm = value;
                if (value)
                {
                    ChangeTowerStateAction?.Invoke(eTowerState.ALARM);
                }
            }
        }

    }
}
