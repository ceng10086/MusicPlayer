using CommunityToolkit.Mvvm.Messaging.Messages;
using System.Collections.ObjectModel;
using System.Windows;

namespace MusicPlayer.Services
{
    /// <summary>
    /// 播放/暂停消息
    /// </summary>
    public class PlayPauseMessage : RequestMessage<bool> { }

    /// <summary>
    /// 停止播放消息
    /// </summary>
    public class StopPlaybackMessage : RequestMessage<bool> { }

    /// <summary>
    /// 下一首消息
    /// </summary>
    public class NextSongMessage : RequestMessage<bool> { }

    /// <summary>
    /// 上一首消息
    /// </summary>
    public class PreviousSongMessage : RequestMessage<bool> { }

    /// <summary>
    /// 播放状态变化消息
    /// </summary>
    public class PlaybackStateChangedMessage : ValueChangedMessage<bool> 
    { 
        public PlaybackStateChangedMessage(bool value) : base(value) { }
    }

    /// <summary>
    /// 静音状态变化消息
    /// </summary>
    public class MuteStateChangedMessage : ValueChangedMessage<bool> 
    { 
        public MuteStateChangedMessage(bool value) : base(value) { }
    }

    /// <summary>
    /// 音量变化消息
    /// </summary>
    public class VolumeChangedMessage : ValueChangedMessage<float> 
    { 
        public VolumeChangedMessage(float value) : base(value) { }
    }

    /// <summary>
    /// 播放进度消息
    /// </summary>
    public class PlaybackProgressMessage : ValueChangedMessage<double> 
    { 
        public PlaybackProgressMessage(double value) : base(value) { }
    }

    /// <summary>
    /// 当前歌曲变化消息
    /// </summary>
    public class CurrentSongChangedMessage : ValueChangedMessage<Core.Models.Song> 
    { 
        public CurrentSongChangedMessage(Core.Models.Song value) : base(value) { }
    }

    /// <summary>
    /// 添加音乐文件消息
    /// </summary>
    public class AddMusicFilesMessage : RequestMessage<bool> { }

    /// <summary>
    /// 切换播放列表消息
    /// </summary>
    public class TogglePlaylistMessage : RequestMessage<bool> { }

    /// <summary>
    /// 切换播放模式消息
    /// </summary>
    public class TogglePlayModeMessage : RequestMessage<bool> { }

    /// <summary>
    /// 搜索文本变化消息
    /// </summary>
    public class SearchTextChangedMessage : ValueChangedMessage<string> 
    { 
        public SearchTextChangedMessage(string value) : base(value) { }
    }

    /// <summary>
    /// 窗口状态消息
    /// </summary>
    public class WindowStateMessage : RequestMessage<WindowState> 
    { 
        public WindowState Value { get; set; }
        
        public WindowStateMessage(WindowState value) 
        { 
            Value = value; 
        }
    }

    /// <summary>
    /// 窗口状态变化消息
    /// </summary>
    public class WindowStateChangedMessage : ValueChangedMessage<WindowState> 
    { 
        public WindowStateChangedMessage(WindowState value) : base(value) { }
    }

    /// <summary>
    /// 关闭窗口消息
    /// </summary>
    public class CloseWindowMessage : RequestMessage<bool> { }

    /// <summary>
    /// 最小化窗口消息
    /// </summary>
    public class MinimizeWindowMessage : RequestMessage<bool> { }

    /// <summary>
    /// 切换最大化/还原窗口消息
    /// </summary>
    public class ToggleMaximizeWindowMessage : RequestMessage<bool> { }

    /// <summary>
    /// 关闭应用程序消息
    /// </summary>
    public class CloseApplicationMessage : RequestMessage<bool> { }

    /// <summary>
    /// 切换壁纸消息
    /// </summary>
    public class ToggleWallpaperMessage : RequestMessage<bool> { }

    /// <summary>
    /// 播放选中歌曲消息
    /// </summary>
    public class PlaySelectedSongMessage : RequestMessage<bool> 
    {
        public Core.Models.Song Song { get; }
        
        public PlaySelectedSongMessage(Core.Models.Song song) : base()
        {
            Song = song;
        }
    }

    /// <summary>
    /// 歌曲被移除消息
    /// </summary>
    public class SongRemovedMessage : ValueChangedMessage<Core.Models.Song> 
    { 
        public SongRemovedMessage(Core.Models.Song value) : base(value) { }
    }

    /// <summary>
    /// 播放列表被清空消息
    /// </summary>
    public class PlaylistClearedMessage : RequestMessage<bool> { }

    /// <summary>
    /// 播放列表已更新消息
    /// </summary>
    public class PlaylistUpdatedMessage : RequestMessage<bool> { }

    /// <summary>
    /// 歌词更新消息
    /// </summary>
    public class LyricsUpdatedMessage : ValueChangedMessage<ObservableCollection<Core.Models.LyricLine>> 
    { 
        public LyricsUpdatedMessage(ObservableCollection<Core.Models.LyricLine> value) : base(value) { }
    }

    /// <summary>
    /// 当前歌词行变化消息
    /// </summary>
    public class CurrentLyricLineMessage : ValueChangedMessage<Core.Models.LyricLine> 
    { 
        public CurrentLyricLineMessage(Core.Models.LyricLine value) : base(value) { }
    }

    /// <summary>
    /// 播放模式变化消息
    /// </summary>
    public class PlayModeChangedMessage : ValueChangedMessage<Core.Services.PlayMode> 
    { 
        public PlayModeChangedMessage(Core.Services.PlayMode value) : base(value) { }
    }

    /// <summary>
    /// 频谱数据更新消息
    /// </summary>
    public class SpectrumDataUpdatedMessage : ValueChangedMessage<float[]> 
    { 
        public SpectrumDataUpdatedMessage(float[] value) : base(value) { }
    }

    /// <summary>
    /// 播放位置变化消息
    /// </summary>
    public class PlaybackPositionChangedMessage : ValueChangedMessage<double> 
    { 
        public PlaybackPositionChangedMessage(double value) : base(value) { }
    }
}