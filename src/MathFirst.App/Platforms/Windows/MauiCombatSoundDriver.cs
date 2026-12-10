namespace MathFirst.App.Services;

using System.Diagnostics;
using System.Runtime.InteropServices;
using MathFirst.Application.Gameplay;
using global::Windows.Media.Devices;

internal sealed class MauiCombatSoundDriver : ICyberDefensePcmOutput
{
    private const int InProcessServer = 1;
    private const int ActiveDevice = 1;
    private const int ConsoleRole = 0;
    private const int RenderFlow = 0;
    private const uint SharedMode = 0;
    private const uint NoPersist = 0x0008_0000;
    private const uint DefaultResamplingQuality = 0x0800_0000;
    private const uint AutoConvertPcm = 0x8000_0000;
    private const long RequestedBufferTime = 800_000; // 80 ms, in 100 ns units.

    private static readonly Guid DeviceEnumeratorClass = new("BCDE0395-E52F-467C-8E3D-C4579291692E");

    public void Play(CyberDefensePcmPlayback playback)
    {
        if (playback.IsClosed) return;
        IDeviceEnumerator? enumerator = null;
        IDevice? device = null;
        IAudioClient? client = null;
        IRenderClient? render = null;
        IEndpointVolume? endpoint = null;
        ISessionVolume? session = null;
        bool observingRoute = false;
        bool initialized = false;
        try
        {
            MediaDevice.DefaultAudioRenderDeviceChanged += OnDefaultDeviceChanged;
            observingRoute = true;
            var enumeratorType = Type.GetTypeFromCLSID(DeviceEnumeratorClass, throwOnError: true)!;
            enumerator = (IDeviceEnumerator)Activator.CreateInstance(enumeratorType)!;
            enumerator.GetDefaultAudioEndpoint(RenderFlow, ConsoleRole, out device);
            device.GetState(out int state);
            if (state != ActiveDevice || playback.IsClosed) return;

            var clientId = typeof(IAudioClient).GUID;
            device.Activate(in clientId, InProcessServer, IntPtr.Zero, out object audioClient);
            client = (IAudioClient)audioClient;
            var endpointId = typeof(IEndpointVolume).GUID;
            device.Activate(in endpointId, InProcessServer, IntPtr.Zero, out object endpointVolume);
            endpoint = (IEndpointVolume)endpointVolume;

            var format = new WaveFormat();
            var sessionId = Guid.Empty;
            client.Initialize(SharedMode, NoPersist | DefaultResamplingQuality | AutoConvertPcm,
                RequestedBufferTime, 0, in format, in sessionId);
            initialized = true;
            client.GetBufferSize(out uint capacity);
            if (capacity < CyberDefensePcmPlayback.BlockFrames ||
                capacity > CyberDefensePcmPlayback.MaximumNativeFrames || playback.IsClosed)
                return;

            var renderId = typeof(IRenderClient).GUID;
            client.GetService(in renderId, out object renderClient);
            render = (IRenderClient)renderClient;
            var volumeId = typeof(ISessionVolume).GUID;
            client.GetService(in volumeId, out object sessionVolume);
            session = (ISessionVolume)sessionVolume;

            Pump(client, render, endpoint, session, capacity, playback);
        }
        finally
        {
            if (observingRoute) Quietly(() => MediaDevice.DefaultAudioRenderDeviceChanged -= OnDefaultDeviceChanged);
            if (initialized && client is not null)
            {
                Quietly(client.Stop);
                Quietly(client.Reset);
            }
            Release(session);
            Release(render);
            Release(client);
            Release(endpoint);
            Release(device);
            Release(enumerator);
        }

        void OnDefaultDeviceChanged(object sender, DefaultAudioRenderDeviceChangedEventArgs args) =>
            playback.Interrupt();
    }

    private static void Pump(IAudioClient client, IRenderClient render, IEndpointVolume endpoint,
        ISessionVolume session, uint capacity, CyberDefensePcmPlayback playback)
    {
        var clock = Stopwatch.StartNew();
        var buffer = new short[CyberDefensePcmPlayback.BlockFrames];
        uint queueLimit = Math.Min(capacity, CyberDefensePcmPlayback.QueueFrames);
        long queueRevision = playback.QueueRevision;
        long nextPolicyCheck = 0;
        long lastWritableAt = 0;
        bool started = false;

        while (!playback.IsClosed)
        {
            long now = clock.ElapsedMilliseconds;
            if (now >= nextPolicyCheck)
            {
                endpoint.GetMute(out bool endpointMuted);
                session.GetMute(out bool sessionMuted);
                endpoint.GetMasterVolumeLevelScalar(out float endpointGain);
                session.GetMasterVolume(out float sessionGain);
                if (endpointMuted || sessionMuted || !(endpointGain > 0) || !(sessionGain > 0)) return;
                nextPolicyCheck = now + 100;
            }

            if (queueRevision != playback.QueueRevision)
            {
                queueRevision = playback.QueueRevision;
                if (started) client.Stop();
                client.Reset();
                started = false;
                lastWritableAt = now;
            }

            // In shared mode this also detects a disconnected or invalidated audio device.
            client.GetCurrentPadding(out uint queued);
            if (queued > capacity) return;
            if (queued <= queueLimit - buffer.Length)
            {
                lastWritableAt = now;
                if (!playback.TryRender(buffer, buffer.Length, queueRevision)) continue;
                if (!WriteBlock(render, buffer, playback, queueRevision)) continue;
                if (!started && !playback.IsClosed)
                {
                    client.Start();
                    started = true;
                }
                continue;
            }

            if (now - lastWritableAt >= 500) return;
            Thread.Sleep(8);
        }
    }

    private static bool WriteBlock(IRenderClient render, short[] buffer, CyberDefensePcmPlayback playback, long revision)
    {
        uint frames = (uint)buffer.Length;
        render.GetBuffer(frames, out IntPtr data);
        uint submitted = 0;
        try
        {
            if (playback.IsClosed || revision != playback.QueueRevision) return false;
            Marshal.Copy(buffer, 0, data, buffer.Length);
            if (playback.IsClosed || revision != playback.QueueRevision) return false;
            submitted = frames;
            return true;
        }
        finally { render.ReleaseBuffer(submitted, 0); }
    }

    private static void Release(object? instance)
    {
        if (instance is not null) Quietly(() => Marshal.ReleaseComObject(instance));
    }

    private static void Quietly(Action release)
    {
        try { release(); }
        catch { /* Continue releasing the remaining independent native resources. */ }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private readonly struct WaveFormat()
    {
        private readonly ushort _formatTag = 1;
        private readonly ushort _channels = 1;
        private readonly uint _sampleRate = CyberDefenseSoundClip.SampleRate;
        private readonly uint _byteRate = CyberDefenseSoundClip.SampleRate * sizeof(short);
        private readonly ushort _blockAlign = sizeof(short);
        private readonly ushort _bitsPerSample = 16;
        private readonly ushort _extraSize = 0;
    }

    // COM method order follows the Windows SDK headers, including unused vtable entries.
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDeviceEnumerator
    {
        void EnumAudioEndpoints(int flow, uint mask, out IntPtr devices);
        void GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevice
    {
        void Activate(in Guid id, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        void OpenPropertyStore(int mode, out IntPtr properties);
        void GetId(out IntPtr id);
        void GetState(out int state);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioClient
    {
        void Initialize(uint shareMode, uint flags, long duration, long periodicity, in WaveFormat format, in Guid session);
        void GetBufferSize(out uint frames);
        void GetStreamLatency(out long latency);
        void GetCurrentPadding(out uint frames);
        void IsFormatSupported(uint shareMode, in WaveFormat format, out IntPtr closest);
        void GetMixFormat(out IntPtr format);
        void GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        void Start();
        void Stop();
        void Reset();
        void SetEventHandle(IntPtr handle);
        void GetService(in Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IRenderClient
    {
        void GetBuffer(uint frames, out IntPtr buffer);
        void ReleaseBuffer(uint frames, uint flags);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISessionVolume
    {
        void SetMasterVolume(float level, in Guid context);
        void GetMasterVolume(out float level);
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, in Guid context);
        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEndpointVolume
    {
        void RegisterControlChangeNotify(IntPtr callback);
        void UnregisterControlChangeNotify(IntPtr callback);
        void GetChannelCount(out uint channels);
        void SetMasterVolumeLevel(float level, in Guid context);
        void SetMasterVolumeLevelScalar(float level, in Guid context);
        void GetMasterVolumeLevel(out float level);
        void GetMasterVolumeLevelScalar(out float level);
        void SetChannelVolumeLevel(uint channel, float level, in Guid context);
        void SetChannelVolumeLevelScalar(uint channel, float level, in Guid context);
        void GetChannelVolumeLevel(uint channel, out float level);
        void GetChannelVolumeLevelScalar(uint channel, out float level);
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, in Guid context);
        void GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }
}
