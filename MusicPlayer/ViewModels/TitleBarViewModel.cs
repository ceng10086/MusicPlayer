using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using MusicPlayer.Core.Services;
using MusicPlayer.Services;

namespace MusicPlayer.ViewModels
{
    /// <summary>
    /// 标题栏视图模型 - 负责窗口控制相关逻辑
    /// 使用MusicPlayer.Core.Services.IMessagingService与其他ViewModel进行通信
    /// </summary>
    public class TitleBarViewModel : INotifyPropertyChanged
    {
        private readonly IMessagingService _messagingService;
        private string _title = "Music Player";
        private string _maximizeButtonIcon = "&#xE922;";

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// 窗口标题
        /// </summary>
        public string Title
        {
            get => _title;
            set
            {
                if (_title != value)
                {
                    _title = value;
                    OnPropertyChanged(nameof(Title));
                }
            }
        }

        /// <summary>
        /// 最大化按钮图标（根据窗口状态动态变化）
        /// </summary>
        public string MaximizeButtonIcon
        {
            get => _maximizeButtonIcon;
            set
            {
                if (_maximizeButtonIcon != value)
                {
                    _maximizeButtonIcon = value;
                    OnPropertyChanged(nameof(MaximizeButtonIcon));
                }
            }
        }

        /// <summary>
        /// 关闭窗口命令
        /// </summary>
        public ICommand CloseWindowCommand { get; }

        /// <summary>
        /// 最小化窗口命令
        /// </summary>
        public ICommand MinimizeWindowCommand { get; }

        /// <summary>
        /// 最大化/还原窗口命令
        /// </summary>
        public ICommand MaximizeRestoreWindowCommand { get; }
        
        /// <summary>
        /// 最大化/还原窗口命令（用于XAML绑定的别名）
        /// </summary>
        public ICommand MaximizeOrRestoreCommand => MaximizeRestoreWindowCommand;

        public TitleBarViewModel(IMessagingService messagingService)
        {
            _messagingService = messagingService;
            
            CloseWindowCommand = new RelayCommand(ExecuteCloseWindow);
            MinimizeWindowCommand = new RelayCommand(ExecuteMinimizeWindow);
            MaximizeRestoreWindowCommand = new RelayCommand(ExecuteMaximizeRestoreWindow);
            
            // 注册窗口状态变化消息处理器，用于更新最大化按钮图标
            _messagingService.Register<Services.WindowStateChangedMessage>(this, (r, m) =>
            {
                UpdateMaximizeButtonIcon(m.Value);
            });
        }

        /// <summary>
        /// 执行关闭窗口操作
        /// </summary>
        private void ExecuteCloseWindow()
        {
            _messagingService.Send(new CloseWindowMessage());
        }

        /// <summary>
        /// 执行最小化窗口操作
        /// </summary>
        private void ExecuteMinimizeWindow()
        {
            _messagingService.Send(new MinimizeWindowMessage());
        }

        /// <summary>
        /// 执行最大化/还原窗口操作
        /// </summary>
        private void ExecuteMaximizeRestoreWindow()
        {
            _messagingService.Send(new ToggleMaximizeWindowMessage());
        }

        /// <summary>
        /// 根据窗口状态更新最大化按钮图标
        /// </summary>
        /// <param name="windowState">窗口状态</param>
        private void UpdateMaximizeButtonIcon(System.Windows.WindowState windowState)
        {
            switch (windowState)
            {
                case System.Windows.WindowState.Maximized:
                    // 还原图标（还原窗口）
                    MaximizeButtonIcon = "&#xE923;";
                    break;
                case System.Windows.WindowState.Normal:
                default:
                    // 最大化图标
                    MaximizeButtonIcon = "&#xE922;";
                    break;
            }
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

   
}