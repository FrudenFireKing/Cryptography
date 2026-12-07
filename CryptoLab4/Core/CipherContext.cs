namespace CryptoLab4.Core;

/// <summary>
/// 1.2.4 / работа №3 п. 3. Контекст выполнения симметричного криптографического
/// алгоритма: [де]шифрование данных произвольной длины заданным ключом с
/// поддержкой одного из режимов шифрования (ECB, CBC, PCBC, CFB, OFB, CTR,
/// Random Delta) и одного из режимов набивки (Zeros, ANSI X.923, PKCS7, ISO 10126).
/// Параметры конструктора: алгоритм (реализация ISymmetricCipher), ключ, режим
/// шифрования, режим набивки, вектор инициализации (опционально), дополнительные
/// параметры режима (переменное число аргументов). Где возможно, вычисления
/// распараллелены; операции шифрования/дешифрования выполняются асинхронно.
/// </summary>
public sealed class CipherContext
{
    private readonly ISymmetricCipher _cipher;
    private readonly BlockCipherMode _mode;
    private readonly BlockPaddingMode _padding;
    private readonly byte[] _iv;
    private readonly SimpleRandom _random;
    private readonly ulong _delta;

    public BlockCipherMode Mode => _mode;
    public BlockPaddingMode PaddingMode => _padding;
    public int BlockSize => _cipher.BlockSize;

    /// <param name="cipher">реализация интерфейса 1.2.3 (например, RijndaelCipher)</param>
    /// <param name="key">ключ [де]шифрования</param>
    /// <param name="mode">режим шифрования</param>
    /// <param name="padding">режим набивки</param>
    /// <param name="iv">вектор инициализации: для всех режимов, кроме ECB, должен иметь
    /// длину BlockSize (или null — тогда генерируется случайно)</param>
    /// <param name="extra">дополнительные параметры режима: для RandomDelta — шаг
    /// счётчика (ulong, по умолчанию 1); далее — seed генератора (ulong)</param>
    public CipherContext(ISymmetricCipher cipher, byte[] key, BlockCipherMode mode,
        BlockPaddingMode padding, byte[]? iv = null, params object[] extra)
    {
        _cipher = cipher ?? throw new ArgumentNullException(nameof(cipher));
        if (key.Length == 0) throw new ArgumentException("Ключ не может быть пустым");
        _mode = mode;
        _padding = padding;

        ulong seed = 0x9E3779B97F4A7C15UL;
        ulong delta = 1;
        bool deltaSet = false;
        foreach (var p in extra)
        {
            if (p is ulong value)
            {
                if (!deltaSet) { delta = value == 0 ? 1 : value; deltaSet = true; }
                else seed = value;
            }
        }
        _delta = delta;

        _random = new SimpleRandom(seed);
        _iv = new byte[_cipher.BlockSize];
        if (iv != null)
        {
            if (iv.Length != _cipher.BlockSize)
                throw new ArgumentException($"Длина IV должна равняться размеру блока ({_cipher.BlockSize} байт)");
            Array.Copy(iv, _iv, iv.Length);
        }
        else if (mode != BlockCipherMode.Ecb)
        {
            _random.NextBytes(_iv); // IV по умолчанию — случайный
        }

        _cipher.SetKey(key); // расширение ключа выполняется один раз, раундовые ключи переиспользуются
    }

    /// <summary>Вектор инициализации контекста.</summary>
    public byte[] Iv => (byte[])_iv.Clone();

    // ------------------------------------------------------------------ вспомогательные операции

    private static void XorInto(byte[] target, int offset, byte[] src)
    {
        for (int i = 0; i < src.Length; i++) target[offset + i] ^= src[i];
    }

    /// <summary>
    /// Прибавление addend (до 2^64−1) к big-endian счётчику по модулю 2^(8·len).
    /// Используются только сдвиги, сложение и маскирование.
    /// </summary>
    private static void AddBytes(byte[] counter, ulong addend)
    {
        ulong remaining = addend;
        for (int i = counter.Length - 1; i >= 0 && remaining != 0; i--)
        {
            ulong sum = (ulong)counter[i] + (remaining & 0xFF);
            counter[i] = (byte)sum;
            remaining = (remaining >> 8) + (sum >> 8); // перенос байтового сложения
        }
    }

    /// <summary>Запись ulong в последние 8 байтов big-endian блока (остальные байты — нули).</summary>
    private static void WriteUlongBe(byte[] block, ulong value)
    {
        for (int i = 0; i < 8; i++)
            block[block.Length - 1 - i] = (byte)(value >> (8 * i));
    }

    /// <summary>Чтение ulong из последних min(8, len) байтов big-endian блока.</summary>
    private static ulong ReadUlongBe(byte[] block)
    {
        ulong v = 0;
        int n = Math.Min(8, block.Length);
        for (int i = block.Length - n; i < block.Length; i++)
            v = (v << 8) | block[i];
        return v;
    }

    // ------------------------------------------------------------------ ECB

    private byte[] TransformEcb(byte[] data, bool encrypt)
    {
        var result = new byte[data.Length];
        Parallel.For(0, data.Length / BlockSize, i =>
        {
            int off = i * BlockSize;
            var block = encrypt
                ? _cipher.EncryptBlock(data[off..(off + BlockSize)])
                : _cipher.DecryptBlock(data[off..(off + BlockSize)]);
            block.CopyTo(result, off);
        });
        return result;
    }

    // ------------------------------------------------------------------ CBC

    private byte[] EncryptCbc(byte[] data)
    {
        var result = new byte[data.Length];
        var prev = (byte[])_iv.Clone();
        for (int i = 0; i < data.Length / BlockSize; i++)
        {
            int off = i * BlockSize;
            for (int j = 0; j < BlockSize; j++) result[off + j] = (byte)(data[off + j] ^ prev[j]);
            var enc = _cipher.EncryptBlock(result[off..(off + BlockSize)]);
            enc.CopyTo(result, off);
            prev = enc;
        }
        return result;
    }

    private byte[] DecryptCbc(byte[] data)
    {
        // Расшифрование CBC распараллеливается: E(C_i) не зависит от соседних блоков
        var decrypted = new byte[data.Length];
        Parallel.For(0, data.Length / BlockSize, i =>
        {
            int off = i * BlockSize;
            var dec = _cipher.DecryptBlock(data[off..(off + BlockSize)]);
            dec.CopyTo(decrypted, off);
        });
        var result = new byte[data.Length];
        var prev = (byte[])_iv.Clone();
        for (int i = 0; i < data.Length / BlockSize; i++)
        {
            int off = i * BlockSize;
            for (int j = 0; j < BlockSize; j++) result[off + j] = (byte)(decrypted[off + j] ^ prev[j]);
            prev = data[off..(off + BlockSize)].ToArray();
        }
        return result;
    }

    // ------------------------------------------------------------------ PCBC

    private byte[] EncryptPcbc(byte[] data)
    {
        var result = new byte[data.Length];
        var prevC = (byte[])_iv.Clone();
        var prevP = new byte[BlockSize];
        for (int i = 0; i < data.Length / BlockSize; i++)
        {
            int off = i * BlockSize;
            var plainBlock = data[off..(off + BlockSize)].ToArray();
            var feed = new byte[BlockSize];
            for (int j = 0; j < BlockSize; j++) feed[j] = (byte)(plainBlock[j] ^ prevP[j] ^ prevC[j]);
            var enc = _cipher.EncryptBlock(feed);
            enc.CopyTo(result, off);
            prevC = enc;
            prevP = plainBlock;
        }
        return result;
    }

    private byte[] DecryptPcbc(byte[] data)
    {
        var result = new byte[data.Length];
        var prevC = (byte[])_iv.Clone();
        var prevP = new byte[BlockSize];
        for (int i = 0; i < data.Length / BlockSize; i++)
        {
            int off = i * BlockSize;
            var dec = _cipher.DecryptBlock(data[off..(off + BlockSize)]);
            var plain = new byte[BlockSize];
            for (int j = 0; j < BlockSize; j++) plain[j] = (byte)(dec[j] ^ prevC[j] ^ prevP[j]);
            plain.CopyTo(result, off);
            prevP = plain;
            prevC = data[off..(off + BlockSize)].ToArray();
        }
        return result;
    }

    // ------------------------------------------------------------------ CFB (полный блок)

    private byte[] EncryptCfb(byte[] data)
    {
        var result = new byte[data.Length];
        var shift = (byte[])_iv.Clone();
        for (int i = 0; i < data.Length / BlockSize; i++)
        {
            int off = i * BlockSize;
            var enc = _cipher.EncryptBlock(shift); // s_i = E(C_{i-1}); s_0 = E(IV)
            for (int j = 0; j < BlockSize; j++) result[off + j] = (byte)(data[off + j] ^ enc[j]);
            // в регистр подаётся только что полученный ШИФРТЕКСТ
            Array.Copy(result, off, shift, 0, BlockSize);
        }
        return result;
    }

    private byte[] DecryptCfb(byte[] data)
    {
        // Расшифрование CFB распараллеливается: гамма E(C_{i-1}) считается независимо
        var keystream = new byte[data.Length];
        Parallel.For(0, data.Length / BlockSize, i =>
        {
            byte[] prev = i == 0 ? (byte[])_iv.Clone() : data[((i - 1) * BlockSize)..(i * BlockSize)];
            var enc = _cipher.EncryptBlock(prev);
            enc.CopyTo(keystream, i * BlockSize);
        });
        var result = new byte[data.Length];
        Array.Copy(data, result, data.Length);
        XorInto(result, 0, keystream);
        return result;
    }

    // ------------------------------------------------------------------ OFB / CTR / Random Delta

    private byte[] OfbKeystreamXor(byte[] data)
    {
        // Гамма s_{i+1} = E(s_i), s_0 = IV не зависит от данных —
        // шифрование и расшифрование совпадают; гамма генерируется последовательно
        var result = (byte[])data.Clone();
        var shift = (byte[])_iv.Clone();
        for (int i = 0; i < data.Length / BlockSize; i++)
        {
            var enc = _cipher.EncryptBlock(shift); // s_{i+1} = E(s_i)
            shift = enc;
            int off = i * BlockSize;
            for (int j = 0; j < BlockSize; j++) result[off + j] ^= enc[j];
        }
        return result;
    }

    private byte[] TransformCtr(byte[] data, byte[] ivBase, ulong step, bool withHeader, int headerLen)
    {
        var result = new byte[withHeader ? headerLen + data.Length : data.Length];
        if (withHeader)
        {
            Array.Copy(ivBase, result, ivBase.Length);           // заголовок: IV
            var deltaBlock = new byte[BlockSize];
            WriteUlongBe(deltaBlock, step);                      // затем шаг счётчика
            Array.Copy(deltaBlock, 0, result, ivBase.Length, BlockSize);
        }
        Parallel.For(0, data.Length / BlockSize, i =>
        {
            var counter = (byte[])ivBase.Clone();
            AddBytes(counter, step * (ulong)i); // C_i = IV + i·step (mod 2^(8·bs))
            var enc = _cipher.EncryptBlock(counter);
            int srcOff = i * BlockSize;
            int dstOff = (withHeader ? headerLen : 0) + srcOff;
            for (int j = 0; j < BlockSize; j++) result[dstOff + j] = (byte)(data[srcOff + j] ^ enc[j]);
        });
        return result;
    }

    private byte[] EncryptRandomDelta(byte[] data)
    {
        // заголовок: IV (BlockSize) + delta (BlockSize, big-endian в младших 8 байтах)
        return TransformCtr(data, _iv, _delta, withHeader: true, headerLen: 2 * BlockSize);
    }

    private byte[] DecryptRandomDelta(byte[] data)
    {
        var iv = data[..BlockSize];
        ulong delta = ReadUlongBe(data[BlockSize..(2 * BlockSize)]);
        if (delta == 0) delta = 1;
        var body = data[(2 * BlockSize)..];
        return TransformCtr(body, iv, delta, withHeader: false, headerLen: 0);
    }

    private byte[] EncryptCtr(byte[] data) => TransformCtr(data, _iv, 1UL, withHeader: false, headerLen: 0);

    // ------------------------------------------------------------------ публичный API

    /// <summary>Шифрование массива байтов произвольной длины.</summary>
    public byte[] Encrypt(byte[] data)
    {
        var padded = Padding.Apply(data, BlockSize, _padding, _random);
        return _mode switch
        {
            BlockCipherMode.Ecb         => TransformEcb(padded, encrypt: true),
            BlockCipherMode.Cbc         => EncryptCbc(padded),
            BlockCipherMode.Pcbc        => EncryptPcbc(padded),
            BlockCipherMode.Cfb         => EncryptCfb(padded),
            BlockCipherMode.Ofb         => OfbKeystreamXor(padded),
            BlockCipherMode.Ctr         => EncryptCtr(padded),
            BlockCipherMode.RandomDelta => EncryptRandomDelta(padded),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    /// <summary>Дешифрование массива байтов произвольной длины.</summary>
    public byte[] Decrypt(byte[] data)
    {
        byte[] raw = _mode switch
        {
            BlockCipherMode.Ecb         => TransformEcb(data, encrypt: false),
            BlockCipherMode.Cbc         => DecryptCbc(data),
            BlockCipherMode.Pcbc        => DecryptPcbc(data),
            BlockCipherMode.Cfb         => DecryptCfb(data),
            BlockCipherMode.Ofb         => OfbKeystreamXor(data), // OFB: та же гамма
            BlockCipherMode.Ctr         => EncryptCtr(data),      // CTR: та же гамма
            BlockCipherMode.RandomDelta => DecryptRandomDelta(data),
            _ => throw new ArgumentOutOfRangeException()
        };
        return Padding.Remove(raw, BlockSize, _padding);
    }

    /// <summary>Асинхронное шифрование (тяжёлые части выполняются в ThreadPool, блоки — параллельно).</summary>
    public Task<byte[]> EncryptAsync(byte[] data) => Task.Run(() => Encrypt(data));

    /// <summary>Асинхронное дешифрование.</summary>
    public Task<byte[]> DecryptAsync(byte[] data) => Task.Run(() => Decrypt(data));

    /// <summary>Шифрование файла: входной файл -> выходной файл.</summary>
    public void EncryptFile(string inputFile, string outputFile)
        => File.WriteAllBytes(outputFile, Encrypt(File.ReadAllBytes(inputFile)));

    /// <summary>Дешифрование файла: входной файл -> выходной файл.</summary>
    public void DecryptFile(string inputFile, string outputFile)
        => File.WriteAllBytes(outputFile, Decrypt(File.ReadAllBytes(inputFile)));

    /// <summary>Асинхронное шифрование файла.</summary>
    public async Task EncryptFileAsync(string inputFile, string outputFile)
        => await File.WriteAllBytesAsync(outputFile, await EncryptAsync(await File.ReadAllBytesAsync(inputFile)));

    /// <summary>Асинхронное дешифрование файла.</summary>
    public async Task DecryptFileAsync(string inputFile, string outputFile)
        => await File.WriteAllBytesAsync(outputFile, await DecryptAsync(await File.ReadAllBytesAsync(inputFile)));
}
