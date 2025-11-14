using System;
using NAudio.Wave;
using NAudio.Dsp;

namespace MusicPlayer.Audio
{
    /// <summary>
    /// 频谱分析器 - 负责音频信号的快速傅里叶变换(FFT)分析
    /// 用于将时域音频信号转换为频域频谱数据，用于音频可视化
    /// </summary>
    public class SpectrumAnalyzer : ISampleProvider, IDisposable
    {
        private readonly ISampleProvider _source;          // 音频数据源
        private readonly int _channels;                  // 音频通道数
        private readonly int _sampleRate;                // 采样率
        private readonly int _fftLength;                 // FFT变换长度
        private readonly Complex[] _fftBuffer;           // FFT缓冲区
        private readonly float[] _lastSpectrum;         // 最新的频谱数据
        private readonly float[] _window;                // 汉宁窗函数，用于减少频谱泄漏
        private int _fftPos;                             // FFT缓冲区当前位置
        private readonly object _lock = new object();    // 线程安全锁

        /// <summary>音频格式信息</summary>
        public WaveFormat WaveFormat => _source.WaveFormat;
        
        /// <summary>获取当前频谱数据（线程安全）</summary>
        /// <returns>频谱数据数组，包含每个频率分量的幅度值</returns>
        public float[] GetSpectrum() 
        { 
            lock (_lock)
            {
                return (float[])_lastSpectrum.Clone();
            }
        }

        /// <summary>
        /// 频谱分析器构造函数
        /// </summary>
        /// <param name="source">音频数据源</param>
        /// <param name="fftLength">FFT变换长度，默认4096点（更高的长度提供更好的频率分辨率）</param>
        public SpectrumAnalyzer(ISampleProvider source, int fftLength = 4096)
        {
            _source = source;
            _channels = source.WaveFormat.Channels;
            _sampleRate = source.WaveFormat.SampleRate;
            _fftLength = fftLength;
            _fftBuffer = new Complex[fftLength];
            _lastSpectrum = new float[fftLength / 2];  // 只保留正频率部分（奈奎斯特定理）
            
            // 创建汉宁窗函数 - 用于减少频谱泄漏，提高频率分辨率
            // 汉宁窗公式：w(n) = 0.5 * (1 - cos(2πn/(N-1)))
            _window = new float[fftLength];
            for (int i = 0; i < fftLength; i++)
            {
                _window[i] = 0.5f * (1 - (float)Math.Cos(2 * Math.PI * i / (fftLength - 1)));
            }
        }

        /// <summary>
        /// 读取音频数据并进行频谱分析
        /// 实现ISampleProvider接口，同时处理音频播放和频谱计算
        /// </summary>
        public int Read(float[] buffer, int offset, int count)
        {
            // 从音频源读取原始音频数据
            int samplesRead = _source.Read(buffer, offset, count);

            // 处理音频数据用于频谱分析
            for (int i = 0; i < samplesRead; i += _channels)
            {
                // 混音多通道为单声道 - 简化频谱分析计算
                float sample = 0;
                for (int channel = 0; channel < _channels; channel++)
                {
                    if (i + channel < samplesRead)
                        sample += buffer[offset + i + channel];
                }
                sample /= _channels;

                // 将音频样本添加到FFT缓冲区（应用汉宁窗函数）
                // 窗函数可以减少频谱泄漏，提高频率分辨率
                _fftBuffer[_fftPos] = new Complex { X = sample * _window[_fftPos], Y = 0 };
                _fftPos++;

                // 当FFT缓冲区填满时执行FFT变换
                if (_fftPos >= _fftLength)
                {
                    _fftPos = 0;      // 重置缓冲区位置
                    ProcessFFT();      // 执行FFT频谱分析
                }
            }

            return samplesRead;
        }

        /// <summary>
        /// 执行FFT变换并计算频谱幅度
        /// 核心算法：将时域信号转换为频域表示
        /// </summary>
        private void ProcessFFT()
        {
            // 复制FFT缓冲区数据以避免在计算过程中被修改
            var fftData = new Complex[_fftLength];
            Array.Copy(_fftBuffer, fftData, _fftLength);
            
            // 使用简单的FFT实现（Cooley-Tukey算法）
            PerformFFT(fftData);

            // 计算频谱幅度（线程安全操作）
            // 频谱幅度 = sqrt(实部² + 虚部²)
            lock (_lock)
            {
                for (int i = 0; i < _lastSpectrum.Length; i++)
                {
                    _lastSpectrum[i] = (float)Math.Sqrt(fftData[i].X * fftData[i].X + fftData[i].Y * fftData[i].Y);
                }
            }
        }

        /// <summary>
        /// 执行快速傅里叶变换(FFT)的核心算法
        /// 使用Cooley-Tukey算法实现递归的蝶形计算
        /// 时间复杂度：O(n log n)，比直接DFT的O(n²)快得多
        /// </summary>
        /// <param name="buffer">复数缓冲区，包含待变换的时域信号</param>
        private void PerformFFT(Complex[] buffer)
        {
            int n = buffer.Length;
            if (n <= 1) return;

            // 位反转置换 - 将输入数据重新排列为FFT所需的顺序
            // 例如：输入索引[0,1,2,3,4,5,6,7] → 位反转后[0,4,2,6,1,5,3,7]
            int j = 0;
            for (int i = 1; i < n; i++)
            {
                int bit = n >> 1;
                while (j >= bit)
                {
                    j -= bit;
                    bit >>= 1;
                }
                j += bit;
                if (i < j)
                {
                    // 交换元素位置
                    (buffer[i], buffer[j]) = (buffer[j], buffer[i]);
                }
            }

            // Cooley-Tukey FFT算法 - 蝶形运算
            // 按变换长度分层计算：2点 → 4点 → 8点 → ... → n点
            for (int len = 2; len <= n; len <<= 1)  // len每次翻倍
            {
                // 计算旋转因子（旋转向量）
                // ω = e^(-2πi/len) = cos(2π/len) - i·sin(2π/len)
                double ang = -2 * Math.PI / len;
                Complex wlen = new Complex { X = (float)Math.Cos(ang), Y = (float)Math.Sin(ang) };
                
                // 对当前长度的每个分组进行蝶形运算
                for (int i = 0; i < n; i += len)
                {
                    Complex w = new Complex { X = 1, Y = 0 };  // 旋转因子初始值
                    
                    // 对每个分组内的元素进行蝶形运算
                    for (int k = 0; k < len / 2; k++)
                    {
                        // 蝶形运算公式：
                        // u = buffer[i+k] 
                        // v = buffer[i+k+len/2] * w
                        // 新buffer[i+k] = u + v
                        // 新buffer[i+k+len/2] = u - v
                        Complex u = buffer[i + k];
                        Complex v = ComplexMultiply(buffer[i + k + len / 2], w);
                        buffer[i + k] = ComplexAdd(u, v);
                        buffer[i + k + len / 2] = ComplexSubtract(u, v);
                        
                        // 更新旋转因子 w = w * wlen
                        w = ComplexMultiply(w, wlen);
                    }
                }
            }
        }

        /// <summary>复数加法：实部相加，虚部相加</summary>
        private Complex ComplexAdd(Complex a, Complex b)
        {
            return new Complex { X = a.X + b.X, Y = a.Y + b.Y };
        }

        /// <summary>复数减法：实部相减，虚部相减</summary>
        private Complex ComplexSubtract(Complex a, Complex b)
        {
            return new Complex { X = a.X - b.X, Y = a.Y - b.Y };
        }

        /// <summary>复数乘法：(a+bi)(c+di) = (ac-bd) + (ad+bc)i</summary>
        private Complex ComplexMultiply(Complex a, Complex b)
        {
            return new Complex 
            { 
                X = a.X * b.X - a.Y * b.Y, 
                Y = a.X * b.Y + a.Y * b.X 
            };
        }

        /// <summary>
        /// 释放资源，实现IDisposable接口
        /// 主要用于清理音频数据源占用的资源
        /// </summary>
        public void Dispose()
        {
            // 清理音频数据源资源（如果实现了IDisposable接口）
            if (_source is IDisposable disposableSource)
            {
                disposableSource.Dispose();
            }
            GC.SuppressFinalize(this);
        }
    }
}
