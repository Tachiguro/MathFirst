namespace MathFirst.Application.Practice;

public interface ICyberDefenseSoundPreferences
{
    bool GetSoundEffectsEnabled();
    void SetSoundEffectsEnabled(bool enabled);
    bool GetMusicEnabled();
    void SetMusicEnabled(bool enabled);
}
