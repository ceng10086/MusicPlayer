using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using MusicPlayer.Core.Services;
using MusicPlayer.Services;

namespace MusicPlayer.ViewModels
{
    /// <summary>
    /// 中心内容视图模型 - 负责显示专辑封面、歌曲信息和歌词
    /// 使用PlayerStateService作为播放状态的唯一可信源，保持架构一致性
    /// </summary>
    public class CenterContentViewModel : INotifyPropertyChanged
    {
        private readonly PlayerStateService _playerStateService;
        private readonly IMessagingService _messagingService;
        
        private ObservableCollection<Core.Models.LyricLine> _lyrics = new();
        private Core.Models.LyricLine? _currentLyricLine;
        

        /// <summary>
        /// 当前歌曲 - 直接使用PlayerStateService作为唯一可信源
        /// </summary>
        public Core.Models.Song? CurrentSong => _playerStateService.CurrentSong;

        public ObservableCollection<Core.Models.LyricLine> Lyrics
        {
            get => _lyrics;
            set
            {
                _lyrics = value;
                OnPropertyChanged(nameof(Lyrics));
            }
        }

        public Core.Models.LyricLine? CurrentLyricLine
        {
            get => _currentLyricLine;
            set
            {
                _currentLyricLine = value;
                OnPropertyChanged(nameof(CurrentLyricLine));
            }
        }

        /// <summary>
        /// 播放状态 - 直接使用PlayerStateService作为唯一可信源
        /// </summary>
        public bool IsPlaying => _playerStateService.IsPlaying;

        // 命令定义
        public ICommand PlayPauseCommand { get; }

        /// <summary>
        /// 音频频谱数据 - 使用ObservableCollection确保实时更新
        /// </summary>
        public ObservableCollection<double> SpectrumData { get; } = new ObservableCollection<double>();

       

        public CenterContentViewModel(PlayerStateService playerStateService, IMessagingService messagingService)
        {
            _playerStateService = playerStateService;
            _messagingService = messagingService;
            
            // 初始化命令
            PlayPauseCommand = new RelayCommand(ExecutePlayPause);

            // 初始化频谱数据（32个频段）
            for (int i = 0; i < 32; i++)
            {
                SpectrumData.Add(0);
            }

            // 订阅PlayerStateService的属性变化事件
            _playerStateService.PropertyChanged += OnPlayerStateChanged;

            // 注册消息处理器
            RegisterMessageHandlers();
        }

        /// <summary>
        /// 处理PlayerStateService的属性变化事件
        /// </summary>
        private void OnPlayerStateChanged(object? sender, PropertyChangedEventArgs e)
        {
            // 通知UI相关属性变化，确保UI更新
            switch (e.PropertyName)
            {
                case nameof(PlayerStateService.CurrentSong):
                    OnPropertyChanged(nameof(CurrentSong));
                    break;
                case nameof(PlayerStateService.IsPlaying):
                    OnPropertyChanged(nameof(IsPlaying));
                    break;
                case nameof(PlayerStateService.SpectrumData):
                    // 当频谱数据更新时，同步更新本地集合
                    UpdateSpectrumData(_playerStateService.SpectrumData);
                    break;
            }
        }

        /// <summary>
        /// 更新频谱数据到ObservableCollection，使用平滑过渡确保实时更新
        /// 参考另一个项目的实现：使用对数缩放和平滑算法
        /// </summary>
        private void UpdateSpectrumData(float[] newSpectrumData)
        {
            if (newSpectrumData == null || SpectrumData.Count == 0) return;
            
            try
            {
                // 确保频谱数据长度匹配
                int bandsCount = Math.Min(SpectrumData.Count, newSpectrumData.Length);
                
                for (int i = 0; i < bandsCount; i++)
                {
                    float bandValue = newSpectrumData[i];
                    
                    // 应用对数缩放（类似另一个项目的实现）
                    bandValue = (float)(Math.Log10(1 + bandValue * 9999) / 4.0); // Log scale 0-1
                    
                    // 平滑过渡算法（类似另一个项目的实现）
                    var currentValue = SpectrumData[i];
                    var smoothedValue = currentValue * 0.7 + bandValue * 0.3; // 平滑过渡
                    
                    // 应用最小阈值，确保视觉效果
                    smoothedValue = Math.Max(0.02, smoothedValue);
                    
                    // 限制在0-1范围内
                    SpectrumData[i] = Math.Max(0, Math.Min(1, smoothedValue));
                }
            }
            catch
            {
                // 出错时逐渐淡出频谱数据
                for (int i = 0; i < SpectrumData.Count; i++)
                {
                    SpectrumData[i] = Math.Max(0.02, SpectrumData[i] * 0.95); // 缓慢淡出
                }
            }
        }

        /// <summary>
        /// 注册消息处理器
        /// </summary>
        private void RegisterMessageHandlers()
        {
            // 播放进度变化消息
            _messagingService.Register<PlaybackProgressMessage>(this, (r, m) =>
            {
                UpdateCurrentLyricLine(m.Value);
            });

            // 歌词更新消息
            _messagingService.Register<LyricsUpdatedMessage>(this, (r, m) =>
            {
                SetLyrics(m.Value);
            });

            // 当前歌词行变化消息
            _messagingService.Register<CurrentLyricLineMessage>(this, (r, m) =>
            {
                CurrentLyricLine = m.Value;
            });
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
        /// 更新当前歌词行
        /// </summary>
        private void UpdateCurrentLyricLine(double currentTime)
        {
            if (Lyrics.Any() && CurrentSong != null)
            {
                // 找到当前时间对应的歌词行
                var currentLyric = Lyrics.LastOrDefault(l => l.Time <= TimeSpan.FromSeconds(currentTime));
                
                if (currentLyric != null && currentLyric != CurrentLyricLine)
                {
                    CurrentLyricLine = currentLyric;
                }
            }
        }

        /// <summary>
        /// 设置歌词数据
        /// </summary>
        public void SetLyrics(ObservableCollection<Core.Models.LyricLine> lyrics)
        {
            Lyrics.Clear();
            foreach (var lyric in lyrics)
            {
                Lyrics.Add(lyric);
            }
            CurrentLyricLine = null;
            
            // 通知歌词已更新，触发滚动重置
            OnPropertyChanged(nameof(Lyrics));
        }

        /// <summary>
        /// 清空歌词
        /// </summary>
        public void ClearLyrics()
        {
            Lyrics.Clear();
            CurrentLyricLine = null;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}