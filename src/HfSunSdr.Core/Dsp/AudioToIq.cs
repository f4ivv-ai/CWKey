// CWKey — skimmer sull'audio di ricezione (Yaesu FTDX101 / FTDX10 via FT-Control TCI)
// Copyright (C) 2026 F4IVV, basato su CWKey di IZ0JNY
// SPDX-License-Identifier: GPL-3.0-or-later

using System;

namespace HfSunSdr.Dsp
{
    /// <summary>
    /// Converts the radio's receive audio (real, mono, any sample rate) into a complex IQ stream
    /// at <see cref="OutRate"/> Hz, so the band skimmer can decode every CW signal in the audio
    /// passband of radios that send no IQ (Yaesu FTDX101 / FTDX10 over FT-Control TCI).
    ///
    /// Chain: resample to 8 kHz → shift by −<see cref="CenterAudioHz"/> (a quarter turn per sample)
    /// → complex low-pass ±1.95 kHz (removes the mirror image of the real audio)
    /// → interpolate ×6 to 48 kHz (same rate as the 48 kHz IQ mode, so FFT bins and DeepCW are unchanged)
    /// → shift up by 6 kHz, because the skimmer ignores the bins next to 0 Hz (the DC spike of a real SDR).
    /// Audio tone f maps to IQ offset f + <see cref="AudioOffsetHz"/>: audio 100…3900 Hz covers +4100…+7900 Hz.
    /// </summary>
    public sealed class AudioToIq
    {
        public const int BaseRate = 8000;
        public const int Up = 6;
        public const int OutRate = BaseRate * Up;
        /// <summary>Audio frequency placed at the centre of the IQ stream (BaseRate / 4).</summary>
        public const double CenterAudioHz = BaseRate / 4.0;
        /// <summary>Shift applied at 48 kHz (one eighth of a turn per sample).</summary>
        public const double ShiftHz = OutRate / 8.0;
        /// <summary>IQ offset of an audio tone: offset = audio + AudioOffsetHz.</summary>
        public const double AudioOffsetHz = ShiftHz - CenterAudioHz;
        private static readonly float[] Cos8 = { 1f, 0.70710678f, 0f, -0.70710678f, -1f, -0.70710678f, 0f, 0.70710678f };
        private static readonly float[] Sin8 = { 0f, 0.70710678f, 1f, 0.70710678f, 0f, -0.70710678f, -1f, -0.70710678f };
        private int _eighth;

        private StreamResampler? _rs;
        private int _inRate;
        private readonly float[] _h1;      // complex low-pass at 8 kHz
        private readonly float[] _h1i, _h1q;
        private int _p1;
        private readonly float[][] _poly;  // interpolation ×6, polyphase
        private readonly float[] _h2i, _h2q;
        private int _p2;
        private int _quarter;
        private float[] _out = new float[1024];

        public AudioToIq()
        {
            _h1 = LowPass(129, 1950.0 / BaseRate);
            _h1i = new float[_h1.Length * 2]; _h1q = new float[_h1.Length * 2];
            // interpolation filter at 48 kHz: pass ±2 kHz, stop from 6 kHz (first image)
            int taps = 66;   // multiple of Up
            var h2 = LowPass(taps, 2600.0 / OutRate);
            int per = taps / Up;
            _poly = new float[Up][];
            for (int ph = 0; ph < Up; ph++)
            {
                _poly[ph] = new float[per];
                for (int k = 0; k < per; k++) _poly[ph][k] = h2[k * Up + ph] * Up;
            }
            _h2i = new float[per * 2]; _h2q = new float[per * 2];
        }

        private static float[] LowPass(int n, double fcNorm)
        {
            var h = new float[n];
            double sum = 0;
            for (int i = 0; i < n; i++)
            {
                double k = i - (n - 1) / 2.0;
                double sinc = k == 0 ? 2 * fcNorm : Math.Sin(2 * Math.PI * fcNorm * k) / (Math.PI * k);
                double w = 0.54 - 0.46 * Math.Cos(2 * Math.PI * i / (n - 1));
                h[i] = (float)(sinc * w); sum += h[i];
            }
            for (int i = 0; i < n; i++) h[i] = (float)(h[i] / sum);
            return h;
        }

        /// <summary>
        /// Real audio in; returns interleaved IQ (I, Q, I, Q…) at <see cref="OutRate"/>, valid until the next call.
        /// <paramref name="pairs"/> receives the number of IQ pairs.
        /// </summary>
        public float[] Process(float[] audio, int count, int rate, out int pairs)
        {
            float[] x; int n;
            if (rate == BaseRate) { x = audio; n = count; }
            else
            {
                if (_rs == null || _inRate != rate) { _rs = new StreamResampler(rate, BaseRate); _inRate = rate; }
                x = _rs.Process(audio, count); n = x.Length;
            }
            int need = 2 * n * Up;
            if (_out.Length < need) _out = new float[need];
            int o = 0;
            int m = _h1.Length, per = _poly[0].Length;
            for (int i = 0; i < n; i++)
            {
                // × e^{−jπn/2}: shift audio CenterAudioHz down to 0 Hz
                float s = x[i], re, im;
                switch (_quarter & 3)
                {
                    case 0: re = s; im = 0; break;
                    case 1: re = 0; im = -s; break;
                    case 2: re = -s; im = 0; break;
                    default: re = 0; im = s; break;
                }
                _quarter++;
                _h1i[_p1] = re; _h1i[_p1 + m] = re;
                _h1q[_p1] = im; _h1q[_p1 + m] = im;
                _p1 = (_p1 + 1) % m;
                float zi = 0, zq = 0;
                for (int k = 0; k < m; k++) { float t = _h1[k]; zi += t * _h1i[_p1 + k]; zq += t * _h1q[_p1 + k]; }

                // ×6 interpolation (polyphase): newest sample at the end of the history window
                _h2i[_p2] = zi; _h2i[_p2 + per] = zi;
                _h2q[_p2] = zq; _h2q[_p2 + per] = zq;
                _p2 = (_p2 + 1) % per;
                for (int ph = 0; ph < Up; ph++)
                {
                    var h = _poly[ph];
                    float yi = 0, yq = 0;
                    // h[k] multiplies the sample k steps in the past
                    for (int k = 0; k < per; k++) { int j = _p2 + per - 1 - k; yi += h[k] * _h2i[j]; yq += h[k] * _h2q[j]; }
                    // × e^{+jπm/4}: up by ShiftHz
                    float c = Cos8[_eighth], sn = Sin8[_eighth];
                    _eighth = (_eighth + 1) & 7;
                    _out[o++] = yi * c - yq * sn; _out[o++] = yi * sn + yq * c;
                }
            }
            pairs = o / 2;
            return _out;
        }

        /// <summary>
        /// Frequency of the IQ centre for the skimmer: the dial shows the RF frequency that
        /// sounds at <paramref name="pitchHz"/>. CW-U: RF = dial + (f − pitch); CW-L: RF = dial − (f − pitch) (mirror).
        /// With offset = f + AudioOffsetHz: CW-U centre = dial − pitch − AudioOffsetHz; CW-L centre = dial + pitch + AudioOffsetHz.
        /// </summary>
        public static long CenterHz(long dialHz, double pitchHz, bool lowerSideband)
            => lowerSideband ? dialHz + (long)Math.Round(pitchHz + AudioOffsetHz)
                             : dialHz - (long)Math.Round(pitchHz + AudioOffsetHz);
    }
}
