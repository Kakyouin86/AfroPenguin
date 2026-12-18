using UnityEngine;

/// <summary>
/// The music of Level 01: the level song, and the win and game over songs (the level song stops for them). The pause
/// pauses the level song.
/// (2026-12-17 #AFRO-MUSIC1) Null-safe; the read-outs say which song plays.
/// </summary>
public class MusicControl : MonoBehaviour
{
    [Tooltip("The win song.")]
    public AudioSource YouWinMusic;
    [Tooltip("The game over song.")]
    public AudioSource GameOverMusic;
    [Tooltip("The level song.")]
    public AudioSource backgroundMusicLevel1;
    [Tooltip("Read-out (Play): the level song is the one playing.")]
    public bool backgroundSongLevel1 = true;
    [Tooltip("Read-out (Play): the game over song started.")]
    public bool GameOverSong = false;
    [Tooltip("Read-out (Play): the win song started.")]
    public bool YouWinSong = false;

    public void MusicLevel1()
    {
        backgroundSongLevel1 = true;
        YouWinSong = false;
        GameOverSong = false;
        if (backgroundMusicLevel1 != null)
            backgroundMusicLevel1.Play();
    }

    public void YouWinMusicCode()
    {
        StopLevelSong();
        if (YouWinMusic != null && !YouWinMusic.isPlaying && !GameOverSong)
        {
            YouWinMusic.Play();
            YouWinSong = true;
        }
    }

    public void GameOverMusicCode()
    {
        StopLevelSong();
        if (GameOverMusic != null && !GameOverMusic.isPlaying && !GameOverSong)
        {
            GameOverMusic.Play();
            GameOverSong = true;
        }
    }

    void StopLevelSong()
    {
        backgroundSongLevel1 = false;
        if (backgroundMusicLevel1 != null)
            backgroundMusicLevel1.Stop();
    }

    public void PauseCode()
    {
        if (backgroundMusicLevel1 != null)
            backgroundMusicLevel1.Pause();
    }

    public void UnPauseCode()
    {
        if (backgroundMusicLevel1 != null)
            backgroundMusicLevel1.UnPause();
    }
}
