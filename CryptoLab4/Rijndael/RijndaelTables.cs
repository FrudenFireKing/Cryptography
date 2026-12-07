using System.Collections.Concurrent;

namespace CryptoLab4.Rijndael;

using CryptoLab4.GF;

/// <summary>
/// S-матрицы (SubBytes / InvSubBytes) Rijndael, отложенно (лениво) инициализируемые
/// для настроенного в конструкторе шифра модуля над GF(2^8) (задание №3, п. 2).
///
/// Прямая S-матрица: S(x) = AffineTransform(InverseGF(x)), где InverseGF —
/// мультипликативный обратный элемент в поле, заданном модулем
/// (S(0) = AffineTransform(0) = 0x63, поскольку 0 обратного не имеет).
///
/// Обратная S-матрица: S⁻¹(y) = InverseGF(InvAffineTransform(y)).
///
/// ВАЖНО (требование задания): прямая S-матрица НЕ вычисляется из обратной
/// и наоборот — обе строятся независимо друг от друга из определения:
/// прямая — «обращение + прямое аффинное преобразование», обратная —
/// «обратное аффинное преобразование + обращение». Совпадение
/// S⁻¹(S(x)) = x для всех 256 значений проверяется в демонстрации.
/// </summary>
public sealed class RijndaelTables
{
    public ushort Modulus { get; }

    private readonly Lazy<byte[]> _sbox;
    private readonly Lazy<byte[]> _invSbox;

    private static readonly ConcurrentDictionary<ushort, Lazy<RijndaelTables>> Cache = new();

    private RijndaelTables(ushort modulus)
    {
        Modulus = modulus;
        Gf8.EnsureIrreducible(modulus); // приводимый модуль — исключение уже в конструкторе таблиц
        _sbox = new Lazy<byte[]>(() => BuildSBox(Modulus));
        _invSbox = new Lazy<byte[]>(() => BuildInvSBox(Modulus));
    }

    /// <summary>Единственный набор таблиц на каждый неприводимый модуль (ленивая инициализация).</summary>
    public static RijndaelTables For(ushort modulus)
        => Cache.GetOrAdd(modulus, m => new Lazy<RijndaelTables>(() => new RijndaelTables(m))).Value;

    /// <summary>Прямая S-матрица (строится при первом обращении).</summary>
    public byte[] SBox => _sbox.Value;

    /// <summary>Обратная S-матрица (строится при первом обращении независимо от прямой).</summary>
    public byte[] InvSBox => _invSbox.Value;

    /// <summary>Была ли уже построена прямая S-матрица (для демонстрации ленивости).</summary>
    public bool SBoxBuilt => _sbox.IsValueCreated;

    /// <summary>Была ли уже построена обратная S-матрица.</summary>
    public bool InvSBoxBuilt => _invSbox.IsValueCreated;

    // ------------------------------------------------------------------ аффинные преобразования

    private static byte Rol(byte b, int k) => (byte)((b << k) | (b >> (8 - k)));

    /// <summary>
    /// Прямое аффинное преобразование (константа c = 0x63):
    /// b'_i = b_i ⊕ b_{(i+4) mod 8} ⊕ b_{(i+5) mod 8} ⊕ b_{(i+6) mod 8} ⊕ b_{(i+7) mod 8} ⊕ c_i,
    /// эквивалентно b' = b ⊕ (b ≪ 1) ⊕ (b ≪ 2) ⊕ (b ≪ 3) ⊕ (b ≪ 4) ⊕ 0x63
    /// (циклические сдвиги внутри байта).
    /// </summary>
    public static byte AffineTransform(byte b)
        => (byte)(b ^ Rol(b, 1) ^ Rol(b, 2) ^ Rol(b, 3) ^ Rol(b, 4) ^ 0x63);

    /// <summary>
    /// Обратное аффинное преобразование (константа d = 0x05):
    /// b'_i = b_{(i+2) mod 8} ⊕ b_{(i+5) mod 8} ⊕ b_{(i+7) mod 8} ⊕ d_i,
    /// эквивалентно b' = (b ≪ 1) ⊕ (b ≪ 3) ⊕ (b ≪ 6) ⊕ 0x05.
    /// Обращение линейной части получено методом Гаусса над GF(2):
    /// матрица A⁻¹ — циркулянт со смещениями {1, 3, 6} без диагонального члена.
    /// </summary>
    public static byte InvAffineTransform(byte b)
        => (byte)(Rol(b, 1) ^ Rol(b, 3) ^ Rol(b, 6) ^ 0x05);

    // ------------------------------------------------------------------ построение таблиц

    private static byte[] BuildSBox(ushort modulus)
    {
        var table = new byte[256];
        for (int x = 0; x < 256; x++)
        {
            // обратный элемент в поле, заданном настроенным модулем (функционал задания 1);
            // для x = 0 обратного не существует — используется значение аффинного преобразования от 0
            byte inverse = x == 0 ? (byte)0 : Gf8.Inverse((byte)x, modulus);
            table[x] = AffineTransform(inverse);
        }
        return table;
    }

    private static byte[] BuildInvSBox(ushort modulus)
    {
        var table = new byte[256];
        for (int y = 0; y < 256; y++)
        {
            byte z = InvAffineTransform((byte)y);
            table[y] = z == 0 ? (byte)0 : Gf8.Inverse(z, modulus);
        }
        return table;
    }
}
