using System.Collections.ObjectModel;
using MusicPlayer.Core.Models;

namespace MusicPlayer.Core.Services
{
    /// <summary>
    /// 播放列表管理服务接口 - 作为播放列表的唯一可信源
    /// </summary>
    public interface IPlaylistManagerService
    {
        /// <summary>
        /// 当前播放的歌曲变化事件
        /// </summary>
        event EventHandler<Song?>? CurrentSongChanged;
        
        /// <summary>
        /// 播放列表更新事件
        /// </summary>
        event EventHandler? PlaylistUpdated;
        
        /// <summary>
        /// 当前播放列表
        /// </summary>
        ObservableCollection<Song> Playlist { get; }
        
        /// <summary>
        /// 当前播放的歌曲
        /// </summary>
        Song? CurrentSong { get; set; }
        
        /// <summary>
        /// 添加歌曲到播放列表
        /// </summary>
        void AddSong(Song song);
        
        /// <summary>
        /// 从播放列表中移除歌曲
        /// </summary>
        void RemoveSong(Song song);
        
        /// <summary>
        /// 清空播放列表
        /// </summary>
        void ClearPlaylist();
        
        /// <summary>
        /// 获取下一首歌曲
        /// </summary>
        Song? GetNextSong();
        
        /// <summary>
        /// 获取上一首歌曲
        /// </summary>
        Song? GetPreviousSong();
        
        /// <summary>
        /// 根据索引获取歌曲
        /// </summary>
        Song? GetSongAt(int index);
        
        /// <summary>
        /// 获取歌曲在播放列表中的索引
        /// </summary>
        int GetSongIndex(Song song);
        
        /// <summary>
        /// 保存播放列表
        /// </summary>
        void SavePlaylist();
        
        /// <summary>
        /// 加载播放列表
        /// </summary>
        void LoadPlaylist();
        
        /// <summary>
        /// 获取歌曲的歌词
        /// </summary>
        List<LyricLine> GetSongLyrics(Song song);
    }
}