using SASMotion.Models;
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace SASMotion.ViewModels
{
    // 行数据模型
    public class AxisParamItem : NotificationObject
    {
        public int AxisIndex { get; set; } // 1, 2...
        public string AxisName { get; set; } = string.Empty; // "01", "02"...

        // 单位下拉框
        //public ObservableCollection<string> UnitOptions { get; } = new ObservableCollection<string> { "mm" };
        
        // 单位：初始为空，读取后变为 mm
        private string _selectedUnit = "";
        public string SelectedUnit
        {
            get => _selectedUnit;
            set => SetProperty(ref _selectedUnit, value);
        }

        // 细分
        private int _subdivision;
        public int Subdivision
        {
            get => _subdivision;
            set => SetProperty(ref _subdivision, value);
        }

        // 螺距
        private float _pitch;
        public float Pitch
        {
            get => _pitch;
            set => SetProperty(ref _pitch, value);
        }

        // 加速系数
        private ushort _accel;
        public ushort Accel
        {
            get => _accel;
            set => SetProperty(ref _accel, value);
        }

        // 减速系数
        private ushort _decel;
        public ushort Decel
        {
            get => _decel;
            set => SetProperty(ref _decel, value);
        }
    }

    // 窗口 ViewModel
    public class ParameterSettingViewModel : NotificationObject
    {
        private readonly MotionDriver _driver;
        public Action? RequestClose; // 这里的关闭现在主要交给窗口右上角的X

        public ObservableCollection<AxisParamItem> AxisParams { get; set; }

        public ICommand ReadCommand { get; }
        public ICommand SetCommand { get; }

        public ParameterSettingViewModel(MotionDriver driver)
        {
            _driver = driver;
            AxisParams = new ObservableCollection<AxisParamItem>();

            // 初始化 6 行，命名为 01 - 06
            for (int i = 1; i <= 6; i++)
            {
                AxisParams.Add(new AxisParamItem
                {
                    AxisIndex = i,
                    AxisName = i.ToString("D2"), // "D2" 表示两位数字，补零
                    SelectedUnit = "",
                    Subdivision = 0,
                    Pitch = 0
                });
            }

            ReadCommand = new RelayCommand(obj => ReadAll());
            SetCommand = new RelayCommand(obj => WriteAll());

            // 窗口打开时，自动先读取一次，填充界面
            //if (_driver.IsConnected) ReadAll();
        }

        // 逻辑：读取所有轴参数 -> 界面显示
        private void ReadAll()
        {
            if (!_driver.IsConnected) return;
            try
            {
                foreach (var item in AxisParams)
                {
                    var (div, pitch, acc, dec) = _driver.GetAxisParam(item.AxisIndex);
                    item.Subdivision = div;
                    item.Pitch = pitch;
                    item.Accel = acc;
                    item.Decel = dec;
                    item.SelectedUnit = "mm"; // 目前只有 mm 单位
                }
                // 读取成功可以不弹窗，静默更新即可，体验更好
            }
            catch (Exception ex)
            {
                MessageBox.Show($"读取失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 逻辑：界面显示 -> 写入所有轴参数 -> 保存到Flash
        private void WriteAll()
        {
            if (!_driver.IsConnected) return;
            try
            {
                foreach (var item in AxisParams)
                {
                    _driver.SetAxisParam(item.AxisIndex, item.Subdivision, item.Pitch, item.Accel, item.Decel);
                    _driver.SaveParamToFlash(item.AxisIndex);
                }
                MessageBox.Show("参数配置已下发并保存！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"设置失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

