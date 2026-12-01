using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NAudio.Wave;
using MathNet.Numerics.IntegralTransforms;
using System.Numerics;

namespace Kursovaya
{
    public class AudioAnalyzer
    {
        private WaveInEvent _waveIn;
        private int _sampleRate = 44100;
        private int _bufferSize = 4096;

        public event Action<double> FrequencyDetected;

        public void Start()
        {
            _waveIn = new WaveInEvent();
            _waveIn.DeviceNumber = 0; // Микрофон по умолчанию
            _waveIn.WaveFormat = new WaveFormat(_sampleRate, 1);
            _waveIn.BufferMilliseconds = 50; // Частота обновления (20 раз в секунду)

            _waveIn.DataAvailable += OnDataAvailable;
            _waveIn.StartRecording();
        }
        public void Stop()
        {
            if (_waveIn != null)
            {
                _waveIn.StopRecording();
                _waveIn.Dispose();
                _waveIn = null;
            }
        }
        private void OnDataAvailable(object sender, WaveInEventArgs e)
        {
            // Переводим байты в массив double
            double[] samples = new double[e.Buffer.Length / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short sample = BitConverter.ToInt16(e.Buffer, i * 2);
                samples[i] = sample / 32768.0;
            }

            // Анализируем частоту
            double frequency = DetectPitch(samples);

            // Если частота адекватная (не шум), отправляем её
            if (frequency > 20 && frequency < 1000) // Отсекаем инфразвук и высокочастотный шум
            {
                FrequencyDetected?.Invoke(frequency);
            }
        }

        // Алгоритм определения частоты (через FFT)
        private double DetectPitch(double[] samples)
        {
            // 1. Применяем оконную функцию Ханна (уменьшает "размазывание" спектра)
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= 0.5 * (1 - Math.Cos(2 * Math.PI * i / (samples.Length - 1)));
            }

            // 2. Готовим данные для FFT
            Complex[] complexSamples = new Complex[samples.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                complexSamples[i] = new Complex(samples[i], 0);
            }

            // 3. Выполняем FFT
            Fourier.Forward(complexSamples, FourierOptions.NoScaling);

            // 4. Ищем пик (максимальную амплитуду)
            double maxAmplitude = 0;
            int maxIndex = 0;
            for (int i = 1; i < complexSamples.Length / 2; i++) // Берем только первую половину (до Найквиста)
            {
                // Переводим индекс в частоту для проверки
                double currentFreq = (double)i * _sampleRate / samples.Length;

                // ИГНОРИРУЕМ ВСЁ, ЧТО ВЫШЕ 400 Гц (чтобы не ловить обертоны E4/G4)
                if (currentFreq > 400)
                    continue;

                double amplitude = complexSamples[i].Magnitude;
                if (amplitude > maxAmplitude)
                {
                    maxAmplitude = amplitude;
                    maxIndex = i;
                }
            }
            // 5. Переводим индекс в частоту
            double frequency = (double)maxIndex * _sampleRate / samples.Length;
            return frequency;
        }
    }
}

    

