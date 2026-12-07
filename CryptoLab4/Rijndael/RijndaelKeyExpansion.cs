namespace CryptoLab4.Rijndael;

using CryptoLab4.Core;
using CryptoLab4.GF;

/// <summary>
/// Расширение ключа Rijndael (реализация интерфейса 1.2.1).
/// Блок 128/192/256 бит (Nb = 4/6/8 столбцов) и ключ 128/192/256 бит (Nk = 4/6/8 слов).
/// Число раундов — по таблице 1 спецификации Rijndael: Nr = max(Nb, Nk) + 6.
/// Расширенный ключ — Nb·(Nr+1) 4-байтовых слов; раундовый ключ r — слова
/// W[r·Nb .. (r+1)·Nb), склеенные в массив байтов блока (байт i слова — строка i столбца).
/// SubWord использует S-матрицу, построенную для настроенного модуля GF(2^8).
/// </summary>
public sealed class RijndaelKeyExpansion : IKeyExpansion
{
    private readonly int _blockSizeBytes;
    private readonly ushort _modulus;
    private readonly RijndaelTables _tables;

    public RijndaelKeyExpansion(int blockSizeBytes, ushort modulus, RijndaelTables? tables = null)
    {
        if (blockSizeBytes is not (16 or 24 or 32))
            throw new ArgumentException("Размер блока Rijndael должен быть 16, 24 или 32 байта (128/192/256 бит)");
        _blockSizeBytes = blockSizeBytes;
        _modulus = modulus;
        _tables = tables ?? RijndaelTables.For(modulus);
    }

    /// <summary>Число раундов Nr как функция Nb (столбцов блока) и Nk (слов ключа).</summary>
    public static int RoundCount(int nb, int nk) => Math.Max(nb, nk) + 6;

    /// <summary>Размер ключа в словах по длине в байтах.</summary>
    private static int KeyWords(int keyBytes) => keyBytes switch
    {
        16 => 4,   // Nk = 4
        24 => 6,   // Nk = 6
        32 => 8,   // Nk = 8
        _ => throw new ArgumentException("Ключ Rijndael должен иметь длину 16, 24 или 32 байта (128/192/256 бит)")
    };

    /// <summary>RotWord: циклический сдвиг байтов слова (a,b,c,d) → (b,c,d,a).</summary>
    private static byte[] RotWord(byte[] word) => new[] { word[1], word[2], word[3], word[0] };

    /// <summary>SubWord: побайтная замена по прямой S-матрице настроенного модуля.</summary>
    private byte[] SubWord(byte[] word) => new[] { _tables.SBox[word[0]], _tables.SBox[word[1]], _tables.SBox[word[2]], _tables.SBox[word[3]] };

    public byte[][] Expand(byte[] key)
    {
        int nk = KeyWords(key.Length);
        int nb = _blockSizeBytes / 4;
        int nr = RoundCount(nb, nk);
        int nw = nb * (nr + 1);

        var words = new byte[nw][];
        for (int i = 0; i < nk; i++)
            words[i] = key[(4 * i)..(4 * i + 4)];

        byte rcon = 1; // RC[1] = '01'; RC[i] = x·RC[i−1] в GF(2^8) настроенного модуля
        for (int i = nk; i < nw; i++)
        {
            var temp = (byte[])words[i - 1].Clone();
            if (i % nk == 0)
            {
                temp = SubWord(RotWord(temp));
                temp[0] ^= rcon;                       // Rcon[i/Nk] = (RC, '00', '00', '00')
                rcon = Gf8.MultiplyUnchecked(rcon, 2, _modulus); // RC[i] = x·RC[i−1]
            }
            else if (nk > 6 && i % nk == 4)
            {
                temp = SubWord(temp);                  // дополнительный SubWord для Nk = 8
            }
            var w = new byte[4];
            for (int j = 0; j < 4; j++) w[j] = (byte)(words[i - nk][j] ^ temp[j]);
            words[i] = w;
        }

        // сборка раундовых ключей: раундовый ключ r — Nb слов подряд
        var roundKeys = new byte[nr + 1][];
        for (int r = 0; r <= nr; r++)
        {
            var rk = new byte[_blockSizeBytes];
            for (int j = 0; j < nb; j++)
                words[r * nb + j].CopyTo(rk, 4 * j);
            roundKeys[r] = rk;
        }
        return roundKeys;
    }
}
