using System;
using MusicPlayer.Core.Models;

namespace MusicPlayer.Core.Services
{
    /// <summary>
    /// 音频播放器服务接口 - 负责音频播放、控制、频谱分析等核心功能
    /// </summary>
    public interface IPlayerService : IDisposable
    {
        /// <summary>
        /// 当前播放的歌曲
        /// </summary>
        Song? CurrentSong { get; }
        
        /// <summary>
        /// 播放状态
        /// </summary>
        bool IsPlaying { get; }
        
        /// <summary>
        /// 静音状态
        /// </summary>
        bool IsMuted { get; set; }
        
        /// <summary>
        /// 音量 (0.0 - 1.0)
        /// </summary>
        float Volume { get; set; }
        
        /// <summary>
        /// 当前播放位置 (秒)
        /// </summary>
        double CurrentPosition { get; set; }
        
        /// <summary>
        /// 歌曲总时长 (秒)
        /// </summary>
        double MaxPosition { get; }
        
        /// <summary>
        /// 播放模式
        /// </summary>
        PlayMode CurrentPlayMode { get; set; }
        
        /// <summary>
        /// 频谱数据
        /// </summary>
        float[] SpectrumData { get; }
        
        /// <summary>
        /// 播放状态变化事件
        /// </summary>
        event EventHandler<bool> PlaybackStateChanged;
        
        /// <summary>
        /// 当前歌曲变化事件
        /// </summary>
        event EventHandler<Song?> CurrentSongChanged;
        
        /// <summary>
        /// 播放进度变化事件
        /// </summary>
        event EventHandler<double> PlaybackProgressChanged;
        
        /// <summary>
        /// 频谱数据变化事件
        /// </summary>
        event EventHandler<float[]> SpectrumDataChanged;
        
        /// <summary>
        /// 播放/暂停
        /// </summary>
        void PlayPause();
        
        /// <summary>
        /// 停止播放
        /// </summary>
        void Stop();
        
        /// <summary>
        /// 播放下一首
        /// </summary>
        void Next();
        
        /// <summary>
        /// 播放上一首
        /// </summary>
        void Previous();
        
        /// <summary>
        /// 加载并播放指定歌曲
        /// </summary>
        /// <param name="song">要播放的歌曲</param>
        void LoadAndPlaySong(Song song);
        
        /// <summary>
        /// 切换播放模式
        /// </summary>
        void TogglePlayMode();
    }
    
    /// <summary>
    /// 播放模式枚举
    /// </summary>
    public enum PlayMode
    {
        Normal,
        RepeatOne,
        RepeatAll,
        Shuffle
    }
}