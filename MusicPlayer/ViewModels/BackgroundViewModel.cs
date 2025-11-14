using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using MusicPlayer.Core.Models;
using MusicPlayer.Core.Services;
using MusicPlayer.Services;

namespace MusicPlayer.ViewModels
{
    /// <summary>
    /// 背景视图模型 - 负责背景效果和壁纸切换逻辑
    /// 使用MusicPlayer.Core.Services.IMessagingService与MainViewModel进行通信
    /// </summary>
    public class BackgroundViewModel : INotifyPropertyChanged
    {
        private readonly IMessagingService _messagingService;
        private Core.Models.Song? _currentSong;
        private double _backgroundBlurRadius = 20.0;

        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// 当前播放的歌曲
        /// </summary>
        public Core.Models.Song? CurrentSong
        {
            get => _currentSong;
            set
            {
                if (_currentSong != value)
                {
                    _currentSong = value;
                    OnPropertyChanged(nameof(CurrentSong));
                }
            }
        }

        /// <summary>
        /// 背景模糊半径
        /// </summary>
        public double BackgroundBlurRadius
        {
            get => _backgroundBlurRadius;
            set
            {
                if (_backgroundBlurRadius != value)
                {
                    _backgroundBlurRadius = value;
                    OnPropertyChanged(nameof(BackgroundBlurRadius));
                }
            }
        }

        /// <summary>
        /// 切换壁纸命令
        /// </summary>
        public ICommand ToggleWallpaperCommand { get; }

        public BackgroundViewModel(IMessagingService messagingService)
        {
            _messagingService = messagingService;
            
            ToggleWallpaperCommand = new RelayCommand(ExecuteToggleWallpaper);
            
            // 注册消息处理器
            RegisterMessageHandlers();
        }

        /// <summary>
        /// 注册消息处理器
        /// </summary>
        private void RegisterMessageHandlers()
        {
            // 当前歌曲变化消息
            _messagingService.Register<CurrentSongChangedMessage>(this, (r, m) =>
            {
                CurrentSong = m.Value;
            });
        }

        /// <summary>
        /// 执行切换壁纸操作
        /// </summary>
        private void ExecuteToggleWallpaper()
        {
            _messagingService.Send(new ToggleWallpaperMessage());
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// 切换壁纸消息
    /// </summary>
    public class ToggleWallpaperMessage { }
}