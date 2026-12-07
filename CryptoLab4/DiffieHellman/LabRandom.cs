using System.Diagnostics;
using System.Numerics;

namespace CryptoLab4.DiffieHellman;

/// <summary>
/// Самописный генератор псевдослучайных чисел xorshift64* (та же схема, что
/// и в предыдущих лабораторных). Используется для закрытых экспонент сторон,
/// случайных IV и свидетелей теста Миллера–Рабина; для криптографического
/// применения в реальных системах требуется ГСЧ с энтропией ОС.
/// </summary>
public sealed class LabRandom
{
    private ulong _state;

    public LabRandom()
    {
        ulong seed = (ulong)Environment.TickCount64 * 2685821657736338717UL
                     ^ (ulong)Environment.ProcessId
                     ^ (ulong)Stopwatch.GetTimestamp();
        _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
    }

    public LabRandom(ulong seed)
    {
        _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
    }

    /// <summary>Очередное 64-битное слово xorshift64*.</summary>
    public ulong NextULong()
    {
        ulong x = _state;
        x ^= x >> 12;
        x ^= x << 25;
        x ^= x >> 27;
        _state = x;
        return x * 2685821657736338717UL;
    }

    /// <summary>Заполнение массива случайными байтами.</summary>
    public void NextBytes(byte[] buffer, int count)
    {
        int written = 0;
        while (written < count)
        {
            ulong word = NextULong();
            for (int i = 0; i < 8 && written < count; i++)
            {
                buffer[written++] = (byte)(word >> (8 * i));
            }
        }
    }

    /// <summary>Случайное число из отрезка [minInclusive, maxInclusive] методом отбрасывания.</summary>
    public BigInteger NextBigIntegerInRange(BigInteger minInclusive, BigInteger maxInclusive)
    {
        if (maxInclusive < minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxInclusive));
        }

        BigInteger count = maxInclusive - minInclusive + 1;
        int byteLength = (int)((count.GetBitLength() + 7) / 8);
        var buffer = new byte[byteLength + 1]; // последний байт = 0 гарантирует положительность
        while (true)
        {
            NextBytes(buffer, byteLength);
            buffer[byteLength] = 0;
            var value = new BigInteger(buffer); // массив трактуется как little-endian
            if (value < count)
            {
                return minInclusive + value;
            }
        }
    }
}
