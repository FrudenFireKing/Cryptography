namespace CryptoLab3.Core;

/// <summary>
/// Режимы набивки: Apply добавляет набивку к данным произвольной длины,
/// Remove удаляет её. Все операции — чистые битовые/байтовые манипуляции.
/// </summary>
public static class Padding
{
    public static byte[] Apply(byte[] data, int blockSize, BlockPaddingMode mode, SimpleRandom? random = null)
    {
        if (blockSize < 1 || blockSize > 255)
            throw new ArgumentException("Размер блока для набивки должен быть в диапазоне 1..255");
        int remainder = data.Length % blockSize;
        int padLen = (mode == BlockPaddingMode.Zeros) ? (blockSize - remainder) % blockSize
                                                      : blockSize - remainder;
        var result = new byte[data.Length + padLen];
        Array.Copy(data, result, data.Length);
        switch (mode)
        {
            case BlockPaddingMode.Zeros:
                // нули дописываются по умолчанию (массив уже заполнен нулями).
                // ВНИМАНИЕ: длина не записывается, поэтому если исходные данные
                // заканчиваются нулями, Remove отрежет и их (см. Remove).
                break;

            case BlockPaddingMode.AnsiX923:
                // нули + последний байт = длина набивки
                result[^1] = (byte)padLen;
                break;

            case BlockPaddingMode.Pkcs7:
                // все padLen байтов = padLen
                for (int i = data.Length; i < result.Length; i++)
                    result[i] = (byte)padLen;
                break;

            case BlockPaddingMode.Iso10126:
                // случайные байты + последний байт = длина набивки
                if (padLen > 1)
                {
                    (random ?? new SimpleRandom()).NextBytes(
                        result.AsSpan(data.Length, padLen - 1));
                }
                result[^1] = (byte)padLen;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }
        return result;
    }

    public static byte[] Remove(byte[] data, int blockSize, BlockPaddingMode mode)
    {
        if (data.Length == 0 || data.Length % blockSize != 0)
            throw new ArgumentException("Длина данных должна быть кратна размеру блока");

        switch (mode)
        {
            case BlockPaddingMode.Zeros:
            {
                // Отрезаем все конечные нули. Необратимо, если исходные данные
                // сами заканчивались нулём (классическая проблема при расшифровке
                // файлов, например MP3: восстановление получается короче оригинала).
                int cut = 0;
                while (cut < data.Length && data[data.Length - 1 - cut] == 0) cut++;
                return data[..(data.Length - cut)];
            }
            case BlockPaddingMode.AnsiX923:
            {
                int padLen = data[^1];
                ValidatePadLen(padLen, data.Length, blockSize);
                for (int i = data.Length - padLen; i < data.Length - 1; i++)
                    if (data[i] != 0)
                        throw new InvalidDataException("Некорректная набивка ANSI X.923: не нулевые байты");
                return data[..(data.Length - padLen)];
            }
            case BlockPaddingMode.Iso10126:
            {
                // содержимое случайных байтов не проверяется — они случайны по определению
                int padLen = data[^1];
                ValidatePadLen(padLen, data.Length, blockSize);
                return data[..(data.Length - padLen)];
            }
            case BlockPaddingMode.Pkcs7:
            {
                int padLen = data[^1];
                ValidatePadLen(padLen, data.Length, blockSize);
                for (int i = data.Length - padLen; i < data.Length; i++)
                    if (data[i] != padLen)
                        throw new InvalidDataException("Некорректная набивка PKCS#7");
                return data[..(data.Length - padLen)];
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }

    private static void ValidatePadLen(int padLen, int dataLength, int blockSize)
    {
        if (padLen < 1 || padLen > blockSize || padLen > dataLength)
            throw new InvalidDataException($"Недопустимая длина набивки: {padLen}");
    }
}
