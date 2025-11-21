using STIL_NET;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using static System.Net.WebRequestMethods;

namespace JZNB.AOI.Manual.TTV
{
    public class TTV_dll_chr
    {
        /// <summary>
        /// Read datas
        /// </summary>
        UInt32 nb_out;
        public UInt32 bufferLength = 100000;
        public IntPtr gpArrayDatas = IntPtr.Zero;
        private UInt32[] ids_out = new UInt32[40];
        public List<double> DataOutput = new List<double>();
        //ip address
        static string ip_address = "192.168.81.150";

        static bool Serial = false;

        static UInt16 ComPortId = 0;
        static UInt32 BaudRate = 0;

        private dll_chr m_dll_chr = null;
        private sensorZenith m_sensor = null;
        private cAcqParam l_AcqParam = new cAcqParam();

        private enSensorError sError = enSensorError.MCHR_ERROR_NONE;
        private sensorManager m_sensor_manager = new sensorManager();

        public cNamedEvent m_exit_event = new cNamedEvent(true);
        public ManualResetEvent m_exit_event_do = new ManualResetEvent(false);


        //number of points to acquire
        static uint number_of_points = 0;
        static uint number_of_points_TRE = 100;
        static ushort SoftTrig = 0;
        int Encoder = 1;
        int Direction = 1;
        uint Step = 1000;
        int Area = 0;
        int SegmentMin = 1000000;
        int SegmentMax = 2000000;


        public bool Init()
        {
            m_dll_chr = new dll_chr();

            if (m_dll_chr.Init() == false)
            {
                MessageBox.Show("DLL Init failed");
                return (false);
            }
            //Display DLL(s) versions               
            Console.WriteLine(string.Format("DLL_CHR.DLL :\t\t {0}", m_sensor_manager.DllChrVersion));
            Console.WriteLine(string.Format("STILSensors.DLL :\t {0}", m_sensor_manager.DllSensorsVersion));


            return (true);
        }
        //-------------------------------------------------------------------------------------------------------------------------------------------------
        public bool Release()
        {
            m_dll_chr.Release();
            return (true);
        }

        /// <summary>
        /// 开始通讯，目前只用网口
        /// </summary>
        /// <param name="sensorType"></param>
        /// <returns></returns>
        public bool Open(enSensorType sensorType)
        {
            bool result = true;
            Init();
            m_sensor = (sensorZenith)m_sensor_manager.OpenEthernetconnection("ZENITH", sensorType, ip_address, null);

            if (m_sensor != null)
            {
                m_sensor.SendCommand("VER");

                m_sensor.PreferedLinkOutputData = enPreferedLinkOutputData.PREFERED_LINK_ETHERNET;
                m_sensor.MeasureMode = enMeasureMode.DISTANCE_MODE;

                m_sensor.OnError += new sensor.ErrorHandler(OnError);


                if ((int)m_sensor.GetIdData(m_sensor.SensorID, ref ids_out, ref nb_out) != (int)enSensorError.MCHR_ERROR)
                {
                    Console.WriteLine("sensor {0} {1} data : ", m_sensor.SensorID, m_sensor.SensorType);
                }
                else
                {
                    MessageBox.Show(string.Format("\n Error : MCHR_GetIdDatas : {0}", sError.ToString()));
                }
            }
            else
            {
                MessageBox.Show("cExample : Error : Open (No sensor or bad sensor)");
                result = false;
            }
            return (result);
        }


        public bool IsSoftwareTrigger
        {
            get { return SoftTrig == 1; }
        }

        public void SendSoftwareTrigger()
        {
            if (m_sensor != null)
            {
                m_sensor.StartAcquisition();
            }
        }


        void OnError(object sender, cErrorEventArgs e)
        {
            MessageBox.Show(string.Format("cExample : OnError : {0} : {1} : 0x{2:X4} : {3}", e.Exception.ErrorType, e.Exception.FunctionName, (short)e.Exception.ErrorDetail, e.Exception.Detail));
        }
        /// <summary>
        /// 关闭
        /// </summary>
        /// <returns></returns>
        public bool Close()
        {
            bool result = true;

            if (m_sensor != null)
            {
                m_sensor.Close();
            }
            else
            {
                MessageBox.Show("cExample : Error : Close (No sensor or bad sensor)");
                result = false;
            }
            return (result);
        }
        /// <summary>
        /// 开始采集
        /// </summary>
        /// <returns></returns>
        public bool StartAcquisition()
        {
            bool result = true;

            if (m_sensor != null)
            {
                m_exit_event.Reset();
                m_exit_event_do.Reset();
                string resp = m_sensor.SendCommand(((m_sensor.ConnectionType == enChrConnection.MCHR_ETHERNET_CONNECTION) ? "GUL2" : "GUL3"));
                sError = m_sensor.GetMeasurement(m_sensor.SensorID, l_AcqParam, gpArrayDatas);
            }
            else
            {
                MessageBox.Show("cExample : Error : StartAcquisition (No sensor or bad sensor)");
                result = false;
            }
            return (result);
        }

        /// <summary>
        /// 停止采集
        /// </summary>
        /// <returns></returns>
        public bool StopAcquisition()
        {
            bool result = true;

            if (m_sensor != null)
            {
                m_sensor.Abort();
            }
            else
            {
                MessageBox.Show("cExample : Error : StopAcquisition (No sensor or bad sensor)");
                result = false;
            }
            return (result);
        }


        public bool SetParameter(uint number_of_points, enTriggerType triggerType, enTriggerSource triggerSource)
        {
            bool result = true;
            ushort ux;
            uint uix;
            string x;

            l_AcqParam.BufferLength = bufferLength;
            l_AcqParam.EncoderTriggerParameters = new sEncoderTriggerParameters();

            l_AcqParam.NumberOfPoints = number_of_points;   //点数

            l_AcqParam.TriggerType = triggerType;  //触发类型 Trigger type (0 NONE(Continuous), 1 TRG, 2 TRS, 3 TRE, 4 TRN, 5 SVM (SlaveMode)

            l_AcqParam.TriggerFlag = (l_AcqParam.TriggerType != enTriggerType.NONE);

            if (l_AcqParam.TriggerFlag)
            {
                if (l_AcqParam.TriggerType == enTriggerType.TRE)
                {
                    Console.WriteLine("Timed (3), Encoder (2), Soft Trig (1), Hard trig (0) :");
                    x = Console.ReadLine();
                    SoftTrig = UInt16.TryParse(x, out ux) ? ux : SoftTrig;
                    l_AcqParam.triggerSource = SoftTrig != 0 ? (SoftTrig > 1 ? (SoftTrig > 2 ? enTriggerSource.TRIGGER_SOURCE_TIMED_TRIGGER : enTriggerSource.TRIGGER_SOURCE_ENCODER_TRIGGER) : enTriggerSource.TRIGGER_SOURCE_INTERNAL) : enTriggerSource.TRIGGER_SOURCE_EXTERNAL;

                    if (l_AcqParam.triggerSource == enTriggerSource.TRIGGER_SOURCE_TIMED_TRIGGER)
                    {
                        l_AcqParam.NumberPointsTRE = 1;
                        l_AcqParam.TimedTrigger = m_sensor.MinTimedTriggerValue;
                        Console.WriteLine("Burst count 1. Timed trigger value must below 42000 ms and strictly above (Average / Frequency) converted in ms, {0} ms :", l_AcqParam.TimedTrigger);
                        x = Console.ReadLine();
                        l_AcqParam.TimedTrigger = UInt16.TryParse(x, out ux) ? ux : l_AcqParam.TimedTrigger;
                    }
                    else
                    {
                        Console.WriteLine("Number of points for TRE  (Cannot be 0) max value {0}, default {1}) :", 1000000, number_of_points_TRE);
                        l_AcqParam.NumberPointsTRE = number_of_points_TRE;
                        x = Console.ReadLine();
                        number_of_points_TRE = UInt32.TryParse(x, out uix) ? uix : number_of_points_TRE;
                        l_AcqParam.NumberPointsTRE = number_of_points_TRE;
                        if (l_AcqParam.triggerSource == enTriggerSource.TRIGGER_SOURCE_ENCODER_TRIGGER)
                        {
                            Console.WriteLine("Encoder (1 to 5, default {0}) :", Encoder);
                            x = Console.ReadLine();
                            Encoder = UInt16.TryParse(x, out ux) ? ux : Encoder;
                            l_AcqParam.EncoderTriggerParameters.Index = (enEncoderTriggerSource)Encoder;
                            Console.WriteLine("Encoder step count before (default {0}) :", Step);
                            x = Console.ReadLine();
                            Step = UInt32.TryParse(x, out uix) ? uix : Step;
                            l_AcqParam.EncoderTriggerParameters.Step = Step;
                            Console.WriteLine("Segment (1), Endless (0) :");
                            x = Console.ReadLine();
                            Area = UInt16.TryParse(x, out ux) ? ux : Area;
                            l_AcqParam.EncoderTriggerParameters.Aera = (enEncoderTriggerMode)Area;
                            if (l_AcqParam.EncoderTriggerParameters.Aera == enEncoderTriggerMode.ENCODER_TRIGGER_MODE_SEGMENT)
                            {
                                Console.WriteLine("Both (3), Negative (2), Positive (1) :");
                                x = Console.ReadLine();
                                Direction = UInt16.TryParse(x, out ux) ? ux : Direction;
                                l_AcqParam.EncoderTriggerParameters.Direction = (enTriggerSens)Direction;
                                Console.WriteLine("Encoder Min Segment (default {0}) :", SegmentMin);
                                x = Console.ReadLine();
                                SegmentMin = UInt32.TryParse(x, out uix) ? (int)uix : SegmentMin;
                                l_AcqParam.EncoderTriggerParameters.SegmentMin = SegmentMin;
                                Console.WriteLine("Encoder Max Segment (default {0}) :", SegmentMax);
                                x = Console.ReadLine();
                                SegmentMax = UInt32.TryParse(x, out uix) ? (int)uix : SegmentMax;
                                l_AcqParam.EncoderTriggerParameters.SegmentMax = SegmentMax;

                            }
                            else
                            {
                                Console.WriteLine("Negative (2), Positive (1) :");
                                x = Console.ReadLine();
                                Direction = UInt16.TryParse(x, out ux) ? ux : Direction;
                                l_AcqParam.EncoderTriggerParameters.Direction = (enTriggerSens)Direction;
                            }
                        }
                    }
                }
                else if (l_AcqParam.TriggerType == enTriggerType.TRN)
                {
                    l_AcqParam.triggerSource = enTriggerSource.TRIGGER_SOURCE_EXTERNAL;
                }
                else if (l_AcqParam.TriggerType == enTriggerType.SVM)
                {
                }
                else if (l_AcqParam.TriggerType != enTriggerType.NONE)
                {
                    l_AcqParam.triggerSource = triggerSource;
                }
            }
            printDiditalOutPut(ids_out, nb_out);
            l_AcqParam.NumberOfBuffers = 1;
            return (result);
        }

        /// <summary>
        /// 读取数据
        /// </summary>
        public void Execute()
        {
            try
            {
                ccountercheck countercheck = new ccountercheck();
                float[][] fArrayDatas = null;
                UInt32 nbdataRead = 0;

                while (m_exit_event.Wait(10) == false)
                {
                    sError = m_sensor.ReadData(m_sensor.SensorID, ref nbdataRead, ref fArrayDatas);
                    if (fArrayDatas[0] != null)
                    {
                        if (nbdataRead > 0)
                        {
                            if (sError == enSensorError.MCHR_ERROR_NONE)
                            {
                                DataOutput = printUserBuffer(fArrayDatas, ids_out, nbdataRead, nb_out);
                            }
                            else
                            {
                                Console.WriteLine(string.Format("\n printUserBuffer : Error : ReadData : {0}", sError.ToString()));
                            }
                        }
                        else
                        {
                            Console.WriteLine(string.Format("\n Error : fArrayDatas null : {0}", sError.ToString()));
                        }
                    }
                }
                Console.WriteLine();
                m_exit_event_do.Set();
            }
            catch (Exception ex)
            {
                ex.Message.ToString();
                throw;
            }

        }

        public bool IsEndedExecute()
        {
            return (m_exit_event_do.WaitOne(10));
        }
        //-------------------------------------------------------------------------------------------------------------------------------------------------
        public bool WaitEndedExecute()
        {
            while (!IsEndedExecute()) ;
            return true;
        }
        /// <summary>
        /// 结束
        /// </summary>
        /// <returns></returns>
        public bool EndExecute()
        {
            m_exit_event.Set();
            return WaitEndedExecute();

        }

        public void printDiditalOutPut(UInt32[] ids_out, UInt32 nb_out)
        {
            try
            {
                string data_output = string.Empty;

                // string strDim = "{0,11} |";
                if (nb_out > 0)
                    for (int i = 0; i < nb_out; i++)
                        switch ((IDSDATAS)ids_out[i])
                        {
                            case IDSDATAS.COUNTER:
                                data_output += "|Count ";
                                break;
                            case IDSDATAS.STATUS:
                                data_output += "|Status";
                                break;
                            case IDSDATAS.TIMESTAMP:
                                data_output += "|TimeSt    ";
                                break;
                            case IDSDATAS.ENCODER_1:
                                data_output += "|ENC 1     ";
                                break;
                            case IDSDATAS.ENCODER_2:
                                data_output += "|ENC 2     ";
                                break;
                            case IDSDATAS.ENCODER_3:
                                data_output += "|ENC 3     ";
                                break;
                            case IDSDATAS.ENCODER_4:
                                data_output += "|ENC 4     ";
                                break;
                            case IDSDATAS.ENCODER_5:
                                data_output += "|ENC 5     ";
                                break;
                            //case IDSDATAS.DISTANCE_CHANNEL_1:
                            //    data_output += "|Dst CH1 ";
                            //    break;
                            //case IDSDATAS.DISTANCE_CHANNEL_2:
                            //    data_output += "|Dst CH2 ";
                            //    break;
                            case IDSDATAS.DISTANCE_1_CHANNEL_1:
                                data_output += "|Dst1 CH1";
                                break;
                            case IDSDATAS.DISTANCE_1_CHANNEL_2:
                                data_output += "|Dst1 CH2";
                                break;
                            case IDSDATAS.DISTANCE_2_CHANNEL_1:
                                data_output += "|Dst2 CH1";
                                break;
                            case IDSDATAS.DISTANCE_2_CHANNEL_2:
                                data_output += "|Dst2 CH2";
                                break;
                            case IDSDATAS.DISTANCE_3_CHANNEL_1:
                                data_output += "|Dst3 CH1";
                                break;
                            case IDSDATAS.DISTANCE_3_CHANNEL_2:
                                data_output += "|Dst3 CH2";
                                break;
                            case IDSDATAS.DISTANCE_4_CHANNEL_1:
                                data_output += "|Dst4 CH1";
                                break;
                            case IDSDATAS.DISTANCE_4_CHANNEL_2:
                                data_output += "|Dst4 CH2";
                                break;
                            case IDSDATAS.DISTANCE_5_CHANNEL_1:
                                data_output += "|Dst5 CH1";
                                break;
                            case IDSDATAS.DISTANCE_5_CHANNEL_2:
                                data_output += "|Dst5 CH2";
                                break;
                            case IDSDATAS.DISTANCE_6_CHANNEL_1:
                                data_output += "|Dst6 CH1";
                                break;
                            case IDSDATAS.DISTANCE_6_CHANNEL_2:
                                data_output += "|Dst6 CH2";
                                break;
                            case IDSDATAS.DISTANCE_7_CHANNEL_1:
                                data_output += "|Dst7 CH1";
                                break;
                            case IDSDATAS.DISTANCE_7_CHANNEL_2:
                                data_output += "|Dst7 CH2";
                                break;
                            case IDSDATAS.DISTANCE_8_CHANNEL_1:
                                data_output += "|Dst8 CH1";
                                break;
                            case IDSDATAS.DISTANCE_8_CHANNEL_2:
                                data_output += "|Dst8 CH2";
                                break;
                            //case IDSDATAS.THICKNESS_CHANNEL_1:
                            //    data_output += "|Thi CH1 ";
                            //    break;
                            //case IDSDATAS.THICKNESS_CHANNEL_2:
                            //    data_output += "|Thi CH2 ";
                            //    break;
                            case IDSDATAS.THICKNESS_1_CHANNEL_1:
                                data_output += "|Thi1 CH1";
                                break;
                            case IDSDATAS.THICKNESS_1_CHANNEL_2:
                                data_output += "|Thi1 CH2";
                                break;
                            case IDSDATAS.THICKNESS_2_CHANNEL_1:
                                data_output += "|Thi2 CH1";
                                break;
                            case IDSDATAS.THICKNESS_2_CHANNEL_2:
                                data_output += "|Thi2 CH2";
                                break;
                            case IDSDATAS.THICKNESS_3_CHANNEL_1:
                                data_output += "|Thi3 CH1";
                                break;
                            case IDSDATAS.THICKNESS_3_CHANNEL_2:
                                data_output += "|Thi3 CH2";
                                break;
                            case IDSDATAS.THICKNESS_4_CHANNEL_1:
                                data_output += "|Thi4 CH1";
                                break;
                            case IDSDATAS.THICKNESS_4_CHANNEL_2:
                                data_output += "|Thi4 CH2";
                                break;
                            case IDSDATAS.THICKNESS_5_CHANNEL_1:
                                data_output += "|Thi5 CH1";
                                break;
                            case IDSDATAS.THICKNESS_5_CHANNEL_2:
                                data_output += "|Thi5 CH2";
                                break;
                            case IDSDATAS.THICKNESS_6_CHANNEL_1:
                                data_output += "|Thi6 CH1";
                                break;
                            case IDSDATAS.THICKNESS_6_CHANNEL_2:
                                data_output += "|Thi6 CH2";
                                break;
                            case IDSDATAS.THICKNESS_7_CHANNEL_1:
                                data_output += "|Thi7 CH1";
                                break;
                            case IDSDATAS.THICKNESS_7_CHANNEL_2:
                                data_output += "|Thi7 CH2";
                                break;
                            case IDSDATAS.THICKNESS_8_CHANNEL_1:
                                data_output += "|Thi8 CH1";
                                break;
                            case IDSDATAS.THICKNESS_8_CHANNEL_2:
                                data_output += "|Thi8 CH2";
                                break;
                            //case IDSDATAS.INTENSITY_CHANNEL_1:
                            //    data_output += "|Int CH1 ";
                            //    break;
                            //case IDSDATAS.INTENSITY_CHANNEL_2:
                            //    data_output += "|Int CH2 ";
                            //    break;
                            case IDSDATAS.INTENSITY_1_CHANNEL_1:
                                data_output += "|Int1 CH1";
                                break;
                            case IDSDATAS.INTENSITY_1_CHANNEL_2:
                                data_output += "|Int1 CH2";
                                break;
                            case IDSDATAS.INTENSITY_2_CHANNEL_1:
                                data_output += "|Int2 CH1";
                                break;
                            case IDSDATAS.INTENSITY_2_CHANNEL_2:
                                data_output += "|Int2 CH2";
                                break;
                            case IDSDATAS.INTENSITY_3_CHANNEL_1:
                                data_output += "|Int3 CH1";
                                break;
                            case IDSDATAS.INTENSITY_3_CHANNEL_2:
                                data_output += "|Int3 CH2";
                                break;
                            case IDSDATAS.INTENSITY_4_CHANNEL_1:
                                data_output += "|Int4 CH1";
                                break;
                            case IDSDATAS.INTENSITY_4_CHANNEL_2:
                                data_output += "|Int4 CH2";
                                break;
                            case IDSDATAS.INTENSITY_5_CHANNEL_1:
                                data_output += "|Int5 CH1";
                                break;
                            case IDSDATAS.INTENSITY_5_CHANNEL_2:
                                data_output += "|Int5 CH2";
                                break;
                            case IDSDATAS.INTENSITY_6_CHANNEL_1:
                                data_output += "|Int6 CH1";
                                break;
                            case IDSDATAS.INTENSITY_6_CHANNEL_2:
                                data_output += "|Int6 CH2";
                                break;
                            case IDSDATAS.INTENSITY_7_CHANNEL_1:
                                data_output += "|Int7 CH1";
                                break;
                            case IDSDATAS.INTENSITY_7_CHANNEL_2:
                                data_output += "|Int7 CH2";
                                break;
                            case IDSDATAS.INTENSITY_8_CHANNEL_1:
                                data_output += "|Int8 CH1";
                                break;
                            case IDSDATAS.INTENSITY_8_CHANNEL_2:
                                data_output += "|Int8 CH2";
                                break;
                            //case IDSDATAS.BARYCENTER_CHANNEL_1:
                            //    data_output += "|Br CH1 ";
                            //    break;
                            //case IDSDATAS.BARYCENTER_CHANNEL_2:
                            //    data_output += "|Br CH2 ";
                            //    break;
                            case IDSDATAS.BARYCENTER_1_CHANNEL_1:
                                data_output += "|Br1 CH1";
                                break;
                            case IDSDATAS.BARYCENTER_1_CHANNEL_2:
                                data_output += "|Br1 CH2";
                                break;
                            case IDSDATAS.BARYCENTER_2_CHANNEL_1:
                                data_output += "|Br2 CH1";
                                break;
                            case IDSDATAS.BARYCENTER_2_CHANNEL_2:
                                data_output += "|Br2 CH2";
                                break;
                            case IDSDATAS.BARYCENTER_3_CHANNEL_1:
                                data_output += "|Br3 CH1";
                                break;
                            case IDSDATAS.BARYCENTER_3_CHANNEL_2:
                                data_output += "|Br3 CH2";
                                break;
                            case IDSDATAS.BARYCENTER_4_CHANNEL_1:
                                data_output += "|Br4 CH1";
                                break;
                            case IDSDATAS.BARYCENTER_4_CHANNEL_2:
                                data_output += "|Br4 CH2";
                                break;
                            case IDSDATAS.BARYCENTER_5_CHANNEL_1:
                                data_output += "|Br5 CH1";
                                break;
                            case IDSDATAS.BARYCENTER_5_CHANNEL_2:
                                data_output += "|Br5 CH2";
                                break;
                            case IDSDATAS.BARYCENTER_6_CHANNEL_1:
                                data_output += "|Br6 CH1";
                                break;
                            case IDSDATAS.BARYCENTER_6_CHANNEL_2:
                                data_output += "|Br6 CH2";
                                break;
                            case IDSDATAS.BARYCENTER_7_CHANNEL_1:
                                data_output += "|Br7 CH1";
                                break;
                            case IDSDATAS.BARYCENTER_7_CHANNEL_2:
                                data_output += "|Br7 CH2";
                                break;
                            case IDSDATAS.BARYCENTER_8_CHANNEL_1:
                                data_output += "|Br8 CH1";
                                break;
                            case IDSDATAS.BARYCENTER_8_CHANNEL_2:
                                data_output += "|Br8 CH2";
                                break;
                            case IDSDATAS.AUTOADAPTIVE_CHANNEL_1:
                                data_output += "|AA CH1";
                                break;
                            case IDSDATAS.AUTOADAPTIVE_CHANNEL_2:
                                data_output += "|AA CH2";
                                break;
                            case IDSDATAS.COMPUTED_DATA_1:
                                data_output += "|CD1   ";
                                break;
                            case IDSDATAS.COMPUTED_DATA_2:
                                data_output += "|CD2   ";
                                break;
                            case IDSDATAS.COMPUTED_DATA_3:
                                data_output += "|CD3   ";
                                break;
                            case IDSDATAS.COMPUTED_DATA_4:
                                data_output += "|CD4   ";
                                break;
                            case IDSDATAS.COMPUTED_DATA_5:
                                data_output += "|CD5   ";
                                break;
                            case IDSDATAS.COMPUTED_DATA_6:
                                data_output += "|CD6   ";
                                break;
                            case IDSDATAS.COMPUTED_DATA_7:
                                data_output += "|CD7   ";
                                break;
                            case IDSDATAS.COMPUTED_DATA_8:
                                data_output += "|CD8   ";
                                break;
                            //case IDSDATAS.INTENSITY_1_INTENSITY_2_CHANNEL_1:
                            //    data_output += "|Int1 Int2 ch1 ";
                            //    break;
                            //case IDSDATAS.INTENSITY_3_INTENSITY_4_CHANNEL_1:
                            //    data_output += "|Int3 Int4 ch1 ";
                            //    break;
                            //case IDSDATAS.INTENSITY_5_AUTOADAPTIVE_CHANNEL_1:
                            //    data_output += "|Int5 AA ch1 ";
                            //    break;
                            //case IDSDATAS.INTENSITY_1_INTENSITY_2_CHANNEL_2:
                            //    data_output += "|Int1 Int2 ch2 ";
                            //    break;
                            //case IDSDATAS.INTENSITY_3_INTENSITY_4_CHANNEL_2:
                            //    data_output += "|Int3 Int4 ch2 ";
                            //    break;
                            //case IDSDATAS.INTENSITY_5_AUTOADAPTIVE_CHANNEL_2:
                            //    data_output += "|Int5 AA ch2 ";
                            //    break;
                            default:
                                break;
                        }
                Console.WriteLine(data_output);
            }
            catch (Exception ex)
            {
                ex.Message.ToString();
                throw;
            }

        }
        //-------------------------------------------------------------------------------------------------------------------------------------------------

        public List<double> printUserBuffer(float[][] arrayDatas, UInt32[] ids_out, UInt32 nbdataRead, UInt32 nb_out)
        {
            try
            {
                List<double> data_output = new List<double>();
                //string strDim = "{0,11} |";
                int i = (int)(nbdataRead - 1);
                if (nb_out > 0)
                    for (int it = 0; it < nb_out; it++)
                        if ((i >= 0) && i <= arrayDatas[it].Length)
                            switch ((IDSDATAS)ids_out[it])
                            {
                                case IDSDATAS.COUNTER:
                                    //data_output += string.Format("|{0,6}", arrayDatas[it][i] == null ? 0 : arrayDatas[it][i]);
                                    data_output.Add(Math.Round(arrayDatas[it][i], 3));
                                    //data_output += "|" + arrayDatas[it][i];
                                    break;
                                case IDSDATAS.STATUS:
                                    // data_output += string.Format("|{0,6:F0}", arrayDatas[it][i] == null ? 0 : arrayDatas[it][i]);
                                    data_output.Add(Math.Round(arrayDatas[it][i], 3));
                                    //data_output += "|" + arrayDatas[it][i];
                                    break;
                                case IDSDATAS.TIMESTAMP:
                                    //data_output += string.Format("|{0,10:F0}", arrayDatas[it][i] == null ? 0 : arrayDatas[it][i]);
                                    data_output.Add(Math.Round(arrayDatas[it][i], 3));
                                    break;
                                case IDSDATAS.ENCODER_1:
                                case IDSDATAS.ENCODER_2:
                                case IDSDATAS.ENCODER_3:
                                case IDSDATAS.ENCODER_4:
                                case IDSDATAS.ENCODER_5:
                                    // data_output += string.Format("|{0,10:F0}", arrayDatas[it][i] == null ? 0 : arrayDatas[it][i]);
                                    data_output.Add(Math.Round(arrayDatas[it][i], 3));
                                    break;
                                //case IDSDATAS.DISTANCE_CHANNEL_1:
                                //case IDSDATAS.DISTANCE_CHANNEL_2:
                                case IDSDATAS.DISTANCE_1_CHANNEL_1:
                                case IDSDATAS.DISTANCE_1_CHANNEL_2:
                                case IDSDATAS.DISTANCE_2_CHANNEL_1:
                                case IDSDATAS.DISTANCE_2_CHANNEL_2:
                                case IDSDATAS.DISTANCE_3_CHANNEL_1:
                                case IDSDATAS.DISTANCE_3_CHANNEL_2:
                                case IDSDATAS.DISTANCE_4_CHANNEL_1:
                                case IDSDATAS.DISTANCE_4_CHANNEL_2:
                                case IDSDATAS.DISTANCE_5_CHANNEL_1:
                                case IDSDATAS.DISTANCE_5_CHANNEL_2:
                                case IDSDATAS.DISTANCE_6_CHANNEL_1:
                                case IDSDATAS.DISTANCE_6_CHANNEL_2:
                                case IDSDATAS.DISTANCE_7_CHANNEL_1:
                                case IDSDATAS.DISTANCE_7_CHANNEL_2:
                                case IDSDATAS.DISTANCE_8_CHANNEL_1:
                                case IDSDATAS.DISTANCE_8_CHANNEL_2:
                                //case IDSDATAS.THICKNESS_CHANNEL_1:
                                //case IDSDATAS.THICKNESS_CHANNEL_2:
                                case IDSDATAS.THICKNESS_1_CHANNEL_1:
                                case IDSDATAS.THICKNESS_1_CHANNEL_2:
                                case IDSDATAS.THICKNESS_2_CHANNEL_1:
                                case IDSDATAS.THICKNESS_2_CHANNEL_2:
                                case IDSDATAS.THICKNESS_3_CHANNEL_1:
                                case IDSDATAS.THICKNESS_3_CHANNEL_2:
                                case IDSDATAS.THICKNESS_4_CHANNEL_1:
                                case IDSDATAS.THICKNESS_4_CHANNEL_2:
                                case IDSDATAS.THICKNESS_5_CHANNEL_1:
                                case IDSDATAS.THICKNESS_5_CHANNEL_2:
                                case IDSDATAS.THICKNESS_6_CHANNEL_1:
                                case IDSDATAS.THICKNESS_6_CHANNEL_2:
                                case IDSDATAS.THICKNESS_7_CHANNEL_1:
                                case IDSDATAS.THICKNESS_7_CHANNEL_2:
                                case IDSDATAS.THICKNESS_8_CHANNEL_1:
                                case IDSDATAS.THICKNESS_8_CHANNEL_2:
                                    // data_output += string.Format("|{0,8:F2}", arrayDatas[it][i] == null ? 0 : arrayDatas[it][i]);
                                    data_output.Add(Math.Round(arrayDatas[it][i], 3));
                                    break;
                                //case IDSDATAS.INTENSITY_CHANNEL_1:
                                //case IDSDATAS.INTENSITY_CHANNEL_2:
                                case IDSDATAS.INTENSITY_1_CHANNEL_1:
                                case IDSDATAS.INTENSITY_1_CHANNEL_2:
                                case IDSDATAS.INTENSITY_2_CHANNEL_1:
                                case IDSDATAS.INTENSITY_2_CHANNEL_2:
                                case IDSDATAS.INTENSITY_3_CHANNEL_1:
                                case IDSDATAS.INTENSITY_3_CHANNEL_2:
                                case IDSDATAS.INTENSITY_4_CHANNEL_1:
                                case IDSDATAS.INTENSITY_4_CHANNEL_2:
                                case IDSDATAS.INTENSITY_5_CHANNEL_1:
                                case IDSDATAS.INTENSITY_5_CHANNEL_2:
                                case IDSDATAS.INTENSITY_6_CHANNEL_1:
                                case IDSDATAS.INTENSITY_6_CHANNEL_2:
                                case IDSDATAS.INTENSITY_7_CHANNEL_1:
                                case IDSDATAS.INTENSITY_7_CHANNEL_2:
                                case IDSDATAS.INTENSITY_8_CHANNEL_1:
                                case IDSDATAS.INTENSITY_8_CHANNEL_2:
                                    //data_output += string.Format("|{0,8:F2}", arrayDatas[it][i] == null ? 0 : arrayDatas[it][i]);
                                    data_output.Add(Math.Round(arrayDatas[it][i], 3));
                                    break;
                                //case IDSDATAS.BARYCENTER_CHANNEL_1:
                                //case IDSDATAS.BARYCENTER_CHANNEL_2:
                                case IDSDATAS.BARYCENTER_1_CHANNEL_1:
                                case IDSDATAS.BARYCENTER_1_CHANNEL_2:
                                case IDSDATAS.BARYCENTER_2_CHANNEL_1:
                                case IDSDATAS.BARYCENTER_2_CHANNEL_2:
                                case IDSDATAS.BARYCENTER_3_CHANNEL_1:
                                case IDSDATAS.BARYCENTER_3_CHANNEL_2:
                                case IDSDATAS.BARYCENTER_4_CHANNEL_1:
                                case IDSDATAS.BARYCENTER_4_CHANNEL_2:
                                case IDSDATAS.BARYCENTER_5_CHANNEL_1:
                                case IDSDATAS.BARYCENTER_5_CHANNEL_2:
                                case IDSDATAS.BARYCENTER_6_CHANNEL_1:
                                case IDSDATAS.BARYCENTER_6_CHANNEL_2:
                                case IDSDATAS.BARYCENTER_7_CHANNEL_1:
                                case IDSDATAS.BARYCENTER_7_CHANNEL_2:
                                case IDSDATAS.BARYCENTER_8_CHANNEL_1:
                                case IDSDATAS.BARYCENTER_8_CHANNEL_2:
                                    //data_output += string.Format("|{0,7:F2}", arrayDatas[it][i] == null ? 0 : arrayDatas[it][i]);
                                    data_output.Add(Math.Round(arrayDatas[it][i], 3));
                                    break;
                                case IDSDATAS.AUTOADAPTIVE_CHANNEL_1:
                                case IDSDATAS.AUTOADAPTIVE_CHANNEL_2:
                                case IDSDATAS.COMPUTED_DATA_1:
                                case IDSDATAS.COMPUTED_DATA_2:
                                case IDSDATAS.COMPUTED_DATA_3:
                                case IDSDATAS.COMPUTED_DATA_4:
                                case IDSDATAS.COMPUTED_DATA_5:
                                case IDSDATAS.COMPUTED_DATA_6:
                                case IDSDATAS.COMPUTED_DATA_7:
                                case IDSDATAS.COMPUTED_DATA_8:
                                    // data_output += string.Format("|{0,6:F2}", arrayDatas[it][i] == null ? 0 : arrayDatas[it][i]);

                                    data_output.Add(Math.Round(arrayDatas[it][i], 3));
                                    break;
                                //case IDSDATAS.INTENSITY_1_INTENSITY_2_CHANNEL_1:
                                //case IDSDATAS.INTENSITY_3_INTENSITY_4_CHANNEL_1:
                                //case IDSDATAS.INTENSITY_5_AUTOADAPTIVE_CHANNEL_1:
                                //case IDSDATAS.INTENSITY_1_INTENSITY_2_CHANNEL_2:
                                //case IDSDATAS.INTENSITY_3_INTENSITY_4_CHANNEL_2:
                                //case IDSDATAS.INTENSITY_5_AUTOADAPTIVE_CHANNEL_2:
                                //    data_output += string.Format("|{0,7:F2}", arrayDatas[it][i] == null ? 0 : arrayDatas[it][i]);
                                //    break;
                                default:
                                    break;
                            }
                //Console.Write("\r" + data_output);
                return data_output;
            }
            catch (Exception ex)
            {
                ex.Message.ToString();
                throw;
            }

        }
    }

}
