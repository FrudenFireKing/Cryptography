namespace CryptoLab3.Core;

/// <summary>
/// Режимы шифрования для контекста выполнения симметричного криптографического
/// алгоритма (см. Задание к работе №1, п. 2.4; переиспользуется в работе №3, п. 3).
/// </summary>
public enum BlockCipherMode
{
    Ecb,         // Electronic Codebook
    Cbc,         // Cipher Block Chaining
    Pcbc,        // Propagating Cipher Block Chaining
    Cfb,         // Cipher Feedback (поблочный, полный блок)
    Ofb,         // Output Feedback
    Ctr,         // Counter
    RandomDelta  // счётчик со случайным шагом (IV + delta хранятся в заголовке шифртекста)
}

/// <summary>
/// Режимы набивки (дополнения) последнего неполного блока.
/// </summary>
public enum BlockPaddingMode
{
    Zeros,      // нули до границы блока (без записи длины! обратимо не всегда)
    AnsiX923,   // нули + последний байт = длина набивки
    Pkcs7,      // N байтов со значением N (N = 1..BlockSize)
    Iso10126    // случайные байты + последний байт = длина набивки
}
