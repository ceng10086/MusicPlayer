using System.Collections.Generic;
using MusicPlayer.Core.Models;

namespace MusicPlayer.Core.Services
{
    public interface IPlaylistService
    {
        List<Song> LoadSongsFromFolder(string folderPath);
        Song? ExtractSongInfo(string filePath);
        void SaveLibrary(List<Song> library);
        List<Song> LoadLibrary();
        List<LyricLine> LoadLyrics(string filePath);
        List<Song> LoadPlaylist(string filePath);
        void SavePlaylist(List<Song> songs, string filePath);
    }
}