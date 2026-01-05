using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SASMotion.ViewModels
{
    // 这个类负责通知界面："嘿，数据变了，请刷新显示！"
    public class NotificationObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        // 供子类调用的方法，用来触发通知
        protected void RaisePropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
