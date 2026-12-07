using System.Numerics;

namespace CryptoLab4.DiffieHellman;

/// <summary>
/// Преобразование общего секрета Диффи–Хеллмана в байтовые ключи
/// симметричных шифров DES и Rijndael.
///
/// Готовые реализации не применяются: вместо хеш-функций используется
/// простая XOR-свёртка (fold) беззнакового представления секрета.
/// Каждый байт ключа является XOR нескольких байтов секрета; для
/// равномерно распределённого секрета полученные байты также равномерны.
/// В промышленных системах применяются KDF (HKDF, NIST SP 800-108).
/// </summary>
public static class KeyDerivation
{
    /// <summary>
    /// Беззнаковое представление неотрицательного BigInteger в порядке
    /// старших байтов вперёд (big-endian) без лишних нулей.
    /// </summary>
    public static byte[] ToUnsignedBigEndian(BigInteger value)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }
        if (value.IsZero)
        {
            return new byte[] { 0 };
        }

        byte[] littleEndian = value.ToByteArray(); // little-endian, возможно с нулевым знаковым байтом
        int significant = littleEndian.Length - 1;
        while (significant > 0 && littleEndian[significant] == 0)
        {
            significant--;
        }

        var bigEndian = new byte[significant + 1];
        for (int i = 0; i <= significant; i++)
        {
            bigEndian[i] = littleEndian[significant - i];
        }
        return bigEndian;
    }

    /// <summary>
    /// XOR-свёртка массива байтов в ключ заданной длины:
    /// key[i] = XOR всех data[j], где j = i (mod data.Length).
    /// </summary>
    public static byte[] Fold(byte[] data, int keyLength)
    {
        if (keyLength <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(keyLength));
        }

        var key = new byte[keyLength];
        for (int i = 0; i < data.Length; i++)
        {
            key[i % keyLength] ^= data[i];
        }
        return key;
    }

    /// <summary>Ключ длины keyLength байт из общего секрета Диффи–Хеллмана.</summary>
    public static byte[] DeriveKey(BigInteger sharedSecret, int keyLength)
    {
        return Fold(ToUnsignedBigEndian(sharedSecret), keyLength);
    }

    /// <summary>Шестнадцатеричное представление массива байтов (заглавными буквами).</summary>
    public static string ToHex(byte[] data)
    {
        return Convert.ToHexString(data);
    }

    /// <summary>Разбор шестнадцатеричной строки в массив байтов.</summary>
    public static byte[] FromHex(string hex)
    {
        return Convert.FromHexString(hex);
    }
}
