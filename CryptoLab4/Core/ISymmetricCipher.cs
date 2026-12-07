namespace CryptoLab4.Core;

/// <summary>
/// 1.2.3. Интерфейс [де]шифрования симметричным алгоритмом.
/// Раундовые ключи настраиваются отдельным методом SetKey (ключ — массив байтов)
/// и переиспользуются для [де]шифрования различных блоков данных.
/// </summary>
public interface ISymmetricCipher
{
    /// <summary>Размер блока алгоритма в байтах.</summary>
    int BlockSize { get; }

    /// <summary>Настройка раундовых ключей по ключу [де]шифрования.</summary>
    void SetKey(byte[] key);

    /// <summary>Шифрование одного блока (длина входа равна BlockSize).</summary>
    byte[] EncryptBlock(byte[] block);

    /// <summary>Дешифрование одного блока (длина входа равна BlockSize).</summary>
    byte[] DecryptBlock(byte[] block);
}
