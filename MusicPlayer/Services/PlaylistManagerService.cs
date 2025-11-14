using System.Collections.ObjectModel;
using MusicPlayer.Core.Models;
using MusicPlayer.Core.Services;

namespace MusicPlayer.Services
{
    /// <summary>
    /// 播放列表管理服务实现 - 作为播放列表的唯一可信源
    /// </summary>
    public class PlaylistManagerService : IPlaylistManagerService
    {
        private readonly IPlaylistService _playlistService;
        private readonly ObservableCollection<Song> _playlist = new();
        private Song? _currentSong;

        public ObservableCollection<Song> Playlist => _playlist;
        
        public Song? CurrentSong
        {
            get => _currentSong;
            set
            {
                if (_currentSong != value)
                {
                    _currentSong = value;
                    CurrentSongChanged?.Invoke(this, value);
                }
            }
        }

        /// <summary>
        /// 当前歌曲变化事件
        /// </summary>
        public event EventHandler<Song?>? CurrentSongChanged;

        public PlaylistManagerService(IPlaylistService playlistService)
        {
            _playlistService = playlistService;
            
            // 初始化时加载播放列表
            LoadPlaylist();
        }

        public void AddSong(Song song)
        {
            if (song == null) return;
            
            if (!_playlist.Any(s => s.FilePath == song.FilePath))
            {
                _playlist.Add(song);
                SavePlaylist();
                PlaylistUpdated?.Invoke(this, EventArgs.Empty);
            }
        }

        public void RemoveSong(Song song)
        {
            if (song == null) return;
            
            var removed = _playlist.Remove(song);
            if (removed)
            {
                // 如果移除的是当前歌曲，清空当前歌曲
                if (CurrentSong == song)
                {
                    CurrentSong = null;
                }
                
                SavePlaylist();
                PlaylistUpdated?.Invoke(this, EventArgs.Empty);
            }
        }

        public void ClearPlaylist()
        {
            _playlist.Clear();
            CurrentSong = null;
            SavePlaylist();
            PlaylistUpdated?.Invoke(this, EventArgs.Empty);
        }

        public Song? GetNextSong()
        {
            if (_playlist.Count == 0 || CurrentSong == null) return null;
            
            var currentIndex = _playlist.IndexOf(CurrentSong);
            var nextIndex = (currentIndex + 1) % _playlist.Count;
            return _playlist[nextIndex];
        }

        public Song? GetPreviousSong()
        {
            if (_playlist.Count == 0 || CurrentSong == null) return null;
            
            var currentIndex = _playlist.IndexOf(CurrentSong);
            var previousIndex = currentIndex > 0 ? currentIndex - 1 : _playlist.Count - 1;
            return _playlist[previousIndex];
        }

        public Song? GetSongAt(int index)
        {
            if (index >= 0 && index < _playlist.Count)
            {
                return _playlist[index];
            }
            return null;
        }

        public int GetSongIndex(Song song)
        {
            return _playlist.IndexOf(song);
        }

        public void SavePlaylist()
        {
            _playlistService.SaveLibrary(_playlist.ToList());
        }

        public void LoadPlaylist()
        {
            _playlist.Clear();
            
            var savedLibrary = _playlistService.LoadLibrary();
            foreach (var song in savedLibrary)
            {
                _playlist.Add(song);
            }
            
            // 加载播放列表后，如果当前歌曲不在播放列表中，清空当前歌曲
            if (CurrentSong != null && !_playlist.Contains(CurrentSong))
            {
                CurrentSong = null;
            }
            
            PlaylistUpdated?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// 播放列表更新事件
        /// </summary>
        public event EventHandler? PlaylistUpdated;

        public List<LyricLine> GetSongLyrics(Song song)
        {
            // 这里需要调用IPlaylistService的歌词加载功能
            // 暂时返回空列表，需要实现实际的歌词加载逻辑
            return new List<LyricLine>();
        }
    }
}