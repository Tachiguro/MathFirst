namespace MathFirst.App.Services;

using MathFirst.Application;
using MathFirst.Application.Practice;
using MathFirst.Domain;
using Microsoft.Maui.Storage;

public sealed class MauiPreferenceStore : IPreferenceStore, ICyberDefenseModePreferences,
    ICyberDefenseTutorialPreferences, ICyberDefenseSoundPreferences
{
    private const string ThemeKey = "mathfirst.theme_preference";
    private const string LanguageKey = "mathfirst.language_preference";
    private const string NumericKeypadLayoutKey = "mathfirst.numeric_keypad_layout";

    private const string AdditionEnabledKey = "mathfirst.operation.addition_enabled";
    private const string SubtractionEnabledKey = "mathfirst.operation.subtraction_enabled";
    private const string MultiplicationEnabledKey = "mathfirst.operation.multiplication_enabled";
    private const string DivisionEnabledKey = "mathfirst.operation.division_enabled";
    private const string PracticeTimeSettingKey = "mathfirst.practice_time_setting";
    private const string HapticFeedbackEnabledKey = "mathfirst.haptic_feedback_enabled";
    private const string SoundEffectsEnabledKey = "mathfirst.cyber_defense.sound_effects_enabled";
    private const string MusicEnabledKey = "mathfirst.cyber_defense.music_enabled";
    private const string CyberDefenseEnabledKey = "mathfirst.cyber_defense_enabled";
    private const string TutorialCompletedKey = "mathfirst.cyber_defense.tutorial_completed";


    private static string GetOperationKey(ArithmeticOperation operation) => operation switch
    {
        ArithmeticOperation.Addition => AdditionEnabledKey,
        ArithmeticOperation.Subtraction => SubtractionEnabledKey,
        ArithmeticOperation.Multiplication => MultiplicationEnabledKey,
        ArithmeticOperation.Division => DivisionEnabledKey,
        _ => throw new ArgumentOutOfRangeException(nameof(operation))
    };

    public ThemePreference GetThemePreference()
    {
        var raw = Preferences.Default.Get(ThemeKey, (int)ThemePreference.System);
        return ThemePreferencePolicy.Normalize(raw);
    }

    public void SetThemePreference(ThemePreference preference)
    {
        var normalized = ThemePreferencePolicy.Normalize((int)preference);
        Preferences.Default.Set(ThemeKey, (int)normalized);
    }

    public NumericKeypadLayout GetNumericKeypadLayout()
    {
        var raw = Preferences.Default.Get(NumericKeypadLayoutKey, (int)NumericKeypadLayout.Numpad);
        return NumericKeypadLayoutPolicy.Normalize(raw);
    }

    public void SetNumericKeypadLayout(NumericKeypadLayout layout)
    {
        var normalized = NumericKeypadLayoutPolicy.Normalize((int)layout);
        Preferences.Default.Set(NumericKeypadLayoutKey, (int)normalized);
    }

    public string GetLanguagePreference() =>
        Preferences.Default.Get(LanguageKey, LanguagePreferencePolicy.SystemPreferenceCode);

    public void SetLanguagePreference(string languageCode) =>
        Preferences.Default.Set(LanguageKey, languageCode);

    public bool GetHapticFeedbackEnabled() =>
        Preferences.Default.Get(HapticFeedbackEnabledKey, true);

    public void SetHapticFeedbackEnabled(bool enabled) =>
        Preferences.Default.Set(HapticFeedbackEnabledKey, enabled);

    public bool GetSoundEffectsEnabled() =>
        Preferences.Default.Get(SoundEffectsEnabledKey, true);

    public void SetSoundEffectsEnabled(bool enabled) =>
        Preferences.Default.Set(SoundEffectsEnabledKey, enabled);

    public bool GetMusicEnabled() =>
        Preferences.Default.Get(MusicEnabledKey, false);

    public void SetMusicEnabled(bool enabled) =>
        Preferences.Default.Set(MusicEnabledKey, enabled);

    public bool GetOperationEnabled(ArithmeticOperation operation) =>
        Preferences.Default.Get(GetOperationKey(operation), operation == ArithmeticOperation.Addition);

    public void SetOperationEnabled(ArithmeticOperation operation, bool enabled) =>
        Preferences.Default.Set(GetOperationKey(operation), enabled);

    public IReadOnlyList<ArithmeticOperation> GetEnabledOperations()
    {
        var list = new List<ArithmeticOperation>(4);
        foreach (var op in PracticeOperationPreferencePolicy.AllOperations)
        {
            if (GetOperationEnabled(op))
            {
                list.Add(op);
            }
        }
        return PracticeOperationPreferencePolicy.NormalizeEnabledOperations(list);
    }

    public PracticeTimeSetting GetPracticeTimeSetting()
    {
        var raw = Preferences.Default.Get(PracticeTimeSettingKey, (int)PracticeTimeSetting.Standard);
        return PracticeTimePreferencePolicy.Normalize(raw);
    }

    public void SetPracticeTimeSetting(PracticeTimeSetting setting)
    {
        var normalized = PracticeTimePreferencePolicy.Normalize((int)setting);
        Preferences.Default.Set(PracticeTimeSettingKey, (int)normalized);
    }

    public bool GetCyberDefenseEnabled() =>
        Preferences.Default.Get(CyberDefenseEnabledKey, true);

    public void SetCyberDefenseEnabled(bool enabled) =>
        Preferences.Default.Set(CyberDefenseEnabledKey, enabled);

    public bool GetTutorialCompleted()
    {
        try
        {
            return Preferences.Default.Get(TutorialCompletedKey, false);
        }
#if ANDROID
        catch (Java.Lang.ClassCastException)
        {
            return false;
        }
#endif
        catch (InvalidCastException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public void SetTutorialCompleted(bool completed) =>
        Preferences.Default.Set(TutorialCompletedKey, completed);

    public void ResetPracticePreferences()
    {
        Preferences.Default.Remove(AdditionEnabledKey);
        Preferences.Default.Remove(SubtractionEnabledKey);
        Preferences.Default.Remove(MultiplicationEnabledKey);
        Preferences.Default.Remove(DivisionEnabledKey);
        Preferences.Default.Remove(PracticeTimeSettingKey);
        Preferences.Default.Remove(CyberDefenseEnabledKey);
    }

    public void ResetAllPreferences()
    {
        Preferences.Default.Remove(ThemeKey);
        Preferences.Default.Remove(LanguageKey);
        Preferences.Default.Remove(NumericKeypadLayoutKey);
        Preferences.Default.Remove(HapticFeedbackEnabledKey);
        Preferences.Default.Remove(SoundEffectsEnabledKey);
        Preferences.Default.Remove(MusicEnabledKey);
        Preferences.Default.Remove(TutorialCompletedKey);
        ResetPracticePreferences();
    }
}
