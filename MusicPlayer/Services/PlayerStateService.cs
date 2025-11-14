using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MusicPlayer.Core.Models;
using MusicPlayer.Core.Services;

namespace MusicPlayer.Services
{
    /// <summary>
    /// 播放状态管理服务 - 作为播放状态的唯一可信源
    /// 集中管理歌曲、播放进度、音量等状态，避免数据重复和状态不一致
    /// </summary>
    public class PlayerStateService : INotifyPropertyChanged
    {
        private readonly Core.Services.IPlayerService _playerService;
        
        // 播放状态
        private Song? _currentSong;
        private double _currentPosition;
        private double _maxPosition;
        private float _volume = 0.5f;
        private bool _isPlaying;
        private bool _isMuted;
        private PlayMode _currentPlayMode = PlayMode.Normal;
        private float[] _spectrumData = new float[32];
        
        // 防循环标志位
        private bool _isUpdatingFromPlayer = false;
        
        public event PropertyChangedEventHandler? PropertyChanged;

        // 公共属性 - 作为唯一的可信源
        public Song? CurrentSong
        {
            get => _currentSong;
            set
            {
                if (_currentSong != value)
                {
                    _currentSong = value;
                    OnPropertyChanged();
                }
            }
        }

        public double CurrentPosition
        {
            get => _currentPosition;
            set
            {
                // 防止循环调用：如果差值大于1且不是来自播放器更新，则认为是用户拖动
                if (Math.Abs(_currentPosition - value) > 1 && !_isUpdatingFromPlayer)
                {
                    // 用户拖动滑块时设置播放器位置
                    _playerService.CurrentPosition = value;
                }
                
                if (_currentPosition != value)
                {
                    _currentPosition = value;
                    OnPropertyChanged();
                }
            }
        }

        public double MaxPosition
        {
            get => _maxPosition;
            set
            {
                if (_maxPosition != value)
                {
                    _maxPosition = value;
                    OnPropertyChanged();
                }
            }
        }

        public float Volume
        {
            get => _volume;
            set
            {
                var clampedValue = Math.Clamp(value, 0.0f, 1.0f);
                if (_volume != clampedValue)
                {
                    _volume = clampedValue;
                    _playerService.Volume = clampedValue;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsPlaying
        {
            get => _isPlaying;
            set
            {
                if (_isPlaying != value)
                {
                    _isPlaying = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsMuted
        {
            get => _isMuted;
            set
            {
                if (_isMuted != value)
                {
                    _isMuted = value;
                    _playerService.IsMuted = value;
                    OnPropertyChanged();
                }
            }
        }

        public PlayMode CurrentPlayMode
        {
            get => _currentPlayMode;
            set
            {
                if (_currentPlayMode != value)
                {
                    _currentPlayMode = value;
                    OnPropertyChanged();
                }
            }
        }

        public float[] SpectrumData
        {
            get => _spectrumData;
            set
            {
                if (_spectrumData != value)
                {
                    _spectrumData = value;
                    OnPropertyChanged();
                }
            }
        }

        public PlayerStateService(IPlayerService playerService, IPlaylistManagerService playlistManagerService)
        {
            _playerService = playerService;
            
            // 订阅播放器服务的事件
            _playerService.PlaybackProgressChanged += OnPlaybackProgressChanged;
            _playerService.PlaybackStateChanged += OnPlaybackStateChanged;
            _playerService.CurrentSongChanged += OnCurrentSongChanged;
            _playerService.SpectrumDataChanged += OnSpectrumDataChanged;
            
            // 订阅播放列表管理服务的当前歌曲变化事件
            playlistManagerService.CurrentSongChanged += OnPlaylistCurrentSongChanged;
        }

        private void OnPlaybackProgressChanged(object? sender, double position)
        {
            // 设置标志位，避免循环调用
            _isUpdatingFromPlayer = true;
            CurrentPosition = position;
            
            // 更新最大位置（歌曲总时长）
            MaxPosition = _playerService.MaxPosition;
            
            _isUpdatingFromPlayer = false;
        }

        private void OnPlaybackStateChanged(object? sender, bool isPlaying)
        {
            IsPlaying = isPlaying;
        }

        private void OnCurrentSongChanged(object? sender, Song? song)
        {
            CurrentSong = song;
            
            // 歌曲切换时重置进度
            if (song != null)
            {
                _isUpdatingFromPlayer = true;
                CurrentPosition = 0;
                MaxPosition = _playerService.MaxPosition;
                _isUpdatingFromPlayer = false;
            }
        }

        private void OnPlaylistCurrentSongChanged(object? sender, Song? song)
        {
            if (song != null)
            {
                // 当播放列表中的当前歌曲改变时，通知播放器服务加载并播放该歌曲
                _playerService.LoadAndPlaySong(song);
                
                // 更新当前歌曲状态
                CurrentSong = song;
                
                // 重置播放进度
                _isUpdatingFromPlayer = true;
                CurrentPosition = 0;
                MaxPosition = _playerService.MaxPosition;
                _isUpdatingFromPlayer = false;
            }
        }

        private void OnSpectrumDataChanged(object? sender, float[] spectrumData)
        {
            // 直接更新数组元素，而不是替换整个数组引用
            // 这样可以确保WPF绑定能够检测到变化
            if (spectrumData != null && spectrumData.Length == _spectrumData.Length)
            {
                for (int i = 0; i < spectrumData.Length; i++)
                {
                    _spectrumData[i] = spectrumData[i];
                }
                
                // 手动触发PropertyChanged事件，通知UI更新
                OnPropertyChanged(nameof(SpectrumData));
            }
        }

     

        public void TogglePlayPause()
        {
            _playerService.PlayPause();
        }

        public void Stop()
        {
            _playerService.Stop();
        }

        public void Next()
        {
            _playerService.Next();
        }

        public void Previous()
        {
            _playerService.Previous();
        }

        public void TogglePlayMode()
        {
            _playerService.TogglePlayMode();
            CurrentPlayMode = _playerService.CurrentPlayMode;
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void Dispose()
        {
            // 取消订阅事件
            _playerService.PlaybackProgressChanged -= OnPlaybackProgressChanged;
            _playerService.PlaybackStateChanged -= OnPlaybackStateChanged;
            _playerService.CurrentSongChanged -= OnCurrentSongChanged;
            _playerService.SpectrumDataChanged -= OnSpectrumDataChanged;
        }
    }
}