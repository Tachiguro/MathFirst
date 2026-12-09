namespace MathFirst.Core.Tests.CyberDefense
{
    using MathFirst.App.Services;
    using MathFirst.Application;
    using Microsoft.Maui.Storage;

    public sealed class SoundPreferenceTests
    {
        [Fact]
        public void ExistingPreferencesWithNoSoundKeyDefaultToSoundOn()
        {
            var synthetic = new SyntheticPreferenceStore();
            using var scope = Preferences.UseSyntheticStore(synthetic);
            synthetic.Set("mathfirst.haptic_feedback_enabled", false);
            synthetic.Set("mathfirst.language_preference", "ru");
            var store = new MauiPreferenceStore();

            Assert.True(store.GetSoundEffectsEnabled());
            Assert.False(store.GetHapticFeedbackEnabled());
            Assert.Equal("ru", store.GetLanguagePreference());

            store.SetSoundEffectsEnabled(false);
            store.ResetPracticePreferences();
            Assert.False(new MauiPreferenceStore().GetSoundEffectsEnabled());

            store.ResetAllPreferences();
            Assert.True(new MauiPreferenceStore().GetSoundEffectsEnabled());
            Assert.False(synthetic.ContainsKey("mathfirst.cyber_defense.sound_effects_enabled"));
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public void SoundAndHapticsPersistIndependently(bool sound, bool haptics)
        {
            using var scope = Preferences.UseSyntheticStore(new SyntheticPreferenceStore());
            var store = new MauiPreferenceStore();
            store.SetLanguagePreference("de");
            store.SetHapticFeedbackEnabled(haptics);
            store.SetSoundEffectsEnabled(sound);

            var reopened = new MauiPreferenceStore();
            Assert.Equal(sound, reopened.GetSoundEffectsEnabled());
            Assert.Equal(haptics, reopened.GetHapticFeedbackEnabled());
            Assert.Equal("de", reopened.GetLanguagePreference());
            var driver = new Haptics();
            new HapticFeedbackService(reopened, driver).PerformCue(HapticFeedbackCue.KeyTap);
            Assert.Equal(haptics ? 1 : 0, driver.Taps);
        }

        private sealed class Haptics : IHapticDriver
        {
            public int Taps { get; private set; }
            public void Perform(HapticFeedbackCue cue) => Taps++;
        }
    }
}

namespace Microsoft.Maui.Storage
{
    // Compile the actual adapter against an isolated, in-memory substitute for the OS store.
    internal static class Preferences
    {
        private static readonly AsyncLocal<SyntheticPreferenceStore?> Current = new();

        public static SyntheticPreferenceStore Default =>
            Current.Value ?? throw new InvalidOperationException("Install a synthetic preference store for this test.");

        public static IDisposable UseSyntheticStore(SyntheticPreferenceStore store)
        {
            var previous = Current.Value;
            Current.Value = store;
            return new Scope(previous);
        }

        private sealed class Scope(SyntheticPreferenceStore? previous) : IDisposable
        {
            public void Dispose() => Current.Value = previous;
        }
    }

    internal sealed class SyntheticPreferenceStore
    {
        private readonly Dictionary<string, object> _values = new();

        public T Get<T>(string key, T fallback) => _values.TryGetValue(key, out var value) ? (T)value : fallback;
        public void Set<T>(string key, T value) where T : notnull => _values[key] = value;
        public void Remove(string key) => _values.Remove(key);
        public bool ContainsKey(string key) => _values.ContainsKey(key);
    }
}
