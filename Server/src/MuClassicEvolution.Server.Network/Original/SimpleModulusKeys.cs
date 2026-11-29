namespace MuClassicEvolution.Server.Network.Original;

/// <summary>
/// Um conjunto de 12 chaves (3 grupos de 4) usado por uma direção do <see cref="SimpleModulusCryptor"/>
/// (decisão #54, Documentation/ReverseEngineering/ORIGINAL_PROTOCOL_075.md) — os mesmos números
/// fazem parte do protocolo histórico público da Webzen (documentados pela comunidade de
/// servidores de MU há mais de 10 anos, inclusive pelo próprio OpenMU), não são segredo nosso
/// nem da Webzen. <see cref="Crypt"/> guarda a chave de "cifrar" numa direção e a de "decifrar"
/// na direção inversa — são valores diferentes (relação de inverso modular sob <see cref="Modulus"/>),
/// por isso o tipo não distingue os dois papéis no nome do campo.
/// </summary>
public readonly record struct SimpleModulusKeySet(uint[] Modulus, uint[] Crypt, uint[] Xor);

/// <summary>Os 4 conjuntos de chave padrão da variante "nova" (8→11 bytes) usada na era 0.75-0.97 (97d/99i).</summary>
public static class SimpleModulusKeys
{
    /// <summary>Servidor cifra pacotes para o cliente com este conjunto.</summary>
    public static readonly SimpleModulusKeySet ServerEncrypt = new(
        Modulus: [73326, 109989, 98843, 171058],
        Crypt: [13169, 19036, 35482, 29587],
        Xor: [62004, 64409, 35374, 64599]);

    /// <summary>Cliente decifra o que o servidor cifrou com <see cref="ServerEncrypt"/>.</summary>
    public static readonly SimpleModulusKeySet ClientDecrypt = new(
        Modulus: [73326, 109989, 98843, 171058],
        Crypt: [18035, 30340, 24701, 11141],
        Xor: [62004, 64409, 35374, 64599]);

    /// <summary>Cliente cifra pacotes para o servidor com este conjunto.</summary>
    public static readonly SimpleModulusKeySet ClientEncrypt = new(
        Modulus: [128079, 164742, 70235, 106898],
        Crypt: [23489, 11911, 19816, 13647],
        Xor: [48413, 46165, 15171, 37433]);

    /// <summary>Servidor decifra o que o cliente cifrou com <see cref="ClientEncrypt"/>.</summary>
    public static readonly SimpleModulusKeySet ServerDecrypt = new(
        Modulus: [128079, 164742, 70235, 106898],
        Crypt: [31544, 2047, 57011, 10183],
        Xor: [48413, 46165, 15171, 37433]);
}
