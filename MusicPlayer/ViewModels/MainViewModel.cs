using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Threading;
using MusicPlayer.Core.Models;
using MusicPlayer.Core.Services;
using MusicPlayer.Services;
using CommunityToolkit.Mvvm.Input;

namespace MusicPlayer.ViewModels
{
    /// <summary>
    /// 主视图模型 - 负责协调各个模块之间的通信和状态管理
    /// 使用PlayerStateService作为播放状态的唯一可信源，避免数据重复
    /// </summary>
    public partial class MainViewModel : INotifyPropertyChanged
    {
        private readonly PlayerStateService _playerStateService;
        private readonly IPlaylistManagerService _playlistManagerService;
        private readonly Core.Services.IMessagingService _messagingService;
        private DispatcherTimer _timer;

        // 播放状态属性 - 直接绑定到PlayerStateService
        public Song? CurrentSong => _playerStateService.CurrentSong;

        private ObservableCollection<Song> _playlist = new();
        public ObservableCollection<Song> Playlist
        {
            get => _playlist;
            set { _playlist = value; OnPropertyChanged(); }
        }

        private ICollectionView? _filteredPlaylist;
        public ICollectionView? FilteredPlaylist
        {
            get => _filteredPlaylist;
            set { _filteredPlaylist = value; OnPropertyChanged(); }
        }

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value; OnPropertyChanged(); OnSearchTextChanged(); }
        }

        private ObservableCollection<LyricLine> _lyrics = new();
        public ObservableCollection<LyricLine> Lyrics
        {
            get => _lyrics;
            set { _lyrics = value; OnPropertyChanged(); }
        }

        // 播放状态 - 直接使用PlayerStateService的属性
        public double CurrentPosition => _playerStateService.CurrentPosition;
        public double MaxPosition => _playerStateService.MaxPosition;
        public bool IsPlaying => _playerStateService.IsPlaying;
        public float Volume => _playerStateService.Volume;
        public bool IsMuted => _playerStateService.IsMuted;
        public MusicPlayer.Core.Services.PlayMode CurrentPlayMode => _playerStateService.CurrentPlayMode;
        public float[] SpectrumData => _playerStateService.SpectrumData;

        private LyricLine? _currentLyricLine;
        public LyricLine? CurrentLyricLine
        {
            get => _currentLyricLine;
            set { _currentLyricLine = value; OnPropertyChanged(); }
        }

        private string _currentTimeText = "00:00";
        public string CurrentTimeText
        {
            get => _currentTimeText;
            set { _currentTimeText = value; OnPropertyChanged(); }
        }

        private string _totalTimeText = "00:00";
        public string TotalTimeText
        {
            get => _totalTimeText;
            set { _totalTimeText = value; OnPropertyChanged(); }
        }



        private bool _isPlaylistCollapsed = false;
        public bool IsPlaylistCollapsed
        {
            get => _isPlaylistCollapsed;
            set { _isPlaylistCollapsed = value; OnPropertyChanged(); }
        }

        private double _backgroundBlurRadius = 30.0;
        public double BackgroundBlurRadius
        {
            get => _backgroundBlurRadius;
            set { _backgroundBlurRadius = value; OnPropertyChanged(); }
        }

        public string PlayModeText => CurrentPlayMode switch
        {
            MusicPlayer.Core.Services.PlayMode.Normal => "Normal",
            MusicPlayer.Core.Services.PlayMode.RepeatOne => "Repeat One",
            MusicPlayer.Core.Services.PlayMode.RepeatAll => "Repeat All",
            MusicPlayer.Core.Services.PlayMode.Shuffle => "Shuffle",
            _ => "Normal"
        };

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

    public MainViewModel(PlayerStateService playerStateService, IPlaylistManagerService playlistManagerService, Core.Services.IMessagingService messagingService)
    {
        _playerStateService = playerStateService;
        _playlistManagerService = playlistManagerService;
        _messagingService = messagingService;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(100);
            _timer.Tick += Timer_Tick;

            // 订阅PlayerStateService的状态变化事件
            _playerStateService.PropertyChanged += OnPlayerStateChanged;

            // Register message handlers
            RegisterMessageHandlers();

            // Start timer
            _timer.Start();
        }

        /// <summary>
        /// 处理PlayerStateService的状态变化事件
        /// </summary>
        private void OnPlayerStateChanged(object? sender, PropertyChangedEventArgs e)
        {
            // 通知相关属性变化，确保UI更新
            switch (e.PropertyName)
            {
                case nameof(PlayerStateService.CurrentSong):
                    OnPropertyChanged(nameof(CurrentSong));
                    break;
                case nameof(PlayerStateService.CurrentPosition):
                    OnPropertyChanged(nameof(CurrentPosition));
                    break;
                case nameof(PlayerStateService.MaxPosition):
                    OnPropertyChanged(nameof(MaxPosition));
                    break;
                case nameof(PlayerStateService.IsPlaying):
                    OnPropertyChanged(nameof(IsPlaying));
                    break;
                case nameof(PlayerStateService.Volume):
                    OnPropertyChanged(nameof(Volume));
                    break;
                case nameof(PlayerStateService.IsMuted):
                    OnPropertyChanged(nameof(IsMuted));
                    break;
                case nameof(PlayerStateService.CurrentPlayMode):
                    OnPropertyChanged(nameof(CurrentPlayMode));
                    OnPropertyChanged(nameof(PlayModeText));
                    break;
                case nameof(PlayerStateService.SpectrumData):
                    OnPropertyChanged(nameof(SpectrumData));
                    break;
            }
        }

        /// <summary>
        /// 注册消息处理器
        /// </summary>
        private void RegisterMessageHandlers()
        {
            // 播放控制消息 - 委托给PlayerStateService
            _messagingService.Register<PlayPauseMessage>(this, (r, m) =>
            {
                _playerStateService.TogglePlayPause();
                m.Reply(true);
            });

            _messagingService.Register<StopPlaybackMessage>(this, (r, m) =>
            {
                _playerStateService.Stop();
                m.Reply(true);
            });

            _messagingService.Register<NextSongMessage>(this, (r, m) =>
            {
                _playerStateService.Next();
                m.Reply(true);
            });

            _messagingService.Register<PreviousSongMessage>(this, (r, m) =>
            {
                _playerStateService.Previous();
                m.Reply(true);
            });

            // 播放器状态消息 - 通过PlayerStateService处理，不需要单独设置
            //进度条 - 用户拖动进度条时，将播放位置设置到PlayerStateService
            _messagingService.Register<PlaybackProgressMessage>(this, (r, m) =>
            {
                // 用户手动拖动进度条时，设置播放位置
                // 这个功能应该由ControlBarViewModel处理，这里暂时忽略
            });

            // 播放列表控制消息 - 委托给PlaylistViewModel
            _messagingService.Register<AddMusicFilesMessage>(this, (r, m) =>
            {
                // 此消息将由PlaylistViewModel处理
                m.Reply(true);
            });

            _messagingService.Register<TogglePlaylistMessage>(this, (r, m) =>
            {
                TogglePlaylist();
                m.Reply(true);
            });

            _messagingService.Register<TogglePlayModeMessage>(this, (r, m) =>
            {
                _playerStateService.TogglePlayMode();
                m.Reply(true);
            });

            _messagingService.Register<SearchTextChangedMessage>(this, (r, m) =>
            {
                SearchText = m.Value;
            });

            // 播放选中歌曲消息 - 需要直接通过播放服务处理
            _messagingService.Register<PlaySelectedSongMessage>(this, (r, m) =>
            {
                // 通过播放器服务播放选中的歌曲
                _playerStateService.CurrentSong = m.Song;
                _playerStateService.TogglePlayPause();
                m.Reply(true);
            });

            // 歌词更新消息
            _messagingService.Register<LyricsUpdatedMessage>(this, (r, m) =>
            {
                Lyrics.Clear();
                foreach (var lyric in m.Value)
                {
                    Lyrics.Add(lyric);
                }
            });
        }

        // 播放器服务事件订阅 - 现在由PlayerStateService处理，不再需要这个方法

        [RelayCommand]
        private void PlayPause()
        {
            _playerStateService.TogglePlayPause();
        }

        [RelayCommand]
        private void Stop()
        {
            _playerStateService.Stop();
        }

        [RelayCommand]
        private void Next()
        {
            _playerStateService.Next();
        }

        [RelayCommand]
        private void Previous()
        {
            _playerStateService.Previous();
        }

        [RelayCommand]
        private void AddMusic()
        {
            // 此功能已转移到PlaylistViewModel，通过消息系统处理
            _messagingService.Send(new AddMusicFilesMessage());
        }

        [RelayCommand]
        private void ToggleMute()
        {
            _playerStateService.IsMuted = !_playerStateService.IsMuted;
        }

        [RelayCommand]
        private void Mute()
        {
            ToggleMute();
        }

        [RelayCommand]
        private void TogglePlayMode()
        {
            _playerStateService.TogglePlayMode();
        }

        [RelayCommand]
        private void TogglePlaylist()
        {
            IsPlaylistCollapsed = !IsPlaylistCollapsed;
        }

        private void UpdateFilteredPlaylist()
        {
            FilteredPlaylist = CollectionViewSource.GetDefaultView(Playlist);
            if (FilteredPlaylist != null)
            {
                FilteredPlaylist.Filter = item => 
                {
                    if (string.IsNullOrEmpty(SearchText)) return true;
                    var song = (Song)item;
                    return song.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                           song.Artist.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                           song.Album.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
                };
                FilteredPlaylist.Refresh();
            }
        }
        
        private void Timer_Tick(object? sender, EventArgs e)
        {
            // 定时器主要用于更新UI显示信息
            if (_playerStateService.IsPlaying)
            {
                // 更新播放时间显示
                CurrentTimeText = FormatTime(TimeSpan.FromSeconds(_playerStateService.CurrentPosition));
                TotalTimeText = FormatTime(TimeSpan.FromSeconds(_playerStateService.MaxPosition));
                
                // 更新歌词显示
                UpdateCurrentLyricLine();
            }
        }

        private void UpdateCurrentLyricLine()
        {
            if (Lyrics.Any() && CurrentSong != null)
            {
                var currentTime = TimeSpan.FromSeconds(_playerStateService.CurrentPosition);
                var currentLyric = Lyrics.LastOrDefault(l => l.Time <= currentTime);
                
                if (currentLyric != null && currentLyric != CurrentLyricLine)
                {
                    CurrentLyricLine = currentLyric;
                    _messagingService.Send(new CurrentLyricLineMessage(currentLyric));
                }
            }
        }

        // Property change handlers
        private void OnSearchTextChanged()
        {
            UpdateFilteredPlaylist();
        }

        private void OnVolumeChanged()
        {
            // Volume property is now handled by PlayerStateService
        }

        private void OnIsMutedChanged()
        {
            // IsMuted property is now handled by PlayerStateService
        }

        private static string FormatTime(TimeSpan time)
        {
            return $"{time.Minutes:D2}:{time.Seconds:D2}";
        }

        public void Dispose()
        {
            _timer?.Stop();
            // PlayerService的Dispose由其他组件处理
        }
    }

    // PlayMode 枚举已移到 PlayerStateService 中，这里不再需要重复定义
}