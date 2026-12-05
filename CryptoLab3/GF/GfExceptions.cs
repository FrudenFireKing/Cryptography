namespace CryptoLab3.GF;

/// <summary>Базовое исключение арифметики GF(2^8).</summary>
public class GfException : Exception
{
    public GfException(string message) : base(message) { }
}

/// <summary>
/// Выбрасывается при попытке умножения / взятия обратного элемента
/// по приводимому над GF(2) модулю (см. задание к работе №3, п. 1).
/// </summary>
public class ReducibleModulusException : GfException
{
    public ushort Modulus { get; }

    public ReducibleModulusException(ushort modulus)
        : base($"Модуль 0x{modulus:X3} приводим над GF(2): операция в GF(2^8) по нему не определена (требуется поле).")
    {
        Modulus = modulus;
    }
}

/// <summary>Выбрасывается при попытке взятия обратного элемента к нулю.</summary>
public class NoInverseException : GfException
{
    public NoInverseException()
        : base("У элемента 0 нет обратного в GF(2^8): 0 не входит в мультипликативную группу поля.") { }
}
