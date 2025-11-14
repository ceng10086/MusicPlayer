using System;
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using MusicPlayer.Core.Services;
using MusicPlayer.Services;

namespace MusicPlayer.ViewModels
{
   

    /// <summary>
    /// 控制栏视图模型 - 负责播放控制相关逻辑
    /// 使用PlayerStateService作为播放状态的唯一可信源，避免数据重复
    /// </summary>
    public class ControlBarViewModel : INotifyPropertyChanged
    {
        private   PlayerStateService _playerStateService;
        private   IMessagingService _messagingService;
        
        private string _currentTimeText = "00:00";
        private string _totalTimeText = "00:00";
        private string _playModeText = "列表循环";

        // 播放状态属性 - 直接绑定到PlayerStateService
        public bool IsPlaying => _playerStateService.IsPlaying;
        public bool IsMuted => _playerStateService.IsMuted;
        
        public float Volume 
        { 
            get => _playerStateService.Volume;
            set => _playerStateService.Volume = value;
        }
        
        public double CurrentPosition 
        { 
            get => _playerStateService.CurrentPosition;
            set => _playerStateService.CurrentPosition = value;
        }
        
        public double MaxPosition => _playerStateService.MaxPosition;
        public Core.Models.Song? CurrentSong => _playerStateService.CurrentSong;
        public MusicPlayer.Core.Services.PlayMode CurrentPlayMode => _playerStateService.CurrentPlayMode;

        public string CurrentTimeText
        {
            get => _currentTimeText;
            set
            {
                _currentTimeText = value;
                OnPropertyChanged(nameof(CurrentTimeText));
            }
        }

        public string TotalTimeText
        {
            get => _totalTimeText;
            set
            {
                _totalTimeText = value;
                OnPropertyChanged(nameof(TotalTimeText));
            }
        }

        /// <summary>
        /// 播放模式文本描述
        /// </summary>
        public string PlayModeText
        {
            get => _playModeText;
            set
            {
                if (_playModeText != value)
                {
                    _playModeText = value;
                    OnPropertyChanged(nameof(PlayModeText));
                }
            }
        }

        // 命令定义
        public ICommand PlayPauseCommand { get; }
        public ICommand StopCommand { get; }
        public ICommand NextCommand { get; }
        public ICommand PreviousCommand { get; }
        public ICommand MuteCommand { get; }
        public ICommand TogglePlayModeCommand { get; }
     

        public ControlBarViewModel(PlayerStateService playerStateService, IMessagingService messagingService)
        {
            _playerStateService = playerStateService;
            _messagingService = messagingService;
            
            // 初始化命令
            PlayPauseCommand = new RelayCommand(ExecutePlayPause);
            StopCommand = new RelayCommand(ExecuteStop);
            NextCommand = new RelayCommand(ExecuteNext);
            PreviousCommand = new RelayCommand(ExecutePrevious);
            MuteCommand = new RelayCommand(ExecuteMute);
            TogglePlayModeCommand = new RelayCommand(ExecuteTogglePlayMode);
          

            // 订阅PlayerStateService的状态变化事件
            _playerStateService.PropertyChanged += OnPlayerStateChanged;

            // 注册消息处理器
            RegisterMessageHandlers();
        }

        /// <summary>
        /// 处理PlayerStateService的状态变化事件
        /// </summary>
        private void OnPlayerStateChanged(object? sender, PropertyChangedEventArgs e)
        {
            // 通知相关属性变化，确保UI更新
            switch (e.PropertyName)
            {
                case nameof(PlayerStateService.IsPlaying):
                    OnPropertyChanged(nameof(IsPlaying));
                    break;
                case nameof(PlayerStateService.IsMuted):
                    OnPropertyChanged(nameof(IsMuted));
                    break;
                case nameof(PlayerStateService.Volume):
                    OnPropertyChanged(nameof(Volume));
                    break;
                case nameof(PlayerStateService.CurrentPosition):
                    OnPropertyChanged(nameof(CurrentPosition));
                    // 更新时间显示
                    CurrentTimeText = FormatTime(TimeSpan.FromSeconds(CurrentPosition));
                    break;
                case nameof(PlayerStateService.MaxPosition):
                    OnPropertyChanged(nameof(MaxPosition));
                    TotalTimeText = FormatTime(TimeSpan.FromSeconds(MaxPosition));
                    break;
                case nameof(PlayerStateService.CurrentSong):
                    OnPropertyChanged(nameof(CurrentSong));
                    break;
                case nameof(PlayerStateService.CurrentPlayMode):
                    OnPropertyChanged(nameof(CurrentPlayMode));
                    UpdatePlayModeText();
                    break;
            }
        }

        /// <summary>
        /// 注册消息处理器
        /// </summary>
        private void RegisterMessageHandlers()
        {
            // 播放状态变化 - 通过PlayerStateService处理，不需要单独设置
            // 当前歌曲变化 - 通过PlayerStateService处理，不需要单独设置
            // 静音状态变化 - 通过PlayerStateService处理，不需要单独设置
            // 音量变化 - 通过PlayerStateService处理，不需要单独设置
            // 播放进度变化 - 现在通过双向绑定直接处理，不需要消息处理
        }

        /// <summary>
        /// 执行播放/暂停命令
        /// </summary>
        private void ExecutePlayPause()
        {
            // 发送播放/暂停消息
            _messagingService.Send(new PlayPauseMessage());
        }

        /// <summary>
        /// 执行停止播放命令
        /// </summary>
        private void ExecuteStop()
        {
            // 发送停止播放消息
            _messagingService.Send(new StopPlaybackMessage());
        }

        /// <summary>
        /// 执行下一首命令
        /// </summary>
        private void ExecuteNext()
        {
            // 发送下一首消息
            _messagingService.Send(new NextSongMessage());
        }

        /// <summary>
        /// 执行上一首命令
        /// </summary>
        private void ExecutePrevious()
        {
            // 发送上一首消息
            _messagingService.Send(new PreviousSongMessage());
        }

        /// <summary>
        /// 执行静音/取消静音命令
        /// </summary>
        private void ExecuteMute()
        {
            // IsMuted属性是只读的，通过PlayerStateService设置
            // 这里需要发送消息或者直接设置PlayerStateService
            _playerStateService.IsMuted = !_playerStateService.IsMuted;
        }

        /// <summary>
        /// 执行切换播放模式命令
        /// </summary>
        private void ExecuteTogglePlayMode()
        {
            // 发送切换播放模式消息
            _messagingService.Send(new TogglePlayModeMessage());
        }

       

        public event PropertyChangedEventHandler? PropertyChanged;

        

        /// <summary>
        /// 更新播放模式文本描述
        /// </summary>
        private void UpdatePlayModeText()
        {
            PlayModeText = CurrentPlayMode switch
            {
                PlayMode.RepeatOne => "单曲循环",
                PlayMode.RepeatAll => "列表循环",
                PlayMode.Shuffle => "随机播放",
                _ => "列表循环"
            };
        }

       
 

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private static string FormatTime(TimeSpan time)
        {
            return $"{time.Minutes:D2}:{time.Seconds:D2}";
        }
    }
}