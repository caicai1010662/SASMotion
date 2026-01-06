using System;
using System.Text;
using ftcoreimccs; // 引用厂家提供的底层驱动库

namespace SASMotion.Models
{
    /// <summary>
    /// 【引擎层】运动控制核心驱动类
    /// ------------------------------------------------
    /// 职责：
    /// 1. 它是全村唯一的"翻译官"，负责把 C# 指令翻译给底层 DLL。
    /// 2. 它管理着与硬件的"通信令牌" (Handle)。
    /// 3. 它负责处理所有脏活累活（类型转换、错误检查）。
    /// </summary>
    public class MotionDriver
    {
        #region 核心字段 (私有变量)

        // 句柄 (Handle)：你可以把它理解为"会话ID"或者"入场券"。
        // 每次连接成功，硬件会给我们发一张券（一个数字）。
        // 以后我们要指挥硬件做事，都必须出示这张券，否则硬件不理我们。
        private ulong _handle = 0;

        #endregion

        #region 公开属性 (外界可以看的状态)

        /// <summary>
        /// 获取当前是否已连接
        /// (注意：private set 表示外界只能读，不能强行修改它，只有本类能修改)
        /// </summary>
        public bool IsConnected { get; private set; } = false;

        #endregion

        #region 连接与断开 (握手逻辑)

        /// <summary>
        /// 连接控制器
        /// </summary>
        /// <param name="portName">串口号 (如 "COM3")</param>
        /// <param name="baudRate">波特率 (通常是 115200)</param>
        /// <returns>成功返回 true，失败返回 false</returns>
        public bool Connect(string portName, int baudRate = 115200)
        {
            // 防呆设计：如果已经连上了，就别再连了，直接返回成功
            if (IsConnected) return true;

            // 调用 DLL 的连接函数
            // 这里的 out _handle 意思是：如果连接成功，DLL 会把句柄填入 _handle 变量里
            int ret = ftcoreimc.fti_open_imc(portName, baudRate, out _handle);

            // FT_SUCCESS 通常等于 0
            if (ret == ftcoreimc.FT_SUCCESS)
            {
                IsConnected = true;
                return true;
            }
            else
            {
                // 连接失败，把状态置空
                IsConnected = false;
                _handle = 0;
                // 这里返回 false，让界面去弹窗报错，底层只负责陈述事实
                return false;
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Disconnect()
        {
            // 只有连着的时候才需要断
            if (IsConnected)
            {
                // 告诉硬件：我要下线了，注销我的句柄
                ftcoreimc.fti_close(_handle);

                // 清理状态
                IsConnected = false;
                _handle = 0;
            }
        }

        #endregion

        #region 运动控制 (核心动作)

        /// <summary>
        /// 相对移动 (让某个轴在当前基础上再走多少距离)
        /// </summary>
        /// <param name="axisIndex">轴号 (1-6)</param>
        /// <param name="distance">距离 (mm)，正数伸长，负数缩短</param>
        public void MoveAxisRelative(int axisIndex, double distance)
        {
            // 1. 先检查有没有资格指挥硬件
            CheckConnection();

            // 2. 格式化轴号
            // 厂家的驱动要求轴号是字符串 "01", "02"... 而不是数字 1, 2
            // "D2" 的意思是：Decimal(十进制) 2位，不足补0。
            // 例如：1 -> "01", 10 -> "10"
            string axisStr = axisIndex.ToString("D2");

            // 3. 发送指令
            // 注意：(float)distance 
            // C# 的小数默认是 double (双精度，很高)，但底层 DLL 只吃 float (单精度)。
            // 必须强制转换一下，这就叫"脏活"。
            int ret = ftcoreimc.fti_single_move(_handle, axisStr, (float)distance);

            // 4. 检查结果
            if (ret != ftcoreimc.FT_SUCCESS)
            {
                // 如果指令发送失败，直接抛出异常，让上层知道出大事了
                throw new Exception($"轴 {axisStr} 移动指令发送失败，错误码: {ret}");
            }
        }

        /// <summary>
        /// 停止所有运动 (用于急停或停止点动)
        /// </summary>
        public void StopAll()
        {
            if (!IsConnected) return;

            // 笨办法但有效：循环 6 次，给每个轴都发一遍停止指令
            for (int i = 1; i <= 6; i++)
            {
                string axisStr = i.ToString("D2");
                ftcoreimc.fti_single_stop(_handle, axisStr);
            }
        }

        /// <summary>
        /// 归零 (回原点)
        /// </summary>
        public void GoHome(int axisIndex)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");
            ftcoreimc.fti_single_home(_handle, axisStr);
        }

        #endregion

        #region 状态查询 (读数据)

        /// <summary>
        /// 获取某个轴的当前位置
        /// </summary>
        /// <param name="axisIndex">轴号 (1-6)</param>
        /// <returns>位置 (mm)</returns>
        public double GetPosition(int axisIndex)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");

            float pos = 0; // 准备一个空盘子接数据

            // out pos：让 DLL 把读到的位置放在盘子里
            int ret = ftcoreimc.fti_single_getpos(_handle, axisStr, out pos);

            if (ret != ftcoreimc.FT_SUCCESS)
            {
                // 读不到数据时，暂时返回 0，也可以选择抛异常
                // 实际项目中可能需要记录日志
                return 0.0;
            }

            return (double)pos; // 把盘子端出去
        }

        #endregion

        #region 内部辅助方法

        /// <summary>
        /// 内部安保人员：检查是否已连接
        /// </summary>
        private void CheckConnection()
        {
            if (!IsConnected)
            {
                throw new Exception("设备未连接！请先点击连接按钮。");
            }
        }

        #endregion
    }
}


