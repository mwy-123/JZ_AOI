using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Model.Sensor;
using SdkOptSpServer;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Sensor
{
    public class MICSensorService : IThicknessMeasureSensorService
    {
        private OptSpServer server = new OptSpServer();
        private string IPAddress;
        private OptSpModule sensorModule = null;
        /// <summary>
        /// 当前采集模式（默认 UDP 单客户端模式）
        /// </summary>
        public mspeclientmeasModeT AcquireMode { get; set; } = mspeclientmeasModeT.mspeclientmeas_Default______MOD;
        mspeclientmeasMaskT measMask1 = 0;
        public bool IsConnected => throw new NotImplementedException();

        public bool Connect(string ip)
        {
            Disconnect();
            server.Modules.Clear();
            sensorModule = server.Modules.Add();
            sensorModule.IPAddress = IPAddress;
            var err = sensorModule.LinkOpen();
            if (err != mspeclientErrorCodT.mspeclienterror______________OK)
                return false;

            err = sensorModule.Upload();
            if (err != mspeclientErrorCodT.mspeclienterror______________OK)
            {
                sensorModule.LinkClose();
                return false;
            }

            try
            {
                measMask1 = 0;
                measMask1 |= mspeclientmeasMaskT.mspeclientmeas_SystemCOUNTERMSK;
                measMask1 |= mspeclientmeasMaskT.mspeclientmeas_Thickness__01MSK;
                var modeCode = mspeclientmeasModeT.mspeclientmeas_Default______MOD;
                err = sensorModule.MeasureEnableSet(measMask1, 0, modeCode);
                // var res = EnableAcquisition(mspeclientmeasMaskT.mspeclientmeas_Thickness__01MSK|mspeclientmeasMaskT.mspeclientmeas_SystemCOUNTERMSK);
            }
            catch (Exception)
            {

            }
            return true;
        }

        public void Disconnect()
        {
            if (sensorModule != null)
            {
                sensorModule.MeasureEnableSet(0, 0, mspeclientmeasModeT.mspeclientmeas_None_________MOD);
                sensorModule.LinkClose();
                sensorModule = null;
            }
            
        }

        public STILSensorInfo StartOneAcquisition()
        {
            mspeclientmeasMaskT measMask = mspeclientmeasMaskT.mspeclientmeas_Thickness__01MSK | mspeclientmeasMaskT.mspeclientmeas_SystemCOUNTERMSK;
            int decimation = 1;
            int bufferDepth = 100;
            var result = Acquire(measMask1, decimation, bufferDepth);
            if (result == null || result.Value.measBuff == null || result.Value.outMeasNo == 0)
                return null;

            // 假设只采集厚度项，measBuff 顺序与掩码顺序一致
            int thicknessCount = CountThicknessChannels(measMask);
            double[] thicknessUm = new double[thicknessCount];

            int measIndex = 0;
            for (int i = 0; i < thicknessCount; i++)
            {
                // 只取第一个采样（最新），单位纳米转微米
                thicknessUm[i] = result.Value.measBuff[measIndex] / 1000.0;
                measIndex += (decimation > 1) ? 2 : 1;
            }
            STILSensorInfo resultinfo = new STILSensorInfo();
            resultinfo.measureValue = thicknessUm[0]; // 这里只返回第一个厚度通道的值，如果有多个通道可以根据需要调整返回结构
            resultinfo.effectivePercentage = 0;
            return resultinfo;
        }

        public bool StopAcquisition()
        {
            if (sensorModule == null)
            {
                return false;
               
            }
            sensorModule.MeasureEnableSet(0, 0, mspeclientmeasModeT.mspeclientmeas_None_________MOD);
            return true;

        }

        #region 其他方法
        /// <summary>
        /// 统计掩码中厚度通道数量
        /// </summary>
        private int CountThicknessChannels(mspeclientmeasMaskT mask)
        {
            int count = 0;
            if ((mask & mspeclientmeasMaskT.mspeclientmeas_Thickness__01MSK) != 0) count++;
            if ((mask & mspeclientmeasMaskT.mspeclientmeas_Thickness__02MSK) != 0) count++;
            if ((mask & mspeclientmeasMaskT.mspeclientmeas_Thickness__03MSK) != 0) count++;
            return count;
        }
        /// <summary>
        /// 采集数据
        /// </summary>
        /// <param name="measMask">采集掩码</param>
        /// <param name="decimation">抽取率</param>
        /// <param name="bufferDepth">缓冲深度</param>
        /// <returns>采集结果（状态数组、值数组）</returns>
        public (mspeclientmeasMStaT[] stateBuff, double[] measBuff, int outMeasNo)? Acquire(mspeclientmeasMaskT measMask, int decimation, int bufferDepth)
        {
            if (!IsConnected || sensorModule == null)
                return null;

            mspeclientmeasMStaT[] stateBuff;
            double[] measBuff;
            int outMeasNo;
            var err = sensorModule.MeasureGet(measMask, 0, decimation, bufferDepth, out outMeasNo, out stateBuff, out measBuff);
            if (err != mspeclientErrorCodT.mspeclienterror______________OK)
                return null;

            return (stateBuff, measBuff, outMeasNo);
        }
        #endregion
    }
}
