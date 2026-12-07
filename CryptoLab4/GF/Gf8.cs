namespace CryptoLab4.GF;

/// <summary>
/// Stateless-сервис арифметики GF(2^8) (задание к работе №3, п. 1).
/// Элементы GF(2^8) — двоичные полиномы степени не выше 7 — передаются и
/// возвращаются в виде однобайтовых значений (byte), где бит i — коэффициент при x^i.
/// Модуль над GF(2^8) — двоичный полином степени 8: он имеет 9 значащих бит,
/// поэтому передаётся либо как ushort (форма 0x1xx, бит 8 всегда установлен),
/// либо как byte — младшие 8 бит, старший коэффициент x^8 подразумевается
/// неявно (например, стандартный модуль AES: 0x11B или 0x1B).
/// Все вычисления максимизируют использование битовых операций (XOR, сдвиги, маски).
/// Сервис не хранит никакого состояния между вызовами (stateless).
/// </summary>
public static class Gf8
{
    /// <summary>Стандартный модуль AES/Rijndael: x^8 + x^4 + x^3 + x + 1 (0x11B / младший байт 0x1B).</summary>
    public const ushort StandardModulus = 0x11B;

    /// <summary>Неприводимые двоичные полиномы степеней 1..4 — делители любого приводимого многочлена степени 8.</summary>
    private static readonly ushort[] SmallIrreducibles =
        { 0x2, 0x3, 0x7, 0x0B, 0x0D, 0x13, 0x19, 0x1F };
        // x; x+1; x^2+x+1; x^3+x+1; x^3+x^2+1; x^4+x+1; x^4+x^3+1; x^4+x^3+x^2+x+1

    /// <summary>Преобразование однобайтовой формы модуля (implicit x^8) в полную 9-битную.</summary>
    public static ushort ToModulus(byte low8Bits) => (ushort)(0x100 | low8Bits);

    /// <summary>Младшие 8 бит модуля (однобайтовая форма).</summary>
    public static byte ModulusLow8(ushort modulus) => (byte)(modulus & 0xFF);

    /// <summary>Модуль — полином степени ровно 8: 0x100 &lt;= modulus &lt;= 0x1FF.</summary>
    public static void EnsureValidModulus(ushort modulus)
    {
        if (modulus < 0x100 || modulus > 0x1FF)
            throw new GfException($"Модуль 0x{modulus:X} не является двоичным полиномом степени 8 (требуется форма 0x100..0x1FF).");
    }

    /// <summary>Модуль — полином степени ровно 8, заданный младшими 8 битами (неявный x^8).</summary>
    public static void EnsureValidModulus(byte modulusLow8)
    {
        // любой byte допустим: полный модуль 0x100..0x1FF получается автоматически
    }

    // ------------------------------------------------------------------ неприводимость

    /// <summary>
    /// Проверка двоичного полинома степени 8 на неприводимость над GF(2).
    /// Многочлен степени 8 приводим тогда и только тогда, когда он делится
    /// на один из неприводимых многочленов степеней 1..4 (доказательство — в теории).
    /// Деление выполняется побитово: сдвиг + XOR.
    /// </summary>
    public static bool IsIrreducible(ushort modulus)
    {
        EnsureValidModulus(modulus);
        foreach (ushort d in SmallIrreducibles)
            if (PolyMod(modulus, d) == 0)
                return false;
        return true;
    }

    /// <summary>Однобайтовая форма: неприводим ли модуль x^8 + modulusLow8(x)?</summary>
    public static bool IsIrreducible(byte modulusLow8) => IsIrreducible(ToModulus(modulusLow8));

    /// <summary>Генерация исключения, если модуль приводим над GF(2).</summary>
    public static void EnsureIrreducible(ushort modulus)
    {
        if (!IsIrreducible(modulus))
            throw new ReducibleModulusException(modulus);
    }

    /// <summary>
    /// Коллекция всех неприводимых над GF(2) полиномов степени 8
    /// в однобайтовой форме (модуль = x^8 + b(x)). Их ровно 30:
    /// (1/8)·(2^8 − 2^4) = 30 (формула с функцией Мёбиуса).
    /// </summary>
    public static IReadOnlyList<byte> IrreducibleDegree8()
    {
        var result = new List<byte>(32);
        for (ushort m = 0x101; m <= 0x1FF; m++)
            if (IsIrreducible(m))
                result.Add((byte)(m & 0xFF));
        return result;
    }

    /// <summary>Остаток от деления двоичного полинома value на divisor (битовые сдвиг + XOR).</summary>
    private static ushort PolyMod(ushort value, ushort divisor)
    {
        int dd = BitLength(divisor);
        while (value != 0 && BitLength(value) >= dd)
            value ^= (ushort)(divisor << (BitLength(value) - dd));
        return value;
    }

    /// <summary>Число значащих бит (позиция старшего единичного бита + 1); 0 для нуля.</summary>
    private static int BitLength(ushort v)
    {
        int len = 0;
        while (v != 0) { len++; v >>= 1; }
        return len;
    }

    // ------------------------------------------------------------------ сложение и умножение

    /// <summary>Сложение элементов GF(2^8) — поразрядный XOR (сложение полиномов по mod 2).</summary>
    public static byte Add(byte a, byte b) => (byte)(a ^ b);

    /// <summary>Умножение элементов GF(2^8) по модулю, заданному однобайтовой формой.</summary>
    public static byte Multiply(byte a, byte b, byte modulusLow8)
        => Multiply(a, b, ToModulus(modulusLow8));

    /// <summary>
    /// Умножение элементов GF(2^8) по заданному модулю. При приводимом модуле
    /// генерируется исключение (которое вызывающий код перехватывает).
    /// Алгоритм: «русское крестьянское умножение» — на каждом шаге сдвиг и XOR,
    /// сокращение по модулю при выходе за x^7 выполняется одним XOR с модулем.
    /// </summary>
    public static byte Multiply(byte a, byte b, ushort modulus)
    {
        EnsureIrreducible(modulus);
        return MultiplyUnchecked(a, b, modulus);
    }

    /// <summary>Умножение с уже проверенным модулем (внутренний помощник).</summary>
    internal static byte MultiplyUnchecked(byte a, byte b, ushort modulus)
    {
        byte result = 0;
        ushort t = b;
        for (int i = 0; i < 8; i++)
        {
            if ((a & (1 << i)) != 0)          // текущий бит множителя
                result ^= (byte)t;            // прибавляем (XOR) сдвинутый множитель
            t <<= 1;                          // t = t·x
            if ((t & 0x100) != 0)             // появился член x^8 — сокращаем по модулю
                t ^= modulus;                 // x^8 ≡ (modulus − x^8) (mod modulus)
        }
        return result;
    }

    /// <summary>Умножение элемента на x (xtime): сдвиг влево + условный XOR с модулем.</summary>
    public static byte MultiplyByX(byte a, ushort modulus)
    {
        EnsureIrreducible(modulus);
        int t = a << 1;
        return (byte)((t & 0x100) != 0 ? t ^ modulus : t);
    }

    // ------------------------------------------------------------------ обратный элемент

    /// <summary>Обратный элемент к a в GF(2^8) по модулю, заданному однобайтовой формой.</summary>
    public static byte Inverse(byte a, byte modulusLow8) => Inverse(a, ToModulus(modulusLow8));

    /// <summary>
    /// Обратный элемент к a в GF(2^8) по заданному модулю — расширенным алгоритмом
    /// Евклида над GF(2)[x] (все операции — XOR и сдвиги). При приводимом модуле
    /// и при a = 0 генерируется исключение.
    /// </summary>
    public static byte Inverse(byte a, ushort modulus)
    {
        EnsureIrreducible(modulus);
        if (a == 0) throw new NoInverseException();
        return InverseEuclidUnchecked(a, modulus);
    }

    /// <summary>
    /// Обратный элемент по малой теореме Ферма для мультипликативной группы поля:
    /// a^(2^8−2) = a^254. Оставлен для демонстрации совпадения с алгоритмом Евклида.
    /// </summary>
    public static byte InverseFermat(byte a, ushort modulus)
    {
        EnsureIrreducible(modulus);
        if (a == 0) throw new NoInverseException();
        byte result = 1;
        byte baseVal = a;
        uint e = 254;
        while (e != 0)
        {
            if ((e & 1) != 0) result = MultiplyUnchecked(result, baseVal, modulus);
            baseVal = MultiplyUnchecked(baseVal, baseVal, modulus);
            e >>= 1;
        }
        return result;
    }

    /// <summary>
    /// Расширенный алгоритм Евклида над GF(2)[x]:
    /// r0 = m, r1 = a; s0 = 0, s1 = 1; инвариант s_i·a ≡ r_i (mod m).
    /// Деление с остатком и умножение — побитовые (сдвиг + XOR).
    /// </summary>
    private static byte InverseEuclidUnchecked(byte a, ushort modulus)
    {
        ushort r0 = modulus, r1 = a;
        uint s0 = 0, s1 = 1;
        while (r1 != 0)
        {
            ushort q = DivideForEuclid(r0, r1, out ushort r);
            r0 = r1; r1 = r;
            uint s = s0 ^ MultiplyPolySmall(q, s1);
            s = PolyModUint(s, modulus);      // держим deg(s) < 8
            s0 = s1; s1 = s;
        }
        if (r0 != 1)
            throw new NoInverseException();   // теоретически недостижимо при неприводимом m и a ≠ 0
        return (byte)s0;
    }

    /// <summary>Неполное частное при делении r0 на r1, остаток — через out.</summary>
    private static ushort DivideForEuclid(ushort r0, ushort r1, out ushort remainder)
    {
        int dd = BitLength(r1);
        ushort q = 0;
        while (r0 != 0 && BitLength(r0) >= dd)
        {
            int shift = BitLength(r0) - dd;
            r0 ^= (ushort)(r1 << shift);
            q ^= (ushort)(1 << shift);
        }
        remainder = r0;
        return q;
    }

    /// <summary>Умножение коротких полиномов (используется в расширенном Евклиде).</summary>
    private static uint MultiplyPolySmall(ushort a, uint b)
    {
        uint result = 0;
        for (int i = 0; i < 16; i++)
            if ((a & (1 << i)) != 0)
                result ^= b << i;
        return result;
    }

    /// <summary>Остаток от деления полинома (uint) на модуль степени 8.</summary>
    private static uint PolyModUint(uint value, ushort modulus)
    {
        const int dd = 8; // степень modulus
        while (value != 0 && BitLengthUint(value) > dd)
            value ^= (uint)modulus << (BitLengthUint(value) - dd - 1);
        return value;
    }

    private static int BitLengthUint(uint v)
    {
        int len = 0;
        while (v != 0) { len++; v >>= 1; }
        return len;
    }
}
