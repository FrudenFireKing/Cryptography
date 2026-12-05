namespace CryptoLab3.Core;

/// <summary>
/// Самописный генератор псевдослучайных чисел xorshift64*.
/// Используется исключительно для векторов инициализации, набивки ISO 10126,
/// псевдослучайных данных демонстрации и «случайных» многочленов EDF.
/// Готовые криптобиблиотеки не применяются.
/// </summary>
public sealed class SimpleRandom
{
    private ulong _state;

    public SimpleRandom(ulong seed = 0x9E3779B97F4A7C15UL)
    {
        _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
    }

    /// <summary>Очередное 64-битное псевдослучайное значение (xorshift64*).</summary>
    public ulong NextULong()
    {
        _state ^= _state >> 12;
        _state ^= _state << 25;
        _state ^= _state >> 27;
        return _state * 0x2545F4914F6CDD1DUL;
    }

    /// <summary>Случайный байт.</summary>
    public byte NextByte() => (byte)(NextULong() >> 24);

    /// <summary>Заполнение буфера случайными байтами.</summary>
    public void NextBytes(Span<byte> buffer)
    {
        for (int i = 0; i < buffer.Length; i++)
            buffer[i] = (byte)(NextULong() >> 24);
    }

    /// <summary>Массив случайных байтов заданной длины (детерминированный при фиксированном seed).</summary>
    public byte[] NextBytes(int length)
    {
        var result = new byte[length];
        NextBytes(result);
        return result;
    }
}
