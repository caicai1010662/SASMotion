using System;
using ftcoreimccs; // 引用厂家提供的底层 DLL

namespace SASMotion.Models
{
    /*
     计划（伪代码，详细）：
     1. 在现有 MotionDriver 类中新增点动与绝对运动相关方法：
        - SetAxisVelocity(axisIndex, velocity)
        - MoveAxisAbsolute(axisIndex, position)
        - JogForward(axisIndex)
        - JogBackward(axisIndex)
     2. 所有方法在调用底层接口前都要调用 CheckConnection() 检查连接。
     3. axisIndex 格式化为两位字符串 axisStr = axisIndex.ToString("D2")
     4. 调用底层接口后，检查返回值是否等于 ftcoreimc.FT_SUCCESS，否则抛出异常（消息包含轴号与操作信息）。
     5. 保持现有方法和代码风格一致（使用中文异常信息，4 空格缩进）。
     6. 如果 StopAxis 已存在则不重复添加（保持原有实现）。
    */

    /// <summary>
    /// 【核心引擎】运动控制驱动类
    /// <para>职责：全权负责与硬件板卡的通信。</para>
    /// <para>地位：整个软件只有这一个 Driver 实例，所有指令都通过它发出。</para>
    /// </summary>
    public class MotionDriver
    {
        // 句柄：相当于"入场券"或者"会话ID"，连上设备后厂家会发给我们
        private ulong _handle = 0;

        /// <summary>
        /// 设备的连接状态（外界只读，内部可改）
        /// </summary>
        public bool IsConnected { get; private set; } = false;

        #region 连接管理

        /// <summary>
        /// 连接设备
        /// </summary>
        /// <returns>true=成功, false=失败</returns>
        public bool Connect(string portName, int baudRate = 115200)
        {
            // 如果已经连上了，直接报喜
            if (IsConnected) return true;

            // 调用底层 API 开门
            int ret = ftcoreimc.fti_open_imc(portName, baudRate, out _handle);

            // 检查是不是成功代码 (FT_SUCCESS 通常是 0)
            if (ret == ftcoreimc.FT_SUCCESS)
            {
                IsConnected = true;
                return true;
            }

            // 失败了要清理门户
            IsConnected = false;
            _handle = 0;
            return false;
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Disconnect()
        {
            if (IsConnected)
            {
                // 告诉硬件我们要退出了。使用 _ = 忽略返回值，因为无论硬件答不答应，我们都要断。
                _ = ftcoreimc.fti_close(_handle);

                IsConnected = false;
                _handle = 0;
            }
        }

        #endregion

        #region 运动指令

        /// <summary>
        /// 相对运动（点动核心）
        /// </summary>
        /// <param name="axisIndex">轴号 1~6</param>
        /// <param name="distance">距离(mm)，正数往正向跑，负数往反向跑</param>
        public void MoveAxisRelative(int axisIndex, double distance)
        {
            CheckConnection(); // 先查票
            string axisStr = axisIndex.ToString("D2"); // 把 1 变成 "01"

            // 发送指令 (强转float是因为底层只吃float)
            int ret = ftcoreimc.fti_single_move(_handle, axisStr, (float)distance);

            if (ret != ftcoreimc.FT_SUCCESS)
                throw new Exception($"移动失败，错误码: {ret}");
        }

        // --- ★★★ 新增：点动与绝对运动支持 ★★★ ---

        /// <summary>
        /// 设置轴的速度
        /// </summary>
        public void SetAxisVelocity(int axisIndex, float velocity)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");
            // 调用底层设置速度接口
            int ret = ftcoreimc.fti_set_vel(_handle, axisStr, velocity);
            if (ret != ftcoreimc.FT_SUCCESS) throw new Exception($"轴{axisStr} 速度设置失败，错误码: {ret}");
        }

        /// <summary>
        /// 绝对运动 (走到指定坐标)
        /// </summary>
        public void MoveAxisAbsolute(int axisIndex, float position)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");
            int ret = ftcoreimc.fti_single_moveabs(_handle, axisStr, position);
            if (ret != ftcoreimc.FT_SUCCESS) throw new Exception($"轴{axisStr} 绝对运动指令失败，错误码: {ret}");
        }

        /// <summary>
        /// 开始向正方向点动 (一直跑，直到叫停)
        /// </summary>
        public void JogForward(int axisIndex)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");
            // jogright 通常代表正向
            int ret = ftcoreimc.fti_single_jogright(_handle, axisStr);
            if (ret != ftcoreimc.FT_SUCCESS) throw new Exception($"轴{axisStr} 正向点动失败，错误码: {ret}");
        }

        /// <summary>
        /// 开始向负方向点动 (一直跑，直到叫停)
        /// </summary>
        public void JogBackward(int axisIndex)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");
            // jogleft 通常代表负向
            int ret = ftcoreimc.fti_single_jogleft(_handle, axisStr);
            if (ret != ftcoreimc.FT_SUCCESS) throw new Exception($"轴{axisStr} 负向点动失败，错误码: {ret}");
        }

        /// <summary>
        /// 单轴停止
        /// </summary>
        public void StopAxis(int axisIndex)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");
            _ = ftcoreimc.fti_single_stop(_handle, axisStr);
        }

        /// <summary>
        /// 紧急停止所有轴
        /// </summary>
        public void StopAll()
        {
            if (!IsConnected) return;
            // 笨办法就是好办法：挨个发一遍停止指令
            for (int i = 1; i <= 6; i++)
            {
                _ = ftcoreimc.fti_single_stop(_handle, i.ToString("D2"));
            }
        }

        #endregion

        #region 数据查询

        /// <summary>
        /// 读取当前轴位置
        /// </summary>
        public double GetPosition(int axisIndex)
        {
            CheckConnection();

            // 直接读取，pos 变量会由底层填满数据
            int ret = ftcoreimc.fti_single_getpos(_handle, axisIndex.ToString("D2"), out float pos);

            return (ret == ftcoreimc.FT_SUCCESS) ? (double)pos : 0.0;
        }

        #endregion

        #region 参数读写 (高级功能)

        /// <summary>
        /// 批量设置参数
        /// </summary>
        public void SetAxisParam(int axisIndex, int div, float pitch, ushort accel, ushort decel)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");

            // 连续发4条指令，只要有一条失败就算失败
            int r1 = ftcoreimc.fti_set_div(_handle, axisStr, div);
            int r2 = ftcoreimc.fti_set_pitch(_handle, axisStr, pitch);
            int r3 = ftcoreimc.fti_set_accel(_handle, axisStr, accel);
            int r4 = ftcoreimc.fti_set_decel(_handle, axisStr, decel);

            if (r1 != 0 || r2 != 0 || r3 != 0 || r4 != 0)
                throw new Exception($"轴{axisStr} 参数写入失败，请检查连接");
        }

        /// <summary>
        /// 批量读取参数 (使用元组返回，C# 7.0+ 语法)
        /// </summary>
        public (int div, float pitch, ushort accel, ushort decel) GetAxisParam(int axisIndex)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");

            // 连续读4次
            _ = ftcoreimc.fti_get_div(_handle, axisStr, out int div);
            _ = ftcoreimc.fti_get_pitch(_handle, axisStr, out float pitch);
            _ = ftcoreimc.fti_get_accel(_handle, axisStr, out ushort accel);
            _ = ftcoreimc.fti_get_decel(_handle, axisStr, out ushort decel);

            return (div, pitch, accel, decel);
        }

        /// <summary>
        /// 烧录参数到 Flash (掉电保存)
        /// </summary>
        public void SaveParamToFlash(int axisIndex)
        {
            CheckConnection();
            _ = ftcoreimc.fti_save_params_permanently(_handle, axisIndex.ToString("D2"));
        }

        #endregion

        // 内部安保方法：没票不让进
        private void CheckConnection()
        {
            if (!IsConnected) throw new Exception("设备未连接");
        }
    }
}

