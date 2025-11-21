//using JZNB.AOI.Manual.Camera;
//using JZNB.AOI.Manual.MotionIO;
//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.IO.Ports;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using System.Windows;
//using System.Xml.Serialization;

//namespace JZNB.AOI.Manual.Turret
//{
//    /// <summary>
//    /// 三丰物镜转塔控制
//    /// </summary>
//    public class MituRevolver
//    {
        
//        /// <summary>
//        /// 是否连接
//        /// </summary>
//        //public bool IsConnected
//        //{
//        //    get { return SerialPort != null && SerialPort.IsOpen; }
//        //}


//        public TurretParam turretParam { get; set; }


//        public MituRevolver(TurretParam turret)
//        {
//            turretParam = turret;

//        }
//        public Func<bool> CheckEquipmentSafetyAct { get; set; }

//        private event EventHandler<string> mUpdataTurretPosIndex;
//        public event EventHandler<string> UpdataTurretPosIndex
//        {
//            add
//            {
//                mUpdataTurretPosIndex -= value;
//                mUpdataTurretPosIndex += value;
//            }
//            remove
//            {
//                mUpdataTurretPosIndex -= value;
//            }
//        }

//        public bool CheckEquipmentSafety()
//        {
//            if (CheckEquipmentSafetyAct == null)
//            {
//                return false;
//            }
//            return CheckEquipmentSafetyAct.Invoke();
//        }
//        /// <summary>
//        /// 串口信息
//        /// </summary>
//        //private SerialPort serialPortParam = new SerialPort();
//        //public SerialPort SerialPort
//        //{
//        //    get { return serialPortParam; }
//        //    set { serialPortParam = value; }
//        //}

//        #region 公有函数
//        /// <summary>
//        /// 转塔初始化
//        /// </summary>
//        /// <param name="portName">串口号(会自动转换成大写)</param>
//        /// <returns></returns>
//        public bool Connect()
//        {
//            try
//            {
//                var portName = turretParam.PortName;
//                if (IsConnected) return true;
//                if (null == portName)
//                    return false;
//                portName = portName.ToUpper();
//                string[] names = SerialPort.GetPortNames();
//                if (names == null || names.Length < 1 || null == names.FirstOrDefault((item) => { return item == portName; })) return false;
//                if (null != SerialPort && SerialPort.IsOpen && SerialPort.PortName == portName) return true;
//                if (null != SerialPort)
//                {
//                    SerialPort.Close();
//                    SerialPort.Dispose();
//                }
//                SerialPort = new SerialPort();
//                SerialPort.BaudRate = turretParam.BaudRate;
//                SerialPort.DataBits = turretParam.DataBits;
//                SerialPort.Parity = turretParam.Parity;
//                SerialPort.StopBits = turretParam.StopBits;
//                SerialPort.RtsEnable = turretParam.RtsEnable;
//                SerialPort.PortName = turretParam.PortName;
//                SerialPort.Open();

//                ClearError();
//                if (GetCurPosIndex() == -1)
//                {
//                    SerialPort.Close();
//                    return false;
//                }

//                return SerialPort.IsOpen;
//            }
//            catch (Exception ex)
//            {
//                string log = ex.Message.ToString();
//                //LogServiceHelper.Error(log);
//                return false;
//            }
//        }

//        /// <summary>
//        /// 断开连接
//        /// </summary>
//        public void Disconnect()
//        {
//            if (SerialPort != null)
//            {
//                if (SerialPort.IsOpen)
//                    SerialPort.Close();

//            }
//        }

//        /// <summary>
//        /// 切换转塔的物镜
//        /// </summary>
//        /// <param name="lensID">物镜ID</param>
//        /// <returns></returns>
//        public bool ExchangeLens(string lensID)
//        {
//            bool bRet = false;
//            if (this.turretParam != null)
//            {
//                var lens = turretParam.ListLensInfo.FirstOrDefault(a => a.Enable && a.LensID == lensID);
//                if (lens != null)
//                {
//                    bRet = this.ExchangePos(lens.LensIndex);
//                }
//            }

//            return bRet;
//        }

//        /// <summary>
//        /// 转塔移动到指定位置
//        /// </summary>
//        /// <param name="lensIndex">范围1-5，转塔范围A-E，对应关系1-A，2-B，</param>
//        /// <returns></returns>
//        public bool ExchangePos(int lensIndex)
//        {
//            int retryCount = 10;
//            do
//            {
//                MessageBox.Show($"当前为第{retryCount}次设置转塔");
//                if (retryCount != 10)
//                {
//                    Thread.Sleep(1000);
//                    MessageBox.Show($"开始重连转塔");
//                    Connect();
//                }
//                retryCount--;
//                if (lensIndex < 1 || lensIndex > 5)
//                {
//                    MessageBox.Show($"{lensIndex} isn't in range 1 to 5");
//                    return false;
//                }

//                if (!CheckEquipmentSafety())
//                {
//                    MessageBox.Show($"系统不安全状态");
//                    return false;
//                }
//                ;
//                SerialPort.DiscardInBuffer();
//                string tempcom = string.Empty;
//                if (lensIndex == 1)
//                    tempcom = MoveACom;
//                else if (lensIndex == 2)
//                    tempcom = MoveBCom;
//                else if (lensIndex == 3)
//                    tempcom = MoveCCom;
//                else if (lensIndex == 4)
//                    tempcom = MoveDCom;
//                else if (lensIndex == 5)
//                    tempcom = MoveECom;
//                SerialPort.WriteLine(tempcom);
//                int i = 0;
//                while (SerialPort.BytesToWrite == 0 && i < 5)
//                {
//                    System.Threading.Thread.Sleep(50);
//                    i++;
//                }
//                string strBuffer = SerialPort.ReadExisting();
//                MessageBox.Show($"转塔回复：{strBuffer}");
//                if (strBuffer.Contains(strNG))
//                {
//                    continue;
//                }
//                bool isRotating = true;
//                while (isRotating)
//                {
//                    SerialPort.DiscardInBuffer();
//                    SerialPort.WriteLine(StatusCom);
//                    int k = 0;
//                    while (SerialPort.BytesToWrite == 0 && k < 5)
//                    {
//                        System.Threading.Thread.Sleep(50);
//                        k++;
//                    }
//                    strBuffer = SerialPort.ReadExisting();
//                    MessageBox.Show($"转塔回复：{strBuffer}");
//                    if (string.IsNullOrEmpty(strBuffer) || strBuffer.Contains(strNG))
//                    {
//                        continue;
//                    }
//                    ;
//                    int rotating = int.Parse(strBuffer[3].ToString());
//                    isRotating = rotating == 1;
//                    System.Threading.Thread.Sleep(100);
//                }
//                var lensInfo = GetLensInfo(lensIndex);
//                if (lensInfo != null)
//                    mUpdataTurretPosIndex?.Invoke(this, lensInfo.LensID);
//                return true;
//            } while (retryCount != 0);
//            MessageBox.Show($"设置转塔失败，总的重试次数为{10}");
//            return false;
//        }

//        /// <summary>
//        /// 停止移动
//        /// </summary>
//        public void Stop()
//        {
//            if (SerialPort == null || !SerialPort.IsOpen)
//                return;
//            SerialPort.WriteLine(StopCom);
//        }

//        /// <summary>
//        /// 获取转塔当前的物镜信息
//        /// </summary>
//        /// <returns>当前物镜信息，为null表示读取错误或者转塔正在旋转</returns>
//        public TurretLensInfo GetCurrentLens()
//        {
//            var lensIndex = this.GetCurPosIndex();
//            return this.GetLensInfo(lensIndex);
//        }

//        /// <summary>
//        /// 通过LensIndex获取TurretLensInfo
//        /// </summary>
//        /// <param name="LengIndex"></param>
//        /// <returns></returns>
//        public TurretLensInfo GetLensInfo(int lensIndex)
//        {
//            TurretLensInfo lens = null;
//            if (lensIndex > 0 && this.turretParam != null)
//            {
//                lens = this.turretParam.ListLensInfo.FirstOrDefault(s => s.Enable && s.LensIndex == lensIndex);
//            }
//            return lens;
//        }

//        /// <summary>
//        /// 获取转塔当前位置编号
//        /// </summary>
//        /// <returns>-1,读取错误，0表示正在旋转</returns>
//        public int GetCurPosIndex()
//        {
//            if (SerialPort == null || !SerialPort.IsOpen)
//                return -1;
//            int retryCount = 10;
//            do
//            {
//                string strBuffer = string.Empty;
//                SerialPort.DiscardInBuffer();
//                SerialPort.WriteLine(StatusCom);
//                int i = 0;
//                while (SerialPort.BytesToWrite == 0 && i < 5)
//                {
//                    System.Threading.Thread.Sleep(100);
//                    i++;
//                }
//                strBuffer = SerialPort.ReadExisting();
//                retryCount--;
//                if (string.IsNullOrEmpty(strBuffer) || strBuffer.Contains(strNG))
//                {
//                    continue;
//                }
//                try
//                {
//                    int rotating = int.Parse(strBuffer[3].ToString());
//                    if (rotating == 1) return 0;
//                    int index = int.Parse(strBuffer[strBuffer.Length - 3].ToString());
//                    var lensInfo = GetLensInfo(index);
//                    if (lensInfo != null)
//                        mUpdataTurretPosIndex?.Invoke(this, lensInfo.LensID);
//                    return index;
//                }
//                catch (Exception ex)
//                {
//                    if (retryCount != 0)
//                    {
//                        System.Threading.Thread.Sleep(100);
//                    }
//                    MessageBox.Show($"获取当前倍镜位置第{retryCount + 1}次失败 strBuffer :{strBuffer}");
//                    continue;
//                }

//            } while (retryCount != 0);

//            return -1;
//        }


//        /// <summary>
//        /// 清除错误
//        /// </summary>
//        public bool ClearError()
//        {
//            if (SerialPort == null || !SerialPort.IsOpen)
//                return false;
//            int retryCount = 3;
//            do
//            {
//                retryCount--;
//                string strBuffer = string.Empty;
//                SerialPort.DiscardInBuffer();
//                SerialPort.WriteLine(ClearErrorCom);
//                int i = 0;
//                while (SerialPort.BytesToWrite == 0 && i < 5)
//                {
//                    System.Threading.Thread.Sleep(100);
//                    i++;
//                }
//                strBuffer = SerialPort.ReadExisting();

//                if (strBuffer.Contains(strOK))
//                {
//                    return true;
//                }



//            } while (retryCount != 0);

//            return false;
//        }


//        public bool Reconnect(string newPortName)
//        {
//            try
//            {
//                turretParam.PortName = newPortName;
//                if (IsConnected) return true;
//                if (null == turretParam.PortName)
//                    return false;
//                turretParam.PortName = turretParam.PortName.ToUpper();
//                string[] names = SerialPort.GetPortNames();
//                if (names == null || names.Length < 1 || null == names.FirstOrDefault((item) => { return item == turretParam.PortName; })) return false;
//                if (null != SerialPort && SerialPort.IsOpen && SerialPort.PortName == turretParam.PortName) return true;
//                if (null != SerialPort)
//                {
//                    SerialPort.Close();
//                    SerialPort.Dispose();
//                }
//                SerialPort = new SerialPort();
//                SerialPort.BaudRate = turretParam.BaudRate;
//                SerialPort.DataBits = turretParam.DataBits;
//                SerialPort.Parity = turretParam.Parity;
//                SerialPort.StopBits = turretParam.StopBits;
//                SerialPort.RtsEnable = turretParam.RtsEnable;
//                SerialPort.PortName = turretParam.PortName;
//                SerialPort.Open();
//                if (GetCurPosIndex() == -1)
//                {
//                    return false;
//                }
//            }
//            catch (Exception ex)
//            {
//                string log = ex.Message.ToString();
//                MessageBox.Show(log);
//                return false;
//            }

//            return SerialPort.IsOpen;
//        }

//        public bool WithdrawLens()
//        {
//            return true;
//        }
//        #endregion 公有函数

//        #region 私有变量

//        //命令必须加回车符
//        private const string MoveACom = "RWRMVA\r\n";
//        private const string MoveBCom = "RWRMVB\r\n";
//        private const string MoveCCom = "RWRMVC\r\n";
//        private const string MoveDCom = "RWRMVD\r\n";
//        private const string MoveECom = "RWRMVE\r\n";
//        private const string StopCom = "RWRSTP\r\n";
//        private const string StatusCom = "RRDSTU\r\n";
//        private const string ClearErrorCom = "RWRRST\r\n";
//        private const string strOK = "ROK";
//        private const string strNG = "RNG";
//        #endregion 私有变量
//    }
//}
