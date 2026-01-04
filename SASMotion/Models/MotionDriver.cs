using System;
using System.Text;
using ftcoreimccs; // 引用厂家驱动

namespace SASMotion.Models
{
    /// <summary>
    /// 运动控制核心驱动类
    /// 负责所有与底层 DLL 的直接交互
    /// </summary>
    public class MotionDriver
    {
        // 核心句柄 (Handle)，这是连接成功的凭证
        private ulong _handle = 0;

        // 记录连接状态
        public bool IsConnected { get; private set; } = false;

        /// <summary>
        /// 连接控制器
        /// </summary>
        /// <param name="portName">串口号 (如 COM3) 或 IP地址</param>
        /// <param name="baudRate">波特率 (默认 115200)</param>
        /// <returns>是否连接成功</returns>
        public bool Connect(string portName, int baudRate = 115200)
        {
            if (IsConnected) return true;

            int ret = ftcoreimc.fti_open_imc(portName, baudRate, out _handle);

            if (ret == ftcoreimc.FT_SUCCESS)
            {
                IsConnected = true;
                return true;
            }
            else
            {
                // 连接失败，_handle 会是无效值
                IsConnected = false;
                // 这里可以记录日志，暂时先不抛出异常，返回 false 让界面处理
                return false;
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Disconnect()
        {
            if (IsConnected)
            {
                ftcoreimc.fti_close(_handle);
                IsConnected = false;
                _handle = 0;
            }
        }

        /// <summary>
        /// 相对移动 (让某个轴走多少距离)
        /// </summary>
        /// <param name="axisIndex">轴号 (1-6)</param>
        /// <param name="distance">距离 (mm)</param>
        public void MoveAxisRelative(int axisIndex, double distance)
        {
            CheckConnection();

            // 把数字 1 转换成字符串 "01"
            string axisStr = axisIndex.ToString("D2");

            int ret = ftcoreimc.fti_single_move(_handle, axisStr, (float)distance);

            if (ret != ftcoreimc.FT_SUCCESS)
            {
                throw new Exception($"轴 {axisStr} 移动失败，错误码: {ret}");
            }
        }

        /// <summary>
        /// 获取当前位置
        /// </summary>
        /// <param name="axisIndex">轴号 (1-6)</param>
        /// <returns>位置 (mm)</returns>
        public double GetPosition(int axisIndex)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");

            float pos = 0;
            int ret = ftcoreimc.fti_single_getpos(_handle, axisStr, out pos);

            if (ret != ftcoreimc.FT_SUCCESS)
            {
                // 读取失败通常不抛异常，而是返回一个特殊值或记录日志
                // 这里为了简化，暂时返回 0
                return 0.0;
            }

            return (double)pos;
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

        /// <summary>
        /// 停止所有运动 (急停用)
        /// </summary>
        public void StopAll()
        {
            if (!IsConnected) return;

            // 循环停止 6 个轴
            for (int i = 1; i <= 6; i++)
            {
                string axisStr = i.ToString("D2");
                ftcoreimc.fti_single_stop(_handle, axisStr);
            }
        }

        // 内部辅助：检查连接状态
        private void CheckConnection()
        {
            if (!IsConnected)
            {
                throw new Exception("设备未连接！请先执行连接操作。");
            }
        }
    }
}
// 这个类封装了与 ftcoreimccs.dll 的交互，提供了连接、断开、移动、获取位置等基本功能。
// 这样，界面层只需要调用 MotionDriver 的方法，而不需要直接与底层 DLL 打交道，简化了代码结构。
