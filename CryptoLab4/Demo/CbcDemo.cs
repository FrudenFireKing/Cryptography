using CryptoLab4.Core;

namespace CryptoLab4.Demo;

/// <summary>
/// Минимальные вспомогательные средства демонстрации задания 2:
/// набивка PKCS#7, шифрование/расшифрование CBC поверх любого
/// ISymmetricCipher (готовый CipherContext из лабораторной №1 можно
/// использовать так же — здесь CBC показан явно, чтобы шаги протокола
/// были видны построчно).
/// </summary>
public static class CbcDemo
{
    public static byte[] Xor(byte[] a, byte[] b)
    {
        int length = Math.Min(a.Length, b.Length);
        var result = new byte[length];
        for (int i = 0; i < length; i++)
        {
            result[i] = (byte)(a[i] ^ b[i]);
        }
        return result;
    }

    /// <summary>Набивка PKCS#7: дописать N байтов со значением N, где N = blockSize - len mod blockSize.</summary>
    public static byte[] ApplyPkcs7(byte[] data, int blockSize)
    {
        int padding = blockSize - data.Length % blockSize;
        var padded = new byte[data.Length + padding];
        Array.Copy(data, padded, data.Length);
        for (int i = data.Length; i < padded.Length; i++)
        {
            padded[i] = (byte)padding;
        }
        return padded;
    }

    /// <summary>Удаление набивки PKCS#7 с контролем корректности значений.</summary>
    public static byte[] RemovePkcs7(byte[] data, int blockSize)
    {
        if (data.Length == 0 || data.Length % blockSize != 0)
        {
            throw new InvalidDataException("Длина данных не кратна размеру блока");
        }
        int padding = data[^1];
        if (padding < 1 || padding > blockSize)
        {
            throw new InvalidDataException("Некорректная набивка PKCS#7");
        }
        for (int i = data.Length - padding; i < data.Length; i++)
        {
            if (data[i] != padding)
            {
                throw new InvalidDataException("Некорректная набивка PKCS#7");
            }
        }
        var result = new byte[data.Length - padding];
        Array.Copy(data, result, result.Length);
        return result;
    }

    /// <summary>Шифрование CBC: c_i = E(p_i XOR c_{i-1}), c_0 = E(p_0 XOR IV).</summary>
    public static byte[] Encrypt(ISymmetricCipher cipher, byte[] iv, byte[] plaintext)
    {
        int blockSize = cipher.BlockSize;
        byte[] data = ApplyPkcs7(plaintext, blockSize);
        var ciphertext = new byte[data.Length];
        byte[] previous = iv;
        for (int offset = 0; offset < data.Length; offset += blockSize)
        {
            var block = new byte[blockSize];
            Array.Copy(data, offset, block, 0, blockSize);
            byte[] toEncrypt = Xor(block, previous);
            byte[] encrypted = cipher.EncryptBlock(toEncrypt);
            Array.Copy(encrypted, 0, ciphertext, offset, blockSize);
            previous = encrypted;
        }
        return ciphertext;
    }

    /// <summary>Расшифрование CBC: p_i = D(c_i) XOR c_{i-1}.</summary>
    public static byte[] Decrypt(ISymmetricCipher cipher, byte[] iv, byte[] ciphertext)
    {
        int blockSize = cipher.BlockSize;
        if (ciphertext.Length == 0 || ciphertext.Length % blockSize != 0)
        {
            throw new InvalidDataException("Длина шифртекста не кратна размеру блока");
        }
        var plaintext = new byte[ciphertext.Length];
        byte[] previous = iv;
        for (int offset = 0; offset < ciphertext.Length; offset += blockSize)
        {
            var block = new byte[blockSize];
            Array.Copy(ciphertext, offset, block, 0, blockSize);
            byte[] decrypted = cipher.DecryptBlock(block);
            byte[] result = Xor(decrypted, previous);
            Array.Copy(result, 0, plaintext, offset, blockSize);
            previous = block;
        }
        return RemovePkcs7(plaintext, blockSize);
    }
}
