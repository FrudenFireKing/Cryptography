namespace CryptoLab4.Core;

/// <summary>
/// 1.2.2. Интерфейс шифрующего преобразования одного раунда.
/// Параметры метода: входной блок — массив байтов, раундовый ключ — массив байтов;
/// результат — выходной блок — массив байтов.
/// </summary>
public interface IRoundFunction
{
    byte[] Transform(byte[] block, byte[] roundKey);
}
