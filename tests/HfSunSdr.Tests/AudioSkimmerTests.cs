using System;
using System.Linq;
using HfSunSdr.Dsp;
using HfSunSdr.Morse;
using Xunit;
using Xunit.Abstractions;

namespace HfSunSdr.Tests
{
    /// <summary>Skimmer fed from the receive audio of a radio without IQ (Yaesu FTDX101 / FTDX10 via FT-Control TCI).</summary>
    public class AudioSkimmerTests
    {
        private readonly ITestOutputHelper _out;
        public AudioSkimmerTests(ITestOutputHelper o) { _out = o; }

        private static readonly (double audioHz, double wpm, string text)[] Stations =
        {
            (450, 20, "CQ DE IK0ABC IK0ABC K"),
            (700, 26, "CQ TEST DL1XYZ DL1XYZ"),
            (1150, 30, "TEST OH2BH OH2BH"),
            (1900, 16, "CQ CQ DE F5XX K"),
            (2600, 24, "UA3AAA 5NN 001"),
            (3300, 34, "CQ DE EA4ZZ EA4ZZ K"),
        };

        private static float[] Audio(int rate, double seconds)
        {
            var x = new float[(int)(rate * seconds)];
            int seed = 1;
            foreach (var s in Stations)
            {
                var y = new MorseSynth { SampleRate = rate, PitchHz = s.audioHz, Wpm = s.wpm, Amplitude = 0.08, Seed = seed++, LeadInMs = 200 * seed }
                    .Generate("VVV " + s.text + " " + s.text);
                for (int i = 0; i < Math.Min(x.Length, y.Length); i++) x[i] += y[i];
            }
            var rnd = new Random(7);
            for (int i = 0; i < x.Length; i++) x[i] += (float)(0.01 * (rnd.NextDouble() * 2 - 1));
            return x;
        }

        [Theory]
        [InlineData(8000, false)]
        [InlineData(48000, false)]
        [InlineData(8000, true)]
        public void Decodes_every_station_in_the_audio_passband(int audioRate, bool cwl)
        {
            const long dial = 7_020_000;
            const double pitch = 700;
            var audio = Audio(audioRate, 24);
            var conv = new AudioToIq();
            var sk = new Skimmer(AudioToIq.OutRate) { CenterHz = AudioToIq.CenterHz(dial, pitch, cwl), Mirror = cwl };
            int block = audioRate / 50;   // 20 ms blocks, like the TCI audio stream
            var buf = new float[block];
            for (int i = 0; i + block <= audio.Length; i += block)
            {
                Array.Copy(audio, i, buf, 0, block);
                var iq = conv.Process(buf, block, audioRate, out int pairs);
                sk.Process(iq.AsSpan(0, 2 * pairs), pairs);
            }
            var chans = sk.Channels;
            foreach (var c in chans.Where(c => c.CharCount > 3)) _out.WriteLine($"{c.FrequencyHz,10} {c.Wpm,4:0} WPM  {c.Text}");
            foreach (var s in Stations)
            {
                long rf = cwl ? dial - (long)(s.audioHz - pitch) : dial + (long)(s.audioHz - pitch);
                string call = s.text.Split(' ').First(w => w.Any(char.IsDigit));
                Assert.True(chans.Any(c => Math.Abs(c.FrequencyHz - rf) < 60 && c.Text.Contains(call)),
                    $"{call} not decoded at {rf} Hz (audio {s.audioHz} Hz)");
            }
        }

        [Fact]
        public void Image_of_the_real_audio_is_rejected()
        {
            const int rate = 8000;
            var conv = new AudioToIq();
            var x = new float[rate];
            for (int i = 0; i < x.Length; i++) x[i] = (float)Math.Sin(2 * Math.PI * 1000 * i / rate);
            var iq = conv.Process(x, x.Length, rate, out int pairs);
            // tone 1000 Hz → +5000 Hz; image of the real audio would be at +3000 Hz
            double Power(double f)
            {
                double re = 0, im = 0;
                for (int p = pairs / 2; p < pairs; p++)
                {
                    double w = -2 * Math.PI * f * p / AudioToIq.OutRate;
                    re += iq[2 * p] * Math.Cos(w) - iq[2 * p + 1] * Math.Sin(w);
                    im += iq[2 * p] * Math.Sin(w) + iq[2 * p + 1] * Math.Cos(w);
                }
                return re * re + im * im;
            }
            double wanted = Power(1000 + AudioToIq.AudioOffsetHz), image = Power(-1000 + AudioToIq.AudioOffsetHz), above = Power(0);
            _out.WriteLine($"wanted {10 * Math.Log10(wanted):0.0} dB, image {10 * Math.Log10(image / wanted):0.0} dBc, 0 Hz {10 * Math.Log10(above / wanted):0.0} dBc");
            Assert.True(image < wanted * 1e-5, "image not rejected by 50 dB");
            Assert.True(above < wanted * 1e-5, "energy at 0 Hz");
        }
    }
}
