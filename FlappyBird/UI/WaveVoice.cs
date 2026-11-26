using System.Runtime.InteropServices;

namespace FlappyBird.UI;

/// <summary>
/// Tek bir ses efekti için ayrı bir Windows ses kanalı (winmm waveOut).
/// Her efektin kendi kanalı olduğundan sesler birbirini kesmez; Windows hepsini karıştırır.
/// Aynı efekt yeniden istenirse yalnızca kendisi baştan başlar.
/// </summary>
internal sealed class WaveVoice : IDisposable
{
    private const int WaveMapper = -1;
    private const int HeaderInQueue = 0x10;

    private IntPtr _device;
    private IntPtr _data;
    private IntPtr _header;

    /// <param name="samples">16 bit, mono PCM örnekleri.</param>
    public WaveVoice(short[] samples, int sampleRate)
    {
        var format = new WaveFormat
        {
            FormatTag = 1,
            Channels = 1,
            SamplesPerSecond = sampleRate,
            AverageBytesPerSecond = sampleRate * 2,
            BlockAlign = 2,
            BitsPerSample = 16
        };
        if (waveOutOpen(out _device, WaveMapper, ref format, IntPtr.Zero, IntPtr.Zero, 0) != 0)
        {
            _device = IntPtr.Zero; // ses aygıtı yok: sessiz çalış
            return;
        }

        // Sürücü bu belleği arka planda okur; bu yüzden GC'nin taşıyamayacağı alanda tutulur.
        _data = Marshal.AllocHGlobal(samples.Length * 2);
        Marshal.Copy(samples, 0, _data, samples.Length);

        _header = Marshal.AllocHGlobal(Marshal.SizeOf<WaveHeader>());
        Marshal.StructureToPtr(new WaveHeader { Data = _data, BufferLength = samples.Length * 2 }, _header, false);

        if (waveOutPrepareHeader(_device, _header, Marshal.SizeOf<WaveHeader>()) != 0) Dispose();
    }

    public bool IsAvailable => _device != IntPtr.Zero;

    public bool IsPlaying =>
        IsAvailable && (Marshal.PtrToStructure<WaveHeader>(_header).Flags & HeaderInQueue) != 0;

    public void Play()
    {
        if (!IsAvailable) return;
        waveOutReset(_device);
        waveOutWrite(_device, _header, Marshal.SizeOf<WaveHeader>());
    }

    public void Dispose()
    {
        if (_device != IntPtr.Zero)
        {
            waveOutReset(_device);
            if (_header != IntPtr.Zero) waveOutUnprepareHeader(_device, _header, Marshal.SizeOf<WaveHeader>());
            waveOutClose(_device);
            _device = IntPtr.Zero;
        }

        if (_header != IntPtr.Zero) Marshal.FreeHGlobal(_header);
        if (_data != IntPtr.Zero) Marshal.FreeHGlobal(_data);
        _header = _data = IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveFormat
    {
        public short FormatTag;
        public short Channels;
        public int SamplesPerSecond;
        public int AverageBytesPerSecond;
        public short BlockAlign;
        public short BitsPerSample;
        public short ExtraSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        public IntPtr Data;
        public int BufferLength;
        public int BytesRecorded;
        public IntPtr User;
        public int Flags;
        public int Loops;
        public IntPtr Next;
        public IntPtr Reserved;
    }

    [DllImport("winmm.dll")]
    private static extern int waveOutOpen(out IntPtr device, int deviceId, ref WaveFormat format,
        IntPtr callback, IntPtr instance, int flags);

    [DllImport("winmm.dll")]
    private static extern int waveOutPrepareHeader(IntPtr device, IntPtr header, int size);

    [DllImport("winmm.dll")]
    private static extern int waveOutUnprepareHeader(IntPtr device, IntPtr header, int size);

    [DllImport("winmm.dll")]
    private static extern int waveOutWrite(IntPtr device, IntPtr header, int size);

    [DllImport("winmm.dll")]
    private static extern int waveOutReset(IntPtr device);

    [DllImport("winmm.dll")]
    private static extern int waveOutClose(IntPtr device);
}
