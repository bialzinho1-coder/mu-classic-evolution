# Protocolo Original do MU Online — Era 0.75-0.97 (97d/99i) — Referência Técnica

> Pesquisa de leitura sobre o OpenMU (`Research/OpenMU`, licença MIT — ver nota de licenciamento no fim), para a decisão #54 em [`DECISIONS.md`](../DECISIONS.md). **Nenhum código do OpenMU foi copiado** — este documento descreve o formato/algoritmo em prosa própria, para reimplementação do zero em C# no nosso servidor. O objetivo não é mais "protocolo próprio" (decisão #3, revisada pela #54) — é compatibilidade de fio com o **cliente oficial do MU Online**, que o jogador instala por conta própria pelos canais oficiais da Webzen.

## 1. Por que a era 0.75-0.97 especificamente

A decisão #4 já define a referência de design como "MU clássico 97d/99i". O OpenMU modela o protocolo de forma diferente por era:

| Era | Criptografia |
|---|---|
| < 0.74 | Nenhuma |
| 0.74.01+ | SimpleModulus "antigo" (blocos de 32→38 bytes, 16 chaves) |
| **0.75–0.97 (nosso alvo)** | **SimpleModulus "novo" (blocos de 8→11 bytes, 4 chaves) + Xor32, com contador anti-replay** |
| Season 6 | Mesmos algoritmos, só chaves Xor32 diferentes |
| Season 7+ | Adiciona PacketTwister (fora do nosso escopo) |

Os próprios arquivos de definição de pacote do OpenMU confirmam isso: existe um pacote `Login075` dedicado (distinto de variantes posteriores `LoginShortPassword`/`LoginLongPassword`) e um `CharacterList075` dedicado (distinto do `CharacterList095`) — ou seja, o formato que precisamos já está isolado como uma variante própria, não é preciso filtrar de um formato unificado mais moderno.

## 2. Formato do cabeçalho de pacote

Quatro variantes de cabeçalho, pelo primeiro byte:

| Byte inicial | Nome | Criptografado? | Bytes de tamanho |
|---|---|---|---|
| `0xC1` | C1Header | Não (ou fraco) | 1 byte |
| `0xC2` | C2Header | Não (ou fraco) | 2 bytes |
| `0xC3` | C3Header | Sim (SimpleModulus+Xor32) | 1 byte |
| `0xC4` | C4Header | Sim (SimpleModulus+Xor32) | 2 bytes |

Layout: `[tipo:1][tamanho:1 ou 2][código:1][payload...]`. Famílias de pacotes relacionadas (login, lista de personagens) usam uma variante "WithSubCode": `[tipo:1][tamanho:1 ou 2][código:1][subcódigo:1][payload...]` — ex.: toda a família de login/lista de personagens usa código `0xF1` ou `0xF3`, com um subcódigo que distingue a mensagem exata dentro da família.

**Importante — direção não implica criptografia simétrica**: o pacote de login do cliente (`Login075`) é `C3` (criptografado), mas a resposta do servidor (`LoginResponse`) é `C1` (sem a camada SimpleModulus/Xor32) — cada pacote declara seu próprio tipo de cabeçalho, não dá para assumir "tudo nos dois sentidos usa o mesmo wrapper".

Para pacotes `C3`/`C4`, o primeiro byte do payload (antes dos dados reais) é um contador de 0-255 que gira (anti-replay simples) — é removido antes de chegar à lógica de aplicação.

## 3. Criptografia — SimpleModulus "novo" (8→11 bytes) + Xor32

### Xor32 (mais simples, aplicado por cima do SimpleModulus)

XOR encadeado sobre o payload inteiro (pulando o primeiro byte, que é o contador): `byte[i] = byte[i] XOR byte[i-1] XOR chave[i mod 32]`. **Correção (decisão #55, achado da implementação):** a fórmula por posição é a mesma nas duas direções, mas **a direção de processamento é que inverte** — cifrar percorre do início para o fim (cada byte usa o valor já cifrado do anterior), decifrar percorre do **fim para o início** (cada byte usa o valor ainda cifrado do anterior, que só existe intacto antes de a passada decrescente chegar nele). Não é "a mesma operação duas vezes". A chave padrão de 32 bytes é pública/conhecida (faz parte do protocolo histórico da Webzen, documentado há anos pela comunidade).

**Ordem de aplicação**: ao cifrar, primeiro SimpleModulus, depois Xor32 por cima; ao decifrar, primeiro desfaz o Xor32, depois o SimpleModulus.

### SimpleModulus "novo" — o algoritmo em si

Opera em blocos de 8 bytes de entrada → 11 bytes de saída. Cada direção (cliente↔servidor) usa seu próprio conjunto de 12 valores `uint`, divididos em 3 grupos de 4: `ChaveModulo[4]`, `ChaveCripto[4]` (Encrypt ou Decrypt, conforme a direção), `ChaveXor[4]`.

**Chaves padrão conhecidas** (parte do protocolo histórico, não segredo nosso nem da Webzen — documentadas publicamente há mais de 10 anos, o próprio OpenMU avisa que esse esquema é "conhecido da comunidade de servidores/cheaters" e não é seguro):
- Servidor cifra com: `{73326,109989,98843,171058, 13169,19036,35482,29587, 62004,64409,35374,64599}`
- Cliente decifra isso com: `{73326,109989,98843,171058, 18035,30340,24701,11141, 62004,64409,35374,64599}`
- Cliente cifra com: `{128079,164742,70235,106898, 23489,11911,19816,13647, 48413,46165,15171,37433}`
- Servidor decifra isso com: `{128079,164742,70235,106898, 31544,2047,57011,10183, 48413,46165,15171,37433}`

(Os dois primeiros grupos de 4 — Módulo e Xor — são iguais entre cifrar/decifrar da mesma direção; só o grupo "Cripto" muda, porque é uma relação de inverso modular, não uma cifra simétrica simples.)

**Passo a passo (cifrar)**:
1. Os 8 bytes de entrada são reinterpretados como 4 valores de 16 bits.
2. **Passo para frente (encadeado)**: para i=0..3, `resultado[i] = ((ChaveXor[i] XOR entrada_encadeada) × ChaveCripto[i]) mod ChaveModulo[i]`, onde a entrada encadeada é `entrada[0]` para i=0, e `entrada[i] XOR (resultado[i-1] & 0xFFFF)` para i>0 — cada bloco se encadeia no seguinte, como um CBC simplificado.
3. **Passo para trás (dobra XOR)**: para i=0..2 (não i=3), `resultado[i] = resultado[i] XOR ChaveXor[i] XOR (resultado[i+1] & 0xFFFF)`.
4. Cada um dos 4 resultados cabe em ~18 bits (o módulo é sempre menor que 2¹⁸). Os 4 valores de 18 bits são empacotados bit a bit (não byte a byte) nos primeiros 9 bytes do bloco de 11 — é aritmética de bits fina (deslocamento + máscara por posição), mas direta de reproduzir com cuidado.
5. **Últimos 2 bytes do bloco** (não fazem parte do empacotamento de 18 bits): `tamanho = tamanho_do_bloco XOR 0x3D`; `checksum = 0xF8 XOR (XOR de todos os bytes reais de entrada deste bloco)`; depois `tamanho = tamanho XOR checksum` antes de gravar. Grava-se `tamanho` no penúltimo byte e `checksum` no último.
6. **Contador de anti-replay**: só aparece como o primeiro byte de texto puro do **primeiro bloco** do pacote inteiro (não de cada bloco) — é inserido pelo chamador antes dos bytes reais.
7. **Preenchimento**: se o último bloco tiver menos de 8 bytes reais, o restante é zerado antes de cifrar; o `tamanho` gravado no passo 5 registra quantos bytes daquele bloco são reais, para o decifrador saber onde parar.

**Decifrar** reverte exatamente os mesmos passos na ordem inversa (desempacota os bits, desfaz a dobra XOR de trás para frente, depois desfaz o passo encadeado usando `ChaveCripto` = a chave de decifrar daquela direção).

## 4. Conjunto mínimo de pacotes para a primeira fatia (login → lista de personagens → entrar no mundo)

| Pacote | Direção | Cabeçalho | Código/Sub | Campos principais |
|---|---|---|---|---|
| `Login075` | Cliente→Servidor | C3HeaderWithSubCode | `0xF1`/`0x01` | Usuário(10, com um Xor3 leve próprio)@4, Senha(10, idem)@14, TickCount(u32)@24, VersãoCliente(3)@28, SerialCliente(16)@31. Total 48 bytes. |
| `LoginResponse` | Servidor→Cliente | **C1**HeaderWithSubCode | `0xF1`/`0x01` | 1 byte de resultado (0=senha inválida, 1=ok, 2=conta inválida, 3=já conectado, 4=servidor cheio, 5=conta bloqueada, ...). |
| `CharacterList075` | Servidor→Cliente | (família F3/00) | `0xF3`/`0x00` | Quantidade(1)@4, depois um array de structs de 24 bytes por personagem: slot(1), nome(10), nível(u16), status/flags(1), **Aparência (9 bytes, ver seção 5)**. |
| `SelectCharacter` | Cliente→Servidor | C1HeaderWithSubCode | `0xF3`/`0x03` | Nome(10)@4. Total 14 bytes. |
| `MapChanged075` | Servidor→Cliente | C3Header (criptografado) | `0x1C` (sem subcódigo) | MudouDeMapa(bool)@3, NúmeroDoMapa(1)@4, PosX(1)@5, PosY(1)@6, Rotação(1)@7. Total 8 bytes. |

**Pendência já identificada, não escondida**: `MapChanged075` é só o pacote que efetivamente posiciona o personagem no mapa — o fluxo real de "entrar no mundo" do cliente oficial provavelmente dispara vários outros pacotes em sequência nesse momento (inventário, atributos, objetos/jogadores próximos) que ainda não foram mapeados. Fica como próxima pesquisa antes de considerar essa etapa completa.

## 5. Campo "Aparência" (9 bytes, dentro de `CharacterList075`)

Formato compacto (resolução baixa de propósito — é só uma prévia visual, não o inventário real):

- Byte 0: bits altos (5) = número da classe; bits baixos (3) = pose.
- Byte 1: arma da mão esquerda (`0xFF` = nada; senão nibble alto = grupo do item, nibble baixo = número do item).
- Byte 2: arma da mão direita, mesma codificação.
- Byte 3: nibble alto = Elmo, nibble baixo = Armadura.
- Byte 4: nibble alto = Calça, nibble baixo = Luvas.
- Byte 5: nibble alto = Botas; bits 2-3 = Asas (`0b11` = nenhuma); bits 0-1 = Pet (`0b11` = nenhum).
- Bytes 6-8: 24 bits empacotados, 3 bits por slot, para até 7 slots — nível de "brilho" (visual de item Excelente/raro) por peça equipada.

Nota do próprio OpenMU: sets de armadura exclusivos de Elfo (número ≥10) são "dobrados" de volta (-10) porque cada peça só tem um nibble (4 bits = até 16 valores) — uma simplificação herdada do jogo original, não nossa.

## 6. O que isso substitui/revisa no projeto

- **Revisa a decisão #3** ("protocolo próprio, não reaproveitado") — ver decisão #54. O protocolo deixa de ser nosso design; passa a ser uma reimplementação do formato histórico da Webzen, para compatibilidade com o cliente oficial.
- **Descarta, para o caminho do cliente oficial**: `SecureChannel` (X25519/Ed25519/HKDF/AES-256-GCM), `PacketHeader` atual, e todos os opcodes 1000+ já implementados no `GameOpcode` — nenhum deles existe no cliente oficial.
- **Sobrevive**: toda a lógica de jogo server-side (CombatFormulas, SkillCatalog, BuffEffectCatalog, ControlEffectCatalog, ItemCatalog, os *Service/*Registry do `Server.Host`) — ela não sabe nada sobre formato de pacote, só precisa ser chamada a partir de handlers que decodificam/codificam no formato novo em vez do antigo.
- **Fica vestigial**: o cliente Godot próprio (`Login.tscn`/`CharacterSelect.tscn`/`World.tscn`/`ServerConnection.cs`) — o jogador vai usar o cliente oficial da Webzen, não o nosso. Pode ficar como ferramenta interna/debug, ou ser descontinuado — decisão em aberto, não tomada aqui.

## 7. Licenciamento

`LICENSE` do OpenMU é MIT puro (copyright 2017 MUnique) — sem exigência de atribuição para quem reimplementa de forma independente (não copia o código). Citamos o OpenMU aqui como referência de pesquisa, seguindo o mesmo padrão já usado em `OPENMU_AUDIT.md`/`NETWORK_PROTOCOL_RESEARCH.md`.

## 8. Pendências abertas (ver decisão #55 para o que já foi implementado)

1. ~~Camada de criptografia/cabeçalho~~ — **implementada** (decisão #55): `Server.Network/Original/` (`SimpleModulusKeys`, `SimpleModulusCryptor`, `Xor32Cryptor`, `ClassicPacketHeader`), 36/36 testes de consistência passando.
2. **Achado da implementação**: a descrição da seção 3 acima dizia que Xor32 era "fully symmetric" / "cifrar e decifrar usam a mesma fórmula" — isso é **impreciso**. A fórmula por posição é igual, mas cifrar processa do início para o fim e decifrar do fim para o início; é a direção, não a fórmula sozinha, que inverte o encadeamento em memória. Confirmado lendo `PipelinedXor32Decryptor.cs` diretamente (o laço vai de `target.Length - 1` até `headerSize`, decrescente).
3. Fan-out completo de pacotes no momento de "entrar no mundo" (além do `MapChanged075`) — inventário, atributos, objetos próximos.
4. Todos os opcodes de gameplay real (movimento, ataque, habilidades, guildas, eventos, Castle Siege) no formato original — cada um precisa da mesma pesquisa dedicada que login/lista de personagens/entrar no mundo receberam aqui.
5. Os próprios pacotes (`Login075`, `CharacterList075`, `SelectCharacter`, `MapChanged075`) ainda não foram implementados em código — só a camada de criptografia/cabeçalho que os carrega.
6. O empacotamento de bits (18 bits × 4 valores → 9 bytes) foi reimplementado como um algoritmo MSB-first genérico (derivado algebricamente das fórmulas de offset do protocolo, não copiado do código do OpenMU) — testado por consistência interna, mas **não confirmado bit a bit contra uma captura de pacote real**.
7. Nenhum teste foi feito contra um cliente real ainda — o usuário ainda não tem uma cópia instalada (canal oficial: `muonline.webzen.com`). Sem isso, só é possível validar consistência interna (cifrar→decifrar com nossa própria implementação, inclusive cruzando os pares de chave documentados de cada direção), não compatibilidade de verdade com o cliente oficial.

## Histórico

| Data | Alteração |
|---|---|
| 2026-11-29 | Documento criado (decisão #54) a partir de pesquisa de leitura no OpenMU — formato de cabeçalho, SimpleModulus/Xor32 da era 0.75-0.97, conjunto mínimo de pacotes (login/lista/entrar no mundo), formato de Aparência. Design apenas, nada implementado em código ainda. |
| 2026-11-29 | Decisão #55 aprovada: camada de criptografia/cabeçalho implementada em `Server.Network/Original/` e testada (36/36). Corrigida uma imprecisão da pesquisa original sobre o Xor32 — não é "a mesma fórmula nos dois sentidos", é a mesma fórmula em direções opostas (cifrar do início pro fim, decifrar do fim pro início). |
