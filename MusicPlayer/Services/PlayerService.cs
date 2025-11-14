using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using NAudio.Wave;
using NAudio.Vorbis;
using MusicPlayer.Core.Models;
using MusicPlayer.Core.Services;
using MusicPlayer.Audio;

namespace MusicPlayer.Services
{
    /// <summary>
    /// 音频播放服务 - 负责音频播放、频谱分析、播放状态管理
    /// 使用共享的播放列表管理服务作为播放列表的唯一可信源
    /// </summary>
    public class PlayerService : IPlayerService
    {
        private readonly IPlaylistManagerService _playlistManagerService;
        private readonly IPlaylistService _playlistService;
        private readonly IMessagingService _messagingService;
        
        // 音频播放相关字段
        private WaveOutEvent? _waveOutEvent;
        private AudioFileReader? _audioFileReader;
        private SpectrumAnalyzer? _spectrumAnalyzer;
        private readonly object _audioLock = new();
        private readonly float[] _spectrumData;
        private readonly DispatcherTimer _timer;
        
        // 播放状态
        private float _volume = 1.0f;
        private bool _isPlaying = false;
        private bool _isMuted = false;
        private const int _fftLength = 1024;
        private PlayMode _currentPlayMode = PlayMode.Normal;
        private bool _isUpdatingFromUI = false; // 防循环标志位

        // IPlayerService接口实现
        public Song? CurrentSong => _playlistManagerService.CurrentSong;
        public bool IsPlaying => _isPlaying;
        public bool IsMuted { get => _isMuted; set => SetMute(value); }
        public float Volume { get => _volume; set => SetVolume(value); }
        public double CurrentPosition 
        { 
            get => _audioFileReader?.CurrentTime.TotalSeconds ?? 0; 
            set => Seek(value); 
        }
        public double MaxPosition => _audioFileReader?.TotalTime.TotalSeconds ?? 0;
        public PlayMode CurrentPlayMode { get => _currentPlayMode; set => _currentPlayMode = value; }
        public float[] SpectrumData => _spectrumData;

        // 事件
        public event EventHandler<bool>? PlaybackStateChanged;
        public event EventHandler<Song?>? CurrentSongChanged;
        public event EventHandler<double>? PlaybackProgressChanged;
        public event EventHandler<float[]>? SpectrumDataChanged;

        public PlayerService(IPlaylistManagerService playlistManagerService, IPlaylistService playlistService, IMessagingService messagingService)
        {
            _playlistManagerService = playlistManagerService;
            _playlistService = playlistService;
            _messagingService = messagingService;
            _spectrumData = new float[32];

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(30); // 优化为30ms，确保流畅体验
            _timer.Tick += Timer_Tick;

            // 初始化频谱数据
            for (int i = 0; i < 32; i++)
            {
                _spectrumData[i] = 0;
            }

            // 订阅播放列表管理服务的事件
            _playlistManagerService.CurrentSongChanged += OnCurrentSongChanged;
        }

        private void OnCurrentSongChanged(object? sender, Song? song)
        {
            CurrentSongChanged?.Invoke(this, song);
            _messagingService.Send(new CurrentSongChangedMessage(song));
        }

        public void PlayPause()
        {
            lock (_audioLock)
            {
                if (_waveOutEvent == null || _audioFileReader == null)
                {
                    // 如果没有当前歌曲，从播放列表中选择第一首
                    if (_playlistManagerService.CurrentSong == null && _playlistManagerService.Playlist.Count > 0)
                    {
                        _playlistManagerService.CurrentSong = _playlistManagerService.Playlist.First();
                    }
                    
                    // 如果当前歌曲为空，无法播放
                    if (_playlistManagerService.CurrentSong == null) return;
                    
                    // 加载并播放当前歌曲
                    LoadAndPlaySong(_playlistManagerService.CurrentSong);
                }
                else if (_isPlaying)
                {
                    Pause();
                }
                else
                {
                    Play();
                }
            }
        }

        private void Play()
        {
            lock (_audioLock)
            {
                if (_waveOutEvent != null && !_isPlaying)
                {
                    _waveOutEvent.Play();
                    _isPlaying = true;
                    _timer.Start();
                    
                    PlaybackStateChanged?.Invoke(this, _isPlaying);
                    _messagingService.Send(new PlaybackStateChangedMessage(_isPlaying));
                }
            }
        }

        private void Pause()
        {
            lock (_audioLock)
            {
                if (_waveOutEvent != null && _isPlaying)
                {
                    _waveOutEvent.Pause();
                    _isPlaying = false;
                    _timer.Stop();
                    
                    PlaybackStateChanged?.Invoke(this, _isPlaying);
                    _messagingService.Send(new PlaybackStateChangedMessage(_isPlaying));
                }
            }
        }

        public void Stop()
        {
            lock (_audioLock)
            {
                _waveOutEvent?.Stop();
                _waveOutEvent?.Dispose();
                _waveOutEvent = null;
                
                _audioFileReader?.Dispose();
                _audioFileReader = null;
                
                _spectrumAnalyzer?.Dispose();
                _spectrumAnalyzer = null;
                
                _isPlaying = false;
                _timer.Stop();
                
                PlaybackStateChanged?.Invoke(this, _isPlaying);
                _messagingService.Send(new PlaybackStateChangedMessage(_isPlaying));
            }
        }

        public void LoadAndPlaySong(Song song)
        {
            lock (_audioLock)
            {
                if (song == null) return;

                try
                {
                    // 停止当前播放
                    Stop();

                    // 创建音频文件读取器
                    _audioFileReader = CreateAudioFileReader(song.FilePath);
                    if (_audioFileReader == null) return;

                    // 创建频谱分析器
                    _spectrumAnalyzer = new SpectrumAnalyzer(_audioFileReader, _fftLength);

                    // 创建输出设备
                    _waveOutEvent = new WaveOutEvent();
                    _waveOutEvent.Volume = _isMuted ? 0.0f : _volume;
                    _waveOutEvent.Init(_spectrumAnalyzer);

                    // 设置音量
                    _audioFileReader.Volume = _isMuted ? 0.0f : _volume;

                    // 更新当前歌曲
                    _playlistManagerService.CurrentSong = song;

                    // 加载歌词
                    var lyrics = _playlistService.LoadLyrics(song.FilePath);
                    _messagingService.Send(new LyricsUpdatedMessage(new ObservableCollection<LyricLine>(lyrics)));

                    // 开始播放
                    _waveOutEvent.Play();
                    _isPlaying = true;
                    _timer.Start();

                    // 发送事件
                    CurrentSongChanged?.Invoke(this, song);
                    _messagingService.Send(new CurrentSongChangedMessage(song));
                    PlaybackStateChanged?.Invoke(this, _isPlaying);
                    _messagingService.Send(new PlaybackStateChangedMessage(_isPlaying));
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Error loading song: {ex.Message}");
                }
            }
        }

        public void Next()
        {
            var nextSong = _playlistManagerService.GetNextSong();
            if (nextSong != null)
            {
                LoadAndPlaySong(nextSong);
            }
        }

        public void Previous()
        {
            var previousSong = _playlistManagerService.GetPreviousSong();
            if (previousSong != null)
            {
                LoadAndPlaySong(previousSong);
            }
        }

        private void SetVolume(float volume)
        {
            lock (_audioLock)
            {
                _volume = Math.Clamp(volume, 0.0f, 1.0f);
                
                if (_waveOutEvent != null)
                {
                    _waveOutEvent.Volume = _isMuted ? 0.0f : _volume;
                }
                
                if (_audioFileReader != null)
                {
                    _audioFileReader.Volume = _isMuted ? 0.0f : _volume;
                }
            }
        }

        private void SetMute(bool muted)
        {
            lock (_audioLock)
            {
                _isMuted = muted;
                
                if (_waveOutEvent != null)
                {
                    _waveOutEvent.Volume = _isMuted ? 0.0f : _volume;
                }
                
                if (_audioFileReader != null)
                {
                    _audioFileReader.Volume = _isMuted ? 0.0f : _volume;
                }
            }
        }

        private void Seek(double position)
        {
            lock (_audioLock)
            {
                if (_audioFileReader != null && _audioFileReader.TotalTime.TotalSeconds > 0)
                {
                    var newPosition = Math.Clamp(position, 0.0, _audioFileReader.TotalTime.TotalSeconds);
                    
                    // 设置防循环标志，防止定时器更新
                    _isUpdatingFromUI = true;
                    
                    _audioFileReader.CurrentTime = TimeSpan.FromSeconds(newPosition);
                    PlaybackProgressChanged?.Invoke(this, newPosition);
                    
                    // 重置防循环标志
                    _isUpdatingFromUI = false;
                }
            }
        }

        public void TogglePlayMode()
        {
            // 切换播放模式：Normal -> RepeatOne -> RepeatAll -> Shuffle -> Normal
            _currentPlayMode = _currentPlayMode switch
            {
                PlayMode.Normal => PlayMode.RepeatOne,
                PlayMode.RepeatOne => PlayMode.RepeatAll,
                PlayMode.RepeatAll => PlayMode.Shuffle,
                PlayMode.Shuffle => PlayMode.Normal,
                _ => PlayMode.Normal
            };
        }

        private AudioFileReader? CreateAudioFileReader(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    System.Windows.MessageBox.Show($"文件不存在: {filePath}");
                    return null;
                }

                var extension = Path.GetExtension(filePath).ToLowerInvariant();
                
                if (extension == ".ogg")
                {
                    var vorbisReader = new VorbisWaveReader(filePath);
                    return new VorbisAudioFileReader(vorbisReader);
                }
                else
                {
                    return new AudioFileReader(filePath);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error creating audio file reader: {ex.Message}");
                return null;
            }
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            lock (_audioLock)
            {
                // 防止循环调用：如果正在从UI更新，跳过定时器更新
                if (_isUpdatingFromUI) return;
                
                if (_spectrumAnalyzer != null)
                {
                    // 获取频谱数据
                    var spectrum = _spectrumAnalyzer.GetSpectrum();
                    if (spectrum != null)
                    {
                        // 将频谱数据映射到32个频段
                        for (int i = 0; i < 32; i++)
                        {
                            var startIndex = i * (spectrum.Length / 32);
                            var endIndex = (i + 1) * (spectrum.Length / 32);
                            var sum = 0.0f;
                            
                            for (int j = startIndex; j < endIndex && j < spectrum.Length; j++)
                            {
                                sum += spectrum[j];
                            }
                            
                            _spectrumData[i] = sum / (endIndex - startIndex);
                        }
                        
                        SpectrumDataChanged?.Invoke(this, _spectrumData);
                        _messagingService.Send(new SpectrumDataUpdatedMessage(_spectrumData));
                    }
                }

                // 更新播放位置
                if (_audioFileReader != null && _waveOutEvent != null)
                {
                    var currentTime = _audioFileReader.CurrentTime;
                    var totalTime = _audioFileReader.TotalTime;
                    
                    if (totalTime.TotalSeconds > 0)
                    {
                        var position = currentTime.TotalSeconds / totalTime.TotalSeconds;
                        PlaybackProgressChanged?.Invoke(this, currentTime.TotalSeconds);
                    }
                }

                // 检查播放是否结束
                if (_audioFileReader != null && _waveOutEvent != null && 
                    _audioFileReader.Position >= _audioFileReader.Length - 1)
                {
                    // 播放结束，根据播放模式处理
                    switch (_currentPlayMode)
                    {
                        case PlayMode.RepeatOne:
                            // 单曲循环：重新播放当前歌曲
                            LoadAndPlaySong(_playlistManagerService.CurrentSong!);
                            break;
                        case PlayMode.RepeatAll:
                        case PlayMode.Shuffle:
                        case PlayMode.Normal:
                        default:
                            // 其他模式：播放下一首
                            Next();
                            break;
                    }
                }
            }
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Tick -= Timer_Tick;
            
            _waveOutEvent?.Stop();
            _waveOutEvent?.Dispose();
            
            _audioFileReader?.Dispose();
            _spectrumAnalyzer?.Dispose();
            
            // 取消订阅事件
            _playlistManagerService.CurrentSongChanged -= OnCurrentSongChanged;
        }
    }
}