using System.Numerics;

namespace CryptoLab3.GF;

/// <summary>
/// Двоичный полином произвольной степени над GF(2).
/// Коэффициенты хранятся битами массива ulong (бит i — коэффициент при x^i),
/// поэтому XOR, сдвиги, умножение, возведение в квадрат и взятие корня
/// реализуются максимально «битоёмко». Представление — всегда приведённое
/// (старшее слово без лишних нулей); нулевой полином — пустой массив слов.
/// </summary>
public sealed class GF2Poly : IEquatable<GF2Poly>
{
    private readonly ulong[] _words;

    public static readonly GF2Poly Zero = new(Array.Empty<ulong>());
    public static readonly GF2Poly One = FromUlong(1);
    public static readonly GF2Poly X = FromUlong(2); // полином x

    private GF2Poly(ulong[] words) => _words = words;

    /// <summary>Полином из беззнакового целого (младший бит — коэффициент при x^0).</summary>
    public static GF2Poly FromUlong(ulong value)
        => value == 0 ? Zero : new GF2Poly(new[] { value });

    /// <summary>Разбор hex-строки ("1B", "0x11B", произвольной длины) в полином.</summary>
    public static GF2Poly ParseHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) throw new ArgumentException("Пустая hex-строка");
        hex = hex.Trim().StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? hex.Trim()[2..] : hex.Trim();
        if (hex.Length == 0) throw new ArgumentException("Пустая hex-строка");
        // разбираем по 16 hex-символов = 64 бита, от старших к младшим
        var words = new List<ulong>();
        int pos = hex.Length;
        while (pos > 0)
        {
            int start = Math.Max(0, pos - 16);
            words.Add(Convert.ToUInt64(hex[start..pos], 16));
            pos = start;
        }
        // убираем старшие нулевые слова
        int last = words.Count - 1;
        while (last >= 0 && words[last] == 0) last--;
        if (last < 0) return Zero;
        return new GF2Poly(words.Take(last + 1).ToArray());
    }

    /// <summary>Hex-представление полинома (без ведущих нулей).</summary>
    public string ToHex()
    {
        if (_words.Length == 0) return "0";
        var sb = new System.Text.StringBuilder();
        sb.Append(_words[^1].ToString("X"));
        for (int i = _words.Length - 2; i >= 0; i--)
            sb.Append(_words[i].ToString("X16"));
        return sb.ToString();
    }

    public override string ToString() => ToHex();

    public bool IsZero => _words.Length == 0;
    public bool IsOne => _words.Length == 1 && _words[0] == 1;

    /// <summary>Степень полинома; −1 для нулевого полинома.</summary>
    public int Degree
    {
        get
        {
            if (_words.Length == 0) return -1;
            ulong top = _words[^1];
            int deg = 64 * (_words.Length - 1) - 1;
            while (top != 0) { deg++; top >>= 1; }
            return deg;
        }
    }

    /// <summary>Коэффициент при x^0 (константный член).</summary>
    public bool ConstantTerm => _words.Length > 0 && (_words[0] & 1) != 0;

    /// <summary>Число ненулевых коэффициентов.</summary>
    public int HammingWeight
    {
        get
        {
            int w = 0;
            foreach (ulong x in _words)
            {
                ulong v = x;
                while (v != 0) { v &= v - 1; w++; }
            }
            return w;
        }
    }

    // ------------------------------------------------------------------ арифметика

    /// <summary>Сложение (и вычитание) полиномов — поразрядный XOR.</summary>
    public GF2Poly Xor(GF2Poly other)
    {
        if (IsZero) return other;
        if (other.IsZero) return this;
        var a = _words; var b = other._words;
        if (a.Length < b.Length) (a, b) = (b, a);
        var result = new ulong[a.Length];
        Array.Copy(a, result, a.Length);
        for (int i = 0; i < b.Length; i++) result[i] ^= b[i];
        return Normalize(result);
    }

    private static GF2Poly Normalize(ulong[] words)
    {
        int last = words.Length - 1;
        while (last >= 0 && words[last] == 0) last--;
        if (last < 0) return Zero;
        var trimmed = new ulong[last + 1];
        Array.Copy(words, trimmed, last + 1);
        return new GF2Poly(trimmed);
    }

    /// <summary>Умножение на x^bits — сдвиг влево на bits разрядов.</summary>
    public GF2Poly ShiftLeft(int bits)
    {
        if (IsZero || bits == 0) return this;
        if (bits < 0) return ShiftRight(-bits);
        int wordShift = bits >> 6;
        int bitShift = bits & 63;
        var result = new ulong[_words.Length + wordShift + 1];
        for (int i = 0; i < _words.Length; i++)
        {
            result[i + wordShift] |= _words[i] << bitShift;
            if (bitShift != 0 && i + wordShift + 1 < result.Length)
                result[i + wordShift + 1] |= _words[i] >> (64 - bitShift);
        }
        return Normalize(result);
    }

    /// <summary>Целочисленное деление на x^bits (сдвиг вправо; младшие биты теряются).</summary>
    public GF2Poly ShiftRight(int bits)
    {
        if (IsZero || bits == 0) return this;
        if (bits < 0) return ShiftLeft(-bits);
        int wordShift = bits >> 6;
        int bitShift = bits & 63;
        if (wordShift >= _words.Length) return Zero;
        var result = new ulong[_words.Length - wordShift];
        for (int i = 0; i < result.Length; i++)
        {
            int src = i + wordShift;
            result[i] = _words[src] >> bitShift;
            if (bitShift != 0 && src + 1 < _words.Length)
                result[i] |= _words[src + 1] << (64 - bitShift);
        }
        return Normalize(result);
    }

    /// <summary>Число конечных нулевых коэффициентов (кратность делителя x).</summary>
    public int TrailingZeroBits
    {
        get
        {
            if (IsZero) return 0;
            int count = 0;
            foreach (ulong w in _words)
            {
                if (w == 0) { count += 64; continue; }
                ulong v = w;
                int k = 0;
                while ((v & 1) == 0) { v >>= 1; k++; }
                return count + k;
            }
            return count;
        }
    }

    /// <summary>Умножение полиномов: для каждого единичного бита множителя — сдвиг и XOR.</summary>
    public GF2Poly Multiply(GF2Poly other)
    {
        if (IsZero || other.IsZero) return Zero;
        GF2Poly acc = Zero;
        for (int w = 0; w < other._words.Length; w++)
        {
            ulong word = other._words[w];
            while (word != 0)
            {
                int b = BitOperations.TrailingZeroCount(word); // младший единичный бит
                acc = acc.Xor(ShiftLeft(w * 64 + b));
                word &= word - 1;                              // сбрасываем его
            }
        }
        return acc;
    }

    /// <summary>Деление с остатком: this = divisor·q + r.</summary>
    public void DivideRemainder(GF2Poly divisor, out GF2Poly quotient, out GF2Poly remainder)
    {
        if (divisor.IsZero) throw new DivideByZeroException("Деление полиномов на ноль");
        quotient = Zero;
        remainder = this;
        int dd = divisor.Degree;
        while (remainder.Degree >= dd && !remainder.IsZero)
        {
            int shift = remainder.Degree - dd;
            quotient = quotient.Xor(One.ShiftLeft(shift));
            remainder = remainder.Xor(divisor.ShiftLeft(shift));
        }
    }

    public GF2Poly Mod(GF2Poly divisor)
    {
        DivideRemainder(divisor, out _, out var r);
        return r;
    }

    public GF2Poly Divide(GF2Poly divisor)
    {
        DivideRemainder(divisor, out var q, out _);
        return q;
    }

    /// <summary>НОД по алгоритму Евклида над GF(2)[x].</summary>
    public static GF2Poly Gcd(GF2Poly a, GF2Poly b)
    {
        while (!b.IsZero)
        {
            var r = a.Mod(b);
            a = b; b = r;
        }
        return a;
    }

    /// <summary>
    /// Возведение в квадрат (эндоморфизм Фробениуса): коэффициенты «растягиваются»
    /// на чётные позиции — f(x)^2 = Σ a_i·x^(2i). Чистая битовая операция.
    /// </summary>
    public GF2Poly Square()
    {
        if (IsZero) return Zero;
        var result = new List<ulong>();
        foreach (ulong w in _words)
        {
            ulong low = SpreadBits(w);
            result.Add(low);
            ulong high = SpreadBits(w >> 32);
            result.Add(high);
        }
        return Normalize(result.ToArray());
    }

    private static ulong SpreadBits(ulong w)
    {
        w = (w | (w << 16)) & 0x0000FFFF0000FFFFUL;
        w = (w | (w << 8)) & 0x00FF00FF00FF00FFUL;
        w = (w | (w << 4)) & 0x0F0F0F0F0F0F0F0FUL;
        w = (w | (w << 2)) & 0x3333333333333333UL;
        w = (w | (w << 1)) & 0x5555555555555555UL;
        return w;
    }

    private static ulong GatherBits(ulong w)
    {
        w &= 0x5555555555555555UL;
        w = (w ^ (w >> 1)) & 0x3333333333333333UL;
        w = (w ^ (w >> 2)) & 0x0F0F0F0F0F0F0F0FUL;
        w = (w ^ (w >> 4)) & 0x00FF00FF00FF00FFUL;
        w = (w ^ (w >> 8)) & 0x0000FFFF0000FFFFUL;
        w = (w ^ (w >> 16)) & 0x00000000FFFFFFFFUL;
        return w;
    }

    /// <summary>Корень из квадрата: собирает чётные коэффициенты (обратный к Square).</summary>
    public GF2Poly Sqrt()
    {
        if (IsZero) return Zero;
        var words = new List<ulong>();
        for (int i = 0; i < _words.Length; i += 2)
        {
            ulong lo = GatherBits(_words[i]);
            ulong hi = i + 1 < _words.Length ? GatherBits(_words[i + 1]) : 0;
            words.Add(lo | (hi << 32));
        }
        return Normalize(words.ToArray());
    }

    /// <summary>
    /// Формальная производная над GF(2): f'(x) = Σ i·a_i·x^(i−1); ненулевой вклад
    /// дают только нечётные степени i = 2j+1 (коэффициент i mod 2 = 1):
    /// d/dx(a_{2j+1}·x^{2j+1}) = a_{2j+1}·x^{2j}, т.е. f'_{2j} = a_{2j+1}, f'_j = 0 при нечётном j.
    /// Реализация — чистые битовые операции: нечётные биты собираются плотно
    /// (GatherBits(f &gt;&gt; 1)) и раскладываются на чётные позиции (Square).
    /// </summary>
    public GF2Poly Derivative()
    {
        if (IsZero) return Zero;
        var words = new List<ulong>();
        for (int i = 0; i < _words.Length; i++)
        {
            ulong part = GatherBits(_words[i] >> 1); // нечётные биты -> плотные позиции
            int target = i >> 1;
            while (words.Count <= target) words.Add(0);
            if ((i & 1) == 0)
                words[target] |= part;
            else
                words[target] |= part << 32;
        }
        return Normalize(words.ToArray()).Square(); // f'_{2j} = a_{2j+1}: раскладываем на чётные позиции
    }

    // ------------------------------------------------------------------ сравнение

    public bool Equals(GF2Poly? other)
    {
        if (other is null) return false;
        if (IsZero && other.IsZero) return true;
        if (_words.Length != other._words.Length) return false;
        for (int i = 0; i < _words.Length; i++)
            if (_words[i] != other._words[i]) return false;
        return true;
    }

    public override bool Equals(object? obj) => obj is GF2Poly p && Equals(p);
    public override int GetHashCode()
    {
        unchecked
        {
            int h = 17;
            foreach (ulong w in _words) h = h * 31 + (int)(w ^ (w >> 32));
            return h;
        }
    }
}
