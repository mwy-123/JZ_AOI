using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;


namespace JZNB.AOI.Service.EFEM
{
    public interface IEfemService
    {
       /// <summary>
       /// 是否连接
       /// </summary>
        public bool IsConnected { get; }

        /// <summary>
        /// 从LoadPort取料
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="loadPort">上料器</param>
        /// <param name="slot">槽号</param>
        /// <returns>true:成功，false:失败</returns>
        bool PickFromLoadPort(eARM arm, eLoadPort loadPort, string slot);

        /// <summary>
        /// 从寻边器取料
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">槽号</param>
        /// <returns>true:成功，false:失败</returns>
        bool PickFromAligner(eARM arm, string slot = "1");

        /// <summary>
        /// 从翻转台取料
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">槽号</param>
        /// <returns>true:成功，false:失败</returns>
        bool PickFromFlipper(eARM arm, string slot = "1");

        /// <summary>
        /// 从Stage取料
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">槽号</param>
        /// <returns>true:成功，false:失败</returns>
        bool PickFromStage(eARM arm, string slot = "1");

        /// <summary>
        /// 放料到上料器
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="loadPort">上料器</param>
        /// <param name="slot">槽号</param>
        /// <returns>true:成功，false:失败</returns>
        bool PlaceToLoadPort(eARM arm, eLoadPort loadPort, string slot);

        /// <summary>
        /// 放料到寻边器
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">槽号</param>
        /// <returns>true:成功，false:失败</returns>
        bool PlaceToAligner(eARM arm, string slot = "1");

        /// <summary>
        /// 放料到翻转台
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">槽号</param>
        /// <returns>true:成功，false:失败</returns>
        bool PlaceToFlipper(eARM arm, string slot = "1");

        /// <summary>
        /// 放料到Stage
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">槽号</param>
        /// <returns>true:成功，false:失败</returns>
        bool PlaceToStage(eARM arm, string slot = "1");

        /// <summary>
        /// 上锁上料器
        /// </summary>
        /// <param name="loadPort">上料器</param>
        /// <returns>true:成功，false:失败</returns>
        bool Lock(eLoadPort loadPort);

        /// <summary>
        /// 松开上料器
        /// </summary>
        /// <param name="loadPort">上料器</param>
        /// <returns>true:成功，false:失败</returns>
        bool Unlock(eLoadPort loadPort);

        /// <summary>
        /// 停靠上料器
        /// </summary>
        /// <param name="loadPort">上料器</param>
        /// <returns>true:成功，false:失败</returns>
        bool Dock(eLoadPort loadPort);

        /// <summary>
        /// 离开上料器
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        bool Undock(eLoadPort loadPort);

        /// <summary>
        /// 开门
        /// </summary>
        /// <param name="loadPort">上料器</param>
        /// <returns>true:成功，false:失败</returns>
        bool OpenLoadPort(eLoadPort loadPort);


        /// <summary>
        /// 关门
        /// </summary>
        /// <param name="loadPort">上料器</param>
        /// <returns>true:成功，false:失败</returns>
        bool CloseLoadPort(eLoadPort loadPort);

        /// <summary>
        /// 获取工位有料信息
        /// </summary>
        /// <param name="ARM1Present">手臂1上是否有料</param>
        /// <param name="ARM2Present">手臂2上是否有料</param>
        /// <param name="AlignerPresent">寻边器上是否有料</param>
        /// <returns>true:成功，false:失败</returns>
        bool TrackState(out bool ARM1Present,out bool ARM2Present,out bool AlignerPresent);

        /// <summary>
        /// 获取Mapping信息
        /// </summary>
        /// <param name="loadPort">上料器</param>
        /// <param name="mapping">Mapping信息</param>
        /// <returns>true:成功，false:失败</returns>
        bool GetMapping(eLoadPort loadPort, out string mapping);

        /// <summary>
        /// 获取料盒号
        /// </summary>
        /// <param name="loadPort">上料器</param>
        /// <param name="carrierID">料盒号</param>
        /// <returns>true:成功，false:失败</returns>
        bool GetCarrierID(eLoadPort loadPort, out string carrierID);

        /// <summary>
        /// 连接EFEM
        /// </summary>
        /// <param name="ip">IP</param>
        /// <param name="port">端口号</param>
        void Connect(string ip,int port);

        /// <summary>
        /// 断开EFEM
        /// </summary>
        void Disconnect();

        /// <summary>
        /// 发送命令
        /// </summary>
        /// <param name="cmd">命令</param>
        /// <returns></returns>
        bool SendCommand(string cmd);

        /// <summary>
        /// 所有EFEM部件归零
        /// </summary>
        /// <returns></returns>
        bool HomeAll();

        /// <summary>
        /// 执行寻边
        /// </summary>
        /// <returns></returns>
        bool Align();

        /// <summary>
        /// 设置寻边后偏移角度
        /// </summary>
        /// <param name="angle"></param>
        /// <returns></returns>
        bool SetAlignAngle(double angle);

        /// <summary>
        /// 清除错误
        /// </summary>
        /// <returns></returns>
        bool ClearError();

        /// <summary>
        /// 设置模式
        /// </summary>
        /// <param name="loadPort"></param>
        /// <param name="mode"></param>
        /// <returns></returns>
        bool SetMode(eLoadPort loadPort, eEFEMMode mode);

        /// <summary>
        /// 设置塔灯状态
        /// </summary>
        /// <param name="ledType">灯</param>
        /// <param name="state">状态</param>
        /// <returns></returns>
        bool SetTowerLed(eTowerLed ledType, eLedState state);

        /// <summary>
        /// 设置Buzzer状态
        /// </summary>
        /// <param name="state">状态</param>
        /// <returns></returns>
        bool SetBuzzer(eBuzzerState state);


    }
}
