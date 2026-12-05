namespace CryptoLab3.Rijndael;

using CryptoLab3.Core;
using CryptoLab3.GF;

/// <summary>
/// Блочный шифр Rijndael (реализация интерфейса 1.2.3) на базе интерфейсов
/// 1.2.1 (RijndaelKeyExpansion — расширение ключа) и 1.2.2 (RijndaelRoundFunction /
/// RijndaelInverseRoundFunction — раунды) — задание к работе №3, п. 2.
///
/// Поддерживает блоки 128/192/256 бит (Nb = 4/6/8) и ключи 128/192/256 бит
/// (Nk = 4/6/8), число раундов Nr = max(Nb, Nk) + 6.
///
/// Модуль над GF(2^8) настраивается в конструкторе (функционал задания 1);
/// приводимый модуль отклоняется исключением ReducibleModulusException.
///
/// S-матрицы отложенно (лениво) инициализируются для настроенного модуля:
/// в конструкторе ничего не вычисляется, таблицы строятся при первом
/// обращении (SetKey / первый блок). Прямая и обратная S-матрицы строятся
/// независимо (см. RijndaelTables).
///
/// Раундовые ключи расширяются ОДИН раз в SetKey и переиспользуются для
/// [де]шифрования различных блоков данных; для расшифрования заранее
/// подготовлены эквивалентные ключи dw_r = InvMixColumns(W_r), r = 1..Nr−1.
/// </summary>
public sealed class RijndaelCipher : ISymmetricCipher
{
    private readonly RijndaelTables _tables;
    private readonly RijndaelKeyExpansion _keyExpansion;
    private readonly RijndaelRoundFunction _round;
    private readonly RijndaelInverseRoundFunction _invRound;
    private readonly ushort _modulus;

    private byte[][]? _encRoundKeys;                 // W_0 .. W_Nr (переиспользуются всеми блоками)
    private byte[][]? _decRoundKeys;                 // dw_0 = W_0, dw_r = IMC(W_r), dw_Nr = W_Nr
    private int _nr;

    /// <param name="blockSizeBytes">размер блока: 16 (128 бит), 24 (192 бит) или 32 (256 бит)</param>
    /// <param name="modulus">модуль над GF(2^8): 9-битная форма 0x11B или однобайтовая 0x1B (implicit x^8)</param>
    public RijndaelCipher(int blockSizeBytes = 16, ushort modulus = Gf8.StandardModulus,
        RijndaelTables? tables = null)
    {
        if (blockSizeBytes is not (16 or 24 or 32))
            throw new ArgumentException("Размер блока Rijndael должен быть 16, 24 или 32 байта (128/192/256 бит)");
        Gf8.EnsureValidModulus(modulus);
        Gf8.EnsureIrreducible(modulus);              // приводимый модуль — исключение
        _modulus = modulus;
        BlockSize = blockSizeBytes;
        _tables = tables ?? RijndaelTables.For(modulus);
        _keyExpansion = new RijndaelKeyExpansion(blockSizeBytes, modulus, _tables);
        _round = new RijndaelRoundFunction(_tables, modulus, blockSizeBytes);
        _invRound = new RijndaelInverseRoundFunction(_tables, modulus, blockSizeBytes);
    }

    public int BlockSize { get; }

    /// <summary>Настроенный модуль над GF(2^8).</summary>
    public ushort Modulus => _modulus;

    /// <summary>Число раундов Nr.</summary>
    public int NumberOfRounds => _nr;

    /// <summary>Прямая S-матрица уже построена? (демонстрация отложенной инициализации)</summary>
    public bool SBoxBuilt => _tables.SBoxBuilt;

    /// <summary>Раундовые ключи после SetKey (для демонстрации переиспользования).</summary>
    public IReadOnlyList<byte[]> RoundKeys
        => _encRoundKeys ?? throw new InvalidOperationException("Ключ ещё не настроен (вызовите SetKey)");

    private static void XorInto(byte[] state, byte[] key)
    {
        for (int i = 0; i < state.Length; i++) state[i] ^= key[i];
    }

    /// <summary>InvMixColumns, применённый к раундовому ключу (4-байтовые столбцы).</summary>
    private byte[] InvMixColumnsKey(byte[] key)
    {
        var result = (byte[])key.Clone();
        var m = _modulus;
        for (int j = 0; j < BlockSize / 4; j++)
        {
            int off = 4 * j;
            byte a0 = result[off], a1 = result[off + 1], a2 = result[off + 2], a3 = result[off + 3];
            result[off]     = (byte)(Gf8.Multiply(a0, 0x0E, m) ^ Gf8.Multiply(a1, 0x0B, m) ^ Gf8.Multiply(a2, 0x0D, m) ^ Gf8.Multiply(a3, 0x09, m));
            result[off + 1] = (byte)(Gf8.Multiply(a0, 0x09, m) ^ Gf8.Multiply(a1, 0x0E, m) ^ Gf8.Multiply(a2, 0x0B, m) ^ Gf8.Multiply(a3, 0x0D, m));
            result[off + 2] = (byte)(Gf8.Multiply(a0, 0x0D, m) ^ Gf8.Multiply(a1, 0x09, m) ^ Gf8.Multiply(a2, 0x0E, m) ^ Gf8.Multiply(a3, 0x0B, m));
            result[off + 3] = (byte)(Gf8.Multiply(a0, 0x0B, m) ^ Gf8.Multiply(a1, 0x0D, m) ^ Gf8.Multiply(a2, 0x09, m) ^ Gf8.Multiply(a3, 0x0E, m));
        }
        return result;
    }

    public void SetKey(byte[] key)
    {
        if (key.Length is not (16 or 24 or 32))
            throw new ArgumentException("Ключ Rijndael должен иметь длину 16, 24 или 32 байта (128/192/256 бит)");
        // расширение ключа выполняется один раз; полученные ключи раундов
        // переиспользуются для [де]шифрования произвольного числа блоков
        _encRoundKeys = _keyExpansion.Expand(key);
        _nr = _encRoundKeys.Length - 1;
        _decRoundKeys = new byte[_encRoundKeys.Length][];
        _decRoundKeys[0] = _encRoundKeys[0];
        _decRoundKeys[_nr] = _encRoundKeys[_nr];
        for (int r = 1; r < _nr; r++)
            _decRoundKeys[r] = InvMixColumnsKey(_encRoundKeys[r]);
    }

    public byte[] EncryptBlock(byte[] block)
    {
        if (_encRoundKeys == null)
            throw new InvalidOperationException("Ключ ещё не настроен (вызовите SetKey)");
        if (block.Length != BlockSize)
            throw new ArgumentException($"Блок должен иметь длину {BlockSize} байт");

        var state = (byte[])block.Clone();
        XorInto(state, _encRoundKeys[0]);                       // начальное AddRoundKey
        for (int r = 1; r < _nr; r++)                           // раунды 1..Nr−1
            state = _round.Transform(state, _encRoundKeys[r]);
        // финальный раунд: без MixColumns
        state = _round.TransformFinal(state, _encRoundKeys[_nr]);
        return state;
    }

    public byte[] DecryptBlock(byte[] block)
    {
        if (_decRoundKeys == null)
            throw new InvalidOperationException("Ключ ещё не настроен (вызовите SetKey)");
        if (block.Length != BlockSize)
            throw new ArgumentException($"Блок должен иметь длину {BlockSize} байт");

        var state = (byte[])block.Clone();
        XorInto(state, _decRoundKeys[_nr]);                     // AddRoundKey последнего ключа
        for (int r = _nr - 1; r >= 1; r--)                      // раунды Nr−1..1
            state = _invRound.Transform(state, _decRoundKeys[r]);
        // финальный раунд: без InvMixColumns
        state = _invRound.TransformFinal(state, _decRoundKeys[0]);
        return state;
    }
}
