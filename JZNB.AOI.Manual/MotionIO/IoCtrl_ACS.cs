using ACS.SPiiPlusNET;
using JZ.AOI.Modules.Manual.MotionIO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Windows.Input;

namespace JZNB.AOI.Manual.MotionIO
{
    public class IoCtrl_ACS : AIoCtrl
    {
        private Api Channel
        {
            get { return ACSCommunicationCore.GetHandler().Channel; }
        }
        public IoCtrl_ACS(int nIndex, int nCardNo) : base(nIndex, nCardNo)
        {
        }

        public override void DeInit()
        {
            throw new NotImplementedException();
        }

        public override bool Init()
        {
            throw new NotImplementedException();
        }

        public override int ReadIOIn(int cardId)
        {
            if (!Channel.IsConnected) return 0;
            string name = $"I{cardId}";
            object hh = Channel.ReadVariable(name, ProgramBuffer.ACSC_NONE);
            if (hh == null || !(hh is int)) return -1;
            return (int)hh;
        }

        public override int ReadIoInBit(int nIndex)
        {
            if (!Channel.IsConnected) return 0;
            string name = $"I{nIndex}";
            object hh = Channel.ReadVariable(name, ProgramBuffer.ACSC_NONE);
            if (hh == null || !(hh is int)) return -1;
            int num = (int)hh;
            return (num >> nIndex) & 0x01;
        }

        public override int ReadIOOut(int cardId)
        {
            if (!Channel.IsConnected) return 0;
            string name = $"V{cardId}";
            object hh = Channel.ReadVariable(name, ProgramBuffer.ACSC_NONE);
            if (hh == null || !(hh is double)) return -1;
            double dvalue = (double)hh;
            return (int)dvalue;
        }

        public override int ReadIoOutBit(int nIndex)
        {
            if (!Channel.IsConnected) return 0;
            string name = $"V{nIndex}";
            object hh = Channel.ReadVariable(name, ProgramBuffer.ACSC_NONE);
            if (hh == null || !(hh is double)) return -1;
            int num = Convert.ToInt32(hh);
            return (num >> nIndex) & 0x01;
        }

        public override bool WriteIo(int nData)
        {
            throw new NotImplementedException();
        }

        public override bool WriteIoBit(int nIndex, int bBit)
        {
            if (!Channel.IsConnected) return false;
            Channel.SetOutput(m_nCardNo, nIndex, bBit);
            string name = $"V{m_nCardNo}";
            object hh = Channel.ReadVariable(name, ProgramBuffer.ACSC_NONE);
            if (hh == null || !(hh is double)) return false;
            double tempnum = (double)hh;
            int currentnum = (int)tempnum;
            //使用1左移求总和进行与运算求右边的值
            int sumnum = 0x01;
            if (bBit != 0)
            {
                double setvalue = currentnum | (sumnum << nIndex);
                Channel.WriteVariable(setvalue, name, ProgramBuffer.ACSC_NONE);
            }
            else
            {
                double setvalue = currentnum & (~(sumnum << nIndex));
                Channel.WriteVariable(setvalue, name, ProgramBuffer.ACSC_NONE);
            }
            return true;
        }
    }

}
