using System.Collections.Generic;
using MusicPlayer.Core.Models;

namespace MusicPlayer.Core.Services
{
    public interface ILibraryService
    {
        void SaveLibrary(List<Song> library);
        List<Song> LoadLibrary();
    }
}