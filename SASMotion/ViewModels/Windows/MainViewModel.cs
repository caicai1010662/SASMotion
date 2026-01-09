using SASMotion.Models;
using SASMotion.ViewModels.Base;
using SASMotion.ViewModels.Windows;
using SASMotion.Views; // 引用窗口所在的命名空间
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO.Ports;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace SASMotion.ViewModels.Windows
{
    /// <summary>
    /// 【主ViewModel】程序的大脑
    /// <para>职责：管理连接、调度窗口、监控状态。</para>
    /// </summary>
    public class MainViewModel : NotificationObject
    {
        // --- 核心成员 ---
        private readonly MotionDriver _driver;
        private bool _isMonitoring = false; // 后台线程的总开关

        // --- 构造函数 ---
        public MainViewModel()
        {
            _driver = new MotionDriver();

            // 初始化命令
            ConnectCommand = new RelayCommand(obj => ConnectOrDisconnect());
            RefreshPortsCommand = new RelayCommand(obj => ScanPorts());

            // 简单的点动命令
            //JogForwardCommand = new RelayCommand(obj => JogAxis(1, true));
            //JogBackwardCommand = new RelayCommand(obj => JogAxis(1, false));
            StopCommand = new RelayCommand(obj => StopAxis(1));

            // ★★★ 初始化 6 个轴的 ViewModel ★★★
            Axes = new ObservableCollection<AxisControlViewModel>();
            for (int i = 1; i <= 6; i++)
            {
                //Axes.Add(new AxisControlViewModel(_driver, i));
                // 1. 创建轴对象
                var axis = new AxisControlViewModel(_driver, i);

                // 2. ★★★ 根据轴号，分别配置"户口信息" ★★★
                switch (i)
                {
                    case 1: // 轴 01: [-180, +180] 度
                        axis.MinLimit = -180;
                        axis.MaxLimit = 180;
                        axis.Unit = "°";
                        break;

                    case 2: // 轴 02: [0, 200] mm
                        axis.MinLimit = 0;
                        axis.MaxLimit = 200;
                        axis.Unit = "mm";
                        break;

                    case 3: // 轴 03: [0, 200] mm
                        axis.MinLimit = 0;
                        axis.MaxLimit = 200;
                        axis.Unit = "mm";
                        break;

                    case 4: // 轴 04: [0, 75] mm
                        axis.MinLimit = 0;
                        axis.MaxLimit = 75;
                        axis.Unit = "mm";
                        break;

                    case 5: // 轴 05: [0, 90] 度
                        axis.MinLimit = 0;
                        axis.MaxLimit = 90;
                        axis.Unit = "°";
                        break;

                    case 6: // 轴 06: [0, 50] mm
                        axis.MinLimit = 0;
                        axis.MaxLimit = 50;
                        axis.Unit = "mm";
                        break;
                }

                // 3. 加入列表
                Axes.Add(axis);
            }

            // 软件启动时，先扫一遍串口
            ScanPorts();
            BaudRate = 115200;
        }

        #region 界面属性 (Binding用)

        // 串口列表
        public ObservableCollection<string> PortList { get; set; } = new ObservableCollection<string>();
        // 波特率列表
        public ObservableCollection<int> BaudRateList { get; set; } = new ObservableCollection<int> { 9600, 19200, 38400, 57600, 115200 };

        private string _portName = "";
        public string PortName
        {
            get => _portName;
            set => SetProperty(ref _portName, value);
        }

        private int _baudRate;
        public int BaudRate
        {
            get => _baudRate;
            set => SetProperty(ref _baudRate, value);
        }

        private bool _isConnected;
        public bool IsConnected
        {
            get => _isConnected;
            set
            {
                if (SetProperty(ref _isConnected, value))
                {
                    // 连接状态变了，按钮文字也要跟着变
                    RaisePropertyChanged(nameof(ConnectButtonText));
                }
            }
        }
        public string ConnectButtonText => IsConnected ? "断开设备" : "连接设备";

        // ★★★ 自动刷新开关 ★★★
        private bool _isAutoRefresh = true;
        public bool IsAutoRefresh
        {
            get => _isAutoRefresh;
            set => SetProperty(ref _isAutoRefresh, value);
        }

        // ★★★ 刷新间隔 (ms) ★★★
        private int _refreshInterval = 100;
        public int RefreshInterval
        {
            get => _refreshInterval;
            set => SetProperty(ref _refreshInterval, value);
        }

        // 底部状态栏消息
        private string _statusMessage = "系统就绪";
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        // 第1轴位置 (绑定到主界面大数字)
        private double _axis1Pos;
        public double Axis1Pos
        {
            get => _axis1Pos;
            set => SetProperty(ref _axis1Pos, value);
        }

        // ★★★ 新增：6轴战队 ★★★
        public ObservableCollection<AxisControlViewModel> Axes { get; set; }

        #endregion

        #region 命令定义

        public ICommand ConnectCommand { get; }
        public ICommand RefreshPortsCommand { get; }
        //public ICommand JogForwardCommand { get; }
        //public ICommand JogBackwardCommand { get; }
        public ICommand StopCommand { get; }

        #endregion

        #region 业务逻辑

        /// <summary>
        /// 扫描串口
        /// </summary>
        private void ScanPorts()
        {
            string[] ports = SerialPort.GetPortNames();
            PortList.Clear();
            foreach (var p in ports.OrderBy(x => x)) PortList.Add(p);

            if (PortList.Count > 0)
            {
                if (string.IsNullOrEmpty(PortName) || !PortList.Contains(PortName))
                    PortName = PortList[0];
            }
        }

        /// <summary>
        /// 连接/断开 核心逻辑
        /// </summary>
        private void ConnectOrDisconnect()
        {
            if (IsConnected)
            {
                // === 断开流程 ===
                _isMonitoring = false; // 1. 关掉监控线程
                _driver.Disconnect();  // 2. 断开物理连接
                IsConnected = false;   // 3. 更新状态
                StatusMessage = "已断开连接";
            }
            else
            {
                // === 连接流程 ===
                if (string.IsNullOrEmpty(PortName)) return;

                try
                {
                    bool success = _driver.Connect(PortName, BaudRate);
                    if (success)
                    {
                        IsConnected = true;
                        StatusMessage = $"已连接到 {PortName}";

                        // ★ 1. 弹出参数设置窗口 (在 UI 线程执行)
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            var paramVM = new ParameterSettingViewModel(_driver);
                            var paramWindow = new ParameterWindow();
                            paramWindow.DataContext = paramVM;
                            paramWindow.Owner = Application.Current.MainWindow; // 居中显示
                            paramWindow.ShowDialog(); // 模态显示 (阻塞直到关闭)
                        });

                        // ★ 2. 窗口关闭后，开启后台监控
                        StartMonitoring();
                    }
                    else
                    {
                        StatusMessage = "连接失败，请检查串口是否被占用";
                    }
                }
                catch (Exception ex)
                {
                    StatusMessage = $"连接异常: {ex.Message}";
                }
            }
        }

        /// <summary>
        /// 后台监控线程 (狂刷数据引擎)
        /// </summary>
        private void StartMonitoring()
        {
            _isMonitoring = true;

            // 开启一个后台 Task
            Task.Run(async () =>
            {
                while (_isMonitoring && IsConnected)
                {
                    // 1. 如果开关没开，就休息
                    if (!IsAutoRefresh)
                    {
                        await Task.Delay(200);
                        continue;
                    }

                    // 2. 获取安全延时 (最小 10ms)
                    int delay = RefreshInterval < 10 ? 10 : RefreshInterval;

                    try
                    {
                        // ★★★ 核心升级：遍历更新 6 个轴的位置 ★★★
                        foreach (var axis in Axes)
                        {
                            double pos = _driver.GetPosition(axis.AxisIndex);
                            axis.CurrentPosition = pos; // 更新子VM，界面会自动变
                        }

                        // 同时更新第1轴到主显示 (保留原逻辑)
                        Axis1Pos = Axes[0].CurrentPosition;
                    }
                    catch
                    {
                        // 忽略偶发的通信错误
                    }

                    // 5. 动态等待
                    await Task.Delay(delay);
                }
            });
        }

        ///// <summary>
        ///// 点动逻辑
        ///// </summary>
        //private void JogAxis(int axisIndex, bool isForward)
        //{
        //    if (!IsConnected) return;
        //    double dist = isForward ? 5.0 : -5.0; // 模拟每次动 5mm
        //    try
        //    {
        //        _driver.MoveAxisRelative(axisIndex, dist);
        //    }
        //    catch (Exception ex)
        //    {
        //        StatusMessage = $"移动失败: {ex.Message}";
        //    }
        //}


        /// <summary>
        /// 停止逻辑
        /// </summary>
        private void StopAxis(int _)
        {
            if (!IsConnected) return;
            _driver.StopAll();
            StatusMessage = "急停已触发";
        }

        #endregion
    }
}

