namespace CryptoLab4.Rijndael;

using CryptoLab4.Core;
using CryptoLab4.GF;

/// <summary>
/// Раунд шифрования Rijndael (реализация интерфейса 1.2.2):
///   SubBytes → ShiftRows → MixColumns → AddRoundKey.
/// Используется для раундов 1..Nr−1; финальный раунд шифра отличается
/// отсутствием MixColumns и выполняется шифром отдельно.
/// Состояние: массив BlockSize·4... точнее BlockSize байтов, байт n — строка i = n mod 4,
/// столбец j = n div 4 (колоночное размещение по спецификации Rijndael).
/// Все умножения элементов GF(2^8) выполняются функционалом задания 1 (Gf8)
/// по настроенному модулю.
/// </summary>
public sealed class RijndaelRoundFunction : IRoundFunction
{
    private readonly RijndaelTables _tables;
    private readonly ushort _modulus;
    private readonly int _nb;                              // число столбцов состояния
    private readonly int[] _shiftOffsets;                  // C1, C2, C3 (строка 0 не сдвигается)

    public RijndaelRoundFunction(RijndaelTables tables, ushort modulus, int blockSizeBytes)
    {
        _tables = tables;
        _modulus = modulus;
        _nb = blockSizeBytes / 4;
        // Таблица 2 спецификации Rijndael: сдвиги строк по длине блока
        _shiftOffsets = _nb switch
        {
            4 => new[] { 1, 2, 3 },
            6 => new[] { 1, 2, 3 },
            8 => new[] { 1, 3, 4 },
            _ => throw new ArgumentException("Nb должен быть 4, 6 или 8")
        };
    }

    /// <summary>SubBytes: побайтная замена по прямой S-матрице.</summary>
    private void SubBytes(byte[] state)
    {
        var sbox = _tables.SBox;
        for (int i = 0; i < state.Length; i++) state[i] = sbox[state[i]];
    }

    /// <summary>ShiftRows: строка i циклически сдвигается влево на C_i байтов.</summary>
    private void ShiftRows(byte[] state)
    {
        var old = (byte[])state.Clone();
        for (int i = 1; i < 4; i++)
        {
            int c = _shiftOffsets[i - 1];
            for (int j = 0; j < _nb; j++)
                state[i + 4 * j] = old[i + 4 * ((j + c) % _nb)];
        }
    }

    /// <summary>
    /// MixColumns: каждый 4-байтовый столбец умножается в GF(2^8)[x]/(x^4+1)
    /// на многочлен c(x) = '03'x³ + '01'x² + '01'x + '02'
    /// (циркулянтная матрица с первой строкой 02, 03, 01, 01).
    /// </summary>
    private void MixColumns(byte[] state)
    {
        var m = _modulus;
        for (int j = 0; j < _nb; j++)
        {
            int off = 4 * j;
            byte a0 = state[off], a1 = state[off + 1], a2 = state[off + 2], a3 = state[off + 3];
            state[off]     = (byte)(Gf8.Multiply(a0, 0x02, m) ^ Gf8.Multiply(a1, 0x03, m) ^ a2 ^ a3);
            state[off + 1] = (byte)(a0 ^ Gf8.Multiply(a1, 0x02, m) ^ Gf8.Multiply(a2, 0x03, m) ^ a3);
            state[off + 2] = (byte)(a0 ^ a1 ^ Gf8.Multiply(a2, 0x02, m) ^ Gf8.Multiply(a3, 0x03, m));
            state[off + 3] = (byte)(Gf8.Multiply(a0, 0x03, m) ^ a1 ^ a2 ^ Gf8.Multiply(a3, 0x02, m));
        }
    }

    /// <summary>AddRoundKey: поразрядный XOR раундового ключа с состоянием.</summary>
    private static void AddRoundKey(byte[] state, byte[] roundKey)
    {
        for (int i = 0; i < state.Length; i++) state[i] ^= roundKey[i];
    }

    /// <summary>Один полный раунд шифрования (без изменения входных массивов).</summary>
    public byte[] Transform(byte[] block, byte[] roundKey)
    {
        var state = (byte[])block.Clone();
        SubBytes(state);
        ShiftRows(state);
        MixColumns(state);
        AddRoundKey(state, roundKey);
        return state;
    }

    /// <summary>Финальный раунд шифрования: SubBytes → ShiftRows → AddRoundKey (без MixColumns).</summary>
    public byte[] TransformFinal(byte[] block, byte[] roundKey)
    {
        var state = (byte[])block.Clone();
        SubBytes(state);
        ShiftRows(state);
        AddRoundKey(state, roundKey);
        return state;
    }
}

/// <summary>
/// Раунд расшифрования Rijndael (реализация интерфейса 1.2.2) в «эквивалентной
/// схеме» обратного шифра (FIPS-197 §5.3.5), сохраняющей порядок операций шифра:
///   InvSubBytes → InvShiftRows → InvMixColumns → AddRoundKey(dw),
/// где dw — раундовый ключ, предварительно умноженный на InvMixColumns
/// (dw_r = InvMixColumns(W_r), вычисляется один раз при настройке ключей шифра).
/// Корректность опирается на линейность InvMixColumns:
/// InvMixColumns(s ⊕ k) = InvMixColumns(s) ⊕ InvMixColumns(k).
/// </summary>
public sealed class RijndaelInverseRoundFunction : IRoundFunction
{
    private readonly RijndaelTables _tables;
    private readonly ushort _modulus;
    private readonly int _nb;
    private readonly int[] _shiftOffsets;

    public RijndaelInverseRoundFunction(RijndaelTables tables, ushort modulus, int blockSizeBytes)
    {
        _tables = tables;
        _modulus = modulus;
        _nb = blockSizeBytes / 4;
        _shiftOffsets = _nb switch
        {
            4 => new[] { 1, 2, 3 },
            6 => new[] { 1, 2, 3 },
            8 => new[] { 1, 3, 4 },
            _ => throw new ArgumentException("Nb должен быть 4, 6 или 8")
        };
    }

    private void InvSubBytes(byte[] state)
    {
        var invSbox = _tables.InvSBox;
        for (int i = 0; i < state.Length; i++) state[i] = invSbox[state[i]];
    }

    /// <summary>InvShiftRows: строка i циклически сдвигается вправо на C_i байтов.</summary>
    private void InvShiftRows(byte[] state)
    {
        var old = (byte[])state.Clone();
        for (int i = 1; i < 4; i++)
        {
            int c = _shiftOffsets[i - 1];
            for (int j = 0; j < _nb; j++)
                state[i + 4 * j] = old[i + 4 * ((j + _nb - c) % _nb)];
        }
    }

    /// <summary>
    /// InvMixColumns: умножение столбца на d(x) = '0B'x³ + '0D'x² + '09'x + '0E'
    /// (циркулянтная матрица с первой строкой 0E, 0B, 0D, 09).
    /// </summary>
    private void InvMixColumns(byte[] state)
    {
        var m = _modulus;
        for (int j = 0; j < _nb; j++)
        {
            int off = 4 * j;
            byte a0 = state[off], a1 = state[off + 1], a2 = state[off + 2], a3 = state[off + 3];
            state[off]     = (byte)(Gf8.Multiply(a0, 0x0E, m) ^ Gf8.Multiply(a1, 0x0B, m) ^ Gf8.Multiply(a2, 0x0D, m) ^ Gf8.Multiply(a3, 0x09, m));
            state[off + 1] = (byte)(Gf8.Multiply(a0, 0x09, m) ^ Gf8.Multiply(a1, 0x0E, m) ^ Gf8.Multiply(a2, 0x0B, m) ^ Gf8.Multiply(a3, 0x0D, m));
            state[off + 2] = (byte)(Gf8.Multiply(a0, 0x0D, m) ^ Gf8.Multiply(a1, 0x09, m) ^ Gf8.Multiply(a2, 0x0E, m) ^ Gf8.Multiply(a3, 0x0B, m));
            state[off + 3] = (byte)(Gf8.Multiply(a0, 0x0B, m) ^ Gf8.Multiply(a1, 0x0D, m) ^ Gf8.Multiply(a2, 0x09, m) ^ Gf8.Multiply(a3, 0x0E, m));
        }
    }

    private static void AddRoundKey(byte[] state, byte[] roundKey)
    {
        for (int i = 0; i < state.Length; i++) state[i] ^= roundKey[i];
    }

    /// <summary>Один полный раунд расшифрования (эквивалентная схема).</summary>
    public byte[] Transform(byte[] block, byte[] roundKey)
    {
        var state = (byte[])block.Clone();
        InvSubBytes(state);
        InvShiftRows(state);
        InvMixColumns(state);
        AddRoundKey(state, roundKey);
        return state;
    }

    /// <summary>Финальный раунд расшифрования: InvSubBytes → InvShiftRows → AddRoundKey (без InvMixColumns).</summary>
    public byte[] TransformFinal(byte[] block, byte[] roundKey)
    {
        var state = (byte[])block.Clone();
        InvSubBytes(state);
        InvShiftRows(state);
        AddRoundKey(state, roundKey);
        return state;
    }
}
