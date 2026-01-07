using System;
using System.Text;
using ftcoreimccs; // 引用厂家提供的底层驱动库

namespace SASMotion.Models
{
    public class MotionDriver
    {
        private ulong _handle = 0;
        public bool IsConnected { get; private set; } = false;

        // --- 连接/断开 ---
        public bool Connect(string portName, int baudRate = 115200)
        {
            if (IsConnected) return true;
            int ret = ftcoreimc.fti_open_imc(portName, baudRate, out _handle);
            if (ret == ftcoreimc.FT_SUCCESS)
            {
                IsConnected = true;
                return true;
            }
            IsConnected = false;
            _handle = 0;
            return false;
        }

        public void Disconnect()
        {
            if (IsConnected)
            {
                ftcoreimc.fti_close(_handle);
                IsConnected = false;
                _handle = 0;
            }
        }

        // --- 运动控制 ---
        public void MoveAxisRelative(int axisIndex, double distance)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");
            int ret = ftcoreimc.fti_single_move(_handle, axisStr, (float)distance);
            if (ret != ftcoreimc.FT_SUCCESS) throw new Exception($"移动失败: {ret}");
        }

        public void StopAll()
        {
            if (!IsConnected) return;
            for (int i = 1; i <= 6; i++)
            {
                ftcoreimc.fti_single_stop(_handle, i.ToString("D2"));
            }
        }

        public double GetPosition(int axisIndex)
        {
            CheckConnection();
            float pos = 0;
            int ret = ftcoreimc.fti_single_getpos(_handle, axisIndex.ToString("D2"), out pos);
            return (ret == ftcoreimc.FT_SUCCESS) ? (double)pos : 0.0;
        }

        // --- ★★★ 新增：参数读写核心功能 ★★★ ---

        /// <summary>
        /// 写入参数 (细分、螺距、加速、减速)
        /// </summary>
        public void SetAxisParam(int axisIndex, int div, float pitch, ushort accel, ushort decel)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");

            int r1 = ftcoreimc.fti_set_div(_handle, axisStr, div);
            int r2 = ftcoreimc.fti_set_pitch(_handle, axisStr, pitch);
            int r3 = ftcoreimc.fti_set_accel(_handle, axisStr, accel);
            int r4 = ftcoreimc.fti_set_decel(_handle, axisStr, decel);

            if (r1 != 0 || r2 != 0 || r3 != 0 || r4 != 0)
                throw new Exception($"轴{axisStr} 参数写入失败，请检查连接");
        }

        /// <summary>
        /// 读取参数
        /// </summary>
        public (int div, float pitch, ushort accel, ushort decel) GetAxisParam(int axisIndex)
        {
            CheckConnection();
            string axisStr = axisIndex.ToString("D2");

            int div; float pitch; ushort accel, decel;

            ftcoreimc.fti_get_div(_handle, axisStr, out div);
            ftcoreimc.fti_get_pitch(_handle, axisStr, out pitch);
            ftcoreimc.fti_get_accel(_handle, axisStr, out accel);
            ftcoreimc.fti_get_decel(_handle, axisStr, out decel);

            return (div, pitch, accel, decel);
        }

        /// <summary>
        /// 永久保存参数到 Flash
        /// </summary>
        public void SaveParamToFlash(int axisIndex)
        {
            CheckConnection();
            ftcoreimc.fti_save_params_permanently(_handle, axisIndex.ToString("D2"));
        }

        private void CheckConnection()
        {
            if (!IsConnected) throw new Exception("设备未连接");
        }
    }
}