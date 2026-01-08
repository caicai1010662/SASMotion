using SASMotion.Models;
using SASMotion.ViewModels.Base;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Diagnostics; // 记得引用这个


namespace SASMotion.ViewModels.Windows
{
    /// <summary>
    /// 【子ViewModel】单个轴的控制逻辑
    /// <para>对应界面上的一行控制卡片</para>
    /// </summary>
    public class AxisControlViewModel : NotificationObject
    {
        private readonly MotionDriver _driver;

        // --- 属性 ---

        public int AxisIndex { get; }      // 1, 2...
        public string AxisName { get; }    // "01", "02"...
        public string Unit { get; set; } = "mm"; // 单位

        // 当前位置 (只读，由MainViewModel更新)
        private double _currentPosition;
        public double CurrentPosition
        {
            get => _currentPosition;
            set => SetProperty(ref _currentPosition, value);
        }

        // 设置速度 (输入框)
        private float _targetSpeed = 1.0f; // 默认速度
        public float TargetSpeed
        {
            get => _targetSpeed;
            set => SetProperty(ref _targetSpeed, value);
        }

        // 目标绝对位置 (输入框)
        private float _targetPosition;
        public float TargetPosition
        {
            get => _targetPosition;
            set => SetProperty(ref _targetPosition, value);
        }

        // --- 命令 ---

        public ICommand MouseDownJogPosCommand { get; } // 按下+
        public ICommand MouseDownJogNegCommand { get; } // 按下-
        public ICommand MouseUpStopCommand { get; }     // 松开(通用)
        public ICommand MoveAbsCommand { get; }         // Go按钮
        public ICommand StopSingleCommand { get; }      // 单轴停止

        // --- 构造函数 ---
        public AxisControlViewModel(MotionDriver driver, int index)
        {
            _driver = driver;
            AxisIndex = index;
            AxisName = index.ToString("D2");

            // 初始化命令
            // 关于点动：工业标准做法是"按下即跑，松开即停"，这比"点击走1秒"更安全、更符合直觉。
            // 这里我们实现标准的点动逻辑。
            MouseDownJogPosCommand = new RelayCommand(obj => StartJog(true));
            MouseDownJogNegCommand = new RelayCommand(obj => StartJog(false));
            MouseUpStopCommand = new RelayCommand(obj => Stop());

            MoveAbsCommand = new RelayCommand(obj => ExecuteMoveAbs());
            StopSingleCommand = new RelayCommand(obj => Stop());
        }

        // --- 业务逻辑 ---

        private void StartJog(bool isPositive)
        {
            if (!_driver.IsConnected) return;
            try
            {
                // 1. 先下发速度
                _driver.SetAxisVelocity(AxisIndex, TargetSpeed);
                // 2. 发送点动指令
                if (isPositive) _driver.JogForward(AxisIndex);
                else _driver.JogBackward(AxisIndex);
            }
            catch (Exception ex)
            { // 把错误写给 VS 看
                Debug.WriteLine($"[发生错误] 时间:{DateTime.Now}, 原因:{ex.Message}");
            }
        }
        /// <summary>
        /// 
        /// </summary>



        private void ExecuteMoveAbs()
        {
            if (!_driver.IsConnected) return;
            try
            {
                // 1. 先下发速度
                _driver.SetAxisVelocity(AxisIndex, TargetSpeed);
                // 2. 发送绝对定位指令
                _driver.MoveAxisAbsolute(AxisIndex, TargetPosition);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"运动失败: {ex.Message}");
            }
        }

        private void Stop()
        {
            if (!_driver.IsConnected) return;
            _driver.StopAxis(AxisIndex);
        }
    }
}
