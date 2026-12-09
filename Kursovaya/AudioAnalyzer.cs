using System;
using System.Numerics;
using MathNet.Numerics.IntegralTransforms;
using NAudio.Wave;

namespace Kursovaya
{
    /// <summary>
    /// Класс для работы со звуком (тюнер)
    /// </summary>
    public class AudioAnalyzer
    {
        private WaveInEvent _waveIn;
        private readonly int _sampleRate = 44100;
        private readonly int _fftSize = 8192; 
        private readonly double[] _ringBuffer;
        private int _writeIndex = 0;
        private int _samplesCollected = 0;

      
        private const double SilenceThreshold = 0.001;

        public event Action<double> FrequencyDetected;

        public AudioAnalyzer()
        {
            _ringBuffer = new double[_fftSize];
        }

        /// <summary>
        /// Метод начала работы тюнера
        /// </summary>
        public void Start()
        {
            _samplesCollected = 0;
            _writeIndex = 0;
            Array.Clear(_ringBuffer, 0, _ringBuffer.Length);
            for (int i = 0; i < WaveInEvent.DeviceCount; i++)
                System.Diagnostics.Debug.WriteLine($"Устройство {i}: {WaveInEvent.GetCapabilities(i).ProductName}");
            _waveIn = new WaveInEvent
            {
                DeviceNumber = 0,
                WaveFormat = new WaveFormat(_sampleRate, 1),
                BufferMilliseconds = 50
            };
            _waveIn.DataAvailable += OnDataAvailable;
            _waveIn.StartRecording();
        }

        /// <summary>
        /// Метод окончания работы тюнера
        /// </summary>
        public void Stop()
        {
            if (_waveIn != null)
            {
                _waveIn.DataAvailable -= OnDataAvailable;
                _waveIn.StopRecording();
                _waveIn.Dispose();
                _waveIn = null;
            }
        }

        private void OnDataAvailable(object sender, WaveInEventArgs e)
        {
            int sampleCount = e.BytesRecorded / 2;
            double sumSquares = 0;

            for (int i = 0; i < sampleCount; i++)
            {
                short sample = BitConverter.ToInt16(e.Buffer, i * 2);
                double normalized = sample / 32768.0;

                _ringBuffer[_writeIndex] = normalized;
                _writeIndex = (_writeIndex + 1) % _fftSize;
                if (_samplesCollected < _fftSize)
                    _samplesCollected++;

                sumSquares += normalized * normalized;
            }

            // Среднеквадратичное значение (RMS) текущего блока
            double rms = sampleCount > 0 ? Math.Sqrt(sumSquares / sampleCount) : 0;
            System.Diagnostics.Debug.WriteLine($"rms = {rms:F5}");

            // Если тишина или слишком слабый сигнал — сообщаем 0 Гц
            if (rms < SilenceThreshold)
            {
                FrequencyDetected?.Invoke(0);
                return;
            }
            

            // Ждем, пока накопится достаточно данных для FFT
            if (_samplesCollected < _fftSize)
                return;

            // Собираем окно в хронологическом порядке из кольцевого буфера
            double[] windowData = new double[_fftSize];
            for (int i = 0; i < _fftSize; i++)
            {
                int idx = (_writeIndex + i) % _fftSize;
                windowData[i] = _ringBuffer[idx];
            }

            double frequency = DetectPitch(windowData);
            System.Diagnostics.Debug.WriteLine($"freq = {frequency:F2}");

            if (frequency >= 65.0 && frequency <= 400.0)
            {
                FrequencyDetected?.Invoke(frequency);
            }
            else
            {
                FrequencyDetected?.Invoke(0);
            }
        }
        /// <summary>
        /// Нахождение сигнала
        /// </summary>
        /// <param name="samples"></param>
        /// <returns></returns>
        private double DetectPitch(double[] samples)
        {
            // YIN: ищем период сигнала, а не самый громкий пик спектра (он на E2/A2 попадает на гармонику)
            const double minFreq = 70.0, maxFreq = 450.0, threshold = 0.20;
            int maxLag = (int)(_sampleRate / minFreq);   // ~630
            int minLag = (int)(_sampleRate / maxFreq);   // ~98
            int window = 3072;
            int start = samples.Length - window - maxLag - 1; // берём самые свежие отсчёты

            double[] cmnd = new double[maxLag + 1];
            cmnd[0] = 1.0;
            double running = 0;
            for (int tau = 1; tau <= maxLag; tau++)
            {
                double sum = 0;
                for (int j = 0; j < window; j++)
                {
                    double d = samples[start + j] - samples[start + j + tau];
                    sum += d * d;
                }
                running += sum;
                cmnd[tau] = running > 1e-12 ? sum * tau / running : 1.0;
            }

            // первый провал ниже порога, внутри него берём самый глубокий отсчёт
            int best = -1;
            for (int tau = minLag; tau < maxLag; tau++)
            {
                if (cmnd[tau] < threshold)
                {
                    best = tau;
                    while (tau < maxLag && cmnd[tau] < threshold)
                    {
                        if (cmnd[tau] < cmnd[best]) best = tau;
                        tau++;
                    }
                    break;
                }
            }
            if (best < 0 || best >= maxLag) return 0;

            // параболическая интерполяция для точности
            double s0 = cmnd[best - 1], s1 = cmnd[best], s2 = cmnd[best + 1];
            double denom = 2.0 * (2.0 * s1 - s2 - s0);
            double lag = best + (Math.Abs(denom) > 1e-12 ? (s2 - s0) / denom : 0.0);

            return _sampleRate / lag;
        }
    }
}   