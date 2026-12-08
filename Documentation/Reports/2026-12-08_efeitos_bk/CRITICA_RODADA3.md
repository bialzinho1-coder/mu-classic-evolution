# Crítica, 3ª rodada (curta): efeitos do Dark Knight (2026-12-08)

Crítico do Projeto. Só leitura e medição. A única escrita fora deste arquivo foi o `dotnet build` da cópia (mesmo código) e os patches em `C:\tmp\critico_efeitos\`.

```
VEREDITO: APROVADO COM RESSALVAS. Pode entrar no cliente de verdade e ir ao Diretor.
  Base e rastro ........ APROVADO COM RESSALVAS
  Golpe Giratório (906)  APROVADO COM RESSALVAS
  Golpe Furioso (907) .. APROVADO
```

## 1. Código

- **Diferença para o projeto.** Fora os arquivos novos de `Effects/` e os três ajudantes de teste, só três arquivos diferem: `Game.Skills.cs` (só efeito e golpe), `Game.cs` (1 linha) e `Game.Pvp.cs` (1 linha).
- **R2-L4: zerar `_skillClip` e entregar ao `ReachImpactAsync` o golpe guardado no lançamento.** Li o caminho inteiro (`skills.diff`, linhas 119-183). Não abriu caminho novo de efeito adiantado, de efeito que não sai nem de ataque travado.
  - **Efeito adiantado:** `ReachImpactAsync(swing)` usa a cópia `(Clip, Due)` tirada no lançamento. Zerar o campo depois não afeta a espera.
    - Se o clipe continua tocando, o efeito espera 32% do clipe.
    - Se o clipe foi trocado, espera o relógio `Due`.
    - Nunca sai antes dos dois.
  - **Efeito que não sai:** só quando o herói morreu (`_dead`) ou a cena saiu, como antes. A espera tem teto de 150 quadros: depois disso o efeito sai.
  - **Ataque travado:** `SkillSwingUncut` devolve falso, e zera o campo, sempre que o clipe guardado não está tocando. Ele só segura o ataque com o clipe da habilidade tocando e antes de 55%.
    - O filme `golpe_e_ataque_auto` agora roda sem forçar o intervalo: um único `Attack` no quadro 33, sem repetir.
  - **Leve:** o `get` de `SkillSwingUncut` altera estado (zera o campo). Funciona, mas é surpresa para quem ler. Sugestão: zerar num método à parte.
- **Linha do PvP** (`Game.Pvp.cs:32`). É a mesma condição do `TryAttack`, no mesmo lugar, e está correta.
  - `CastOnPlayerAsync` não guarda o clipe. A proteção no PvP vale para a habilidade de área usada com Ctrl e para clipes que sobraram de uma habilidade anterior com o mesmo nome. Isso não causa defeito: no pior caso segura o golpe normal até 55% de um clipe de habilidade que está mesmo tocando.
- **Rastro (R2-L3).** `WeaponTrail.cs:86-92` para de crescer e some em 0,06 s quando o clipe é trocado. Correto.
- **Shader.** `tip_boost` vale 0 por padrão (`vfx_brilho.gdshader:14,25`), então as outras peças não mudam.

## 2. Compilação e patches

- **Compilação.** `dotnet build --no-incremental` da cópia: **0 erros**. Os 5 avisos são os mesmos de antes, fora da entrega (`r3_build.txt`). Rodei com reserva de 12,2 GB e nenhum Godot de teste aberto.
- **Patches refeitos** contra o projeto de hoje. Os três passam em `git apply --check`:
  - `C:\tmp\critico_efeitos\skills.diff` (`Game.Skills.cs`, 221 linhas)
  - `C:\tmp\critico_efeitos\game_ataque_auto.diff` (`Game.cs`, 1 linha)
  - `C:\tmp\critico_efeitos\pvp_ataque.diff` (`Game.Pvp.cs`, 1 linha)
- **Patches antigos guardados:** `skills_rodada2.diff`, `game_ataque_auto_rodada2.diff` e `skills_rodada1.diff`.

## 3. Visual

- **R2-M1: resolvido.**
  - O Giratório agora é azul saturado e meio transparente.
  - O herói fica nítido do começo ao fim. Recortes de costas: `C:\tmp\critico_efeitos\r3_gir_costas_zoom.jpg`.
  - O "-18" e os números dos monstros se leem. Uma lâmina às vezes passa por cima de um dígito ("-13" em um quadro), o que é aceitável.
  - **Não ficou fraco:** continua um redemoinho denso de espadas que lê como a G5 (`folha_giratorio_frente.jpg` +0,28 a +1,32 s).
  - **No Baixo** (`quadro_baixo_giratorio.jpg`): 36 lâminas, ainda reconhecível como anel de espadas, com tudo legível.
- **R2-M2: resolvido.**
  - As labaredas têm alturas e inclinações diferentes, em grupos, e não parecem mais velas (`folha_furioso_lado.jpg` +0,28 s).
  - As faíscas são poucas e não poluem.
  - Fica uma mancha escura no ponto do golpe no fim (+1,18 s), que lê como chão queimado.
- **Nada novo estragou.**
- **Resta (leve):** o rastro do Giratório continua quase branco (`folha_giratorio_frente.jpg` -0,02 s). Ele admite.

## 4. Ressalvas que vão com a entrega ao Diretor

1. **Primeiro Giratório da sessão:** o quadro do golpe ainda leva 43,9 ms, um tranco de uns 2 quadros, uma vez por sessão. A causa não foi isolada; pode ser o primeiro `SkillSpin`. Os seguintes ficam na faixa do engasgo que o jogo já tem sem efeito nenhum (27-38 ms a cada meio segundo).
2. **Dez Giratórios juntos** ainda cobrem a tela, agora de azul. Hoje não acontece, porque os outros jogadores não veem os efeitos. Quando passarem a ver, precisa de uma versão fraca para eles.
3. **Fora do papel de efeitos:** as linhas do `Game.cs` e do `Game.Pvp.cs` mudam o ataque automático: ele espera 55% do golpe da habilidade. Offline, o dano das habilidades com clipe `Skill*` sai no golpe e não no clique. O Director registra e avisa.
4. **Sem mudança:**
   - `.uid` dos 4 shaders novos: gerar no commit.
   - MP 0/20 nos filmes: é só da prova.
   - Online, Médio e chão inclinado: não conferidos.
5. **Decisões do Diretor, como antes:**
   - raio de 7,2 m;
   - Giratório seguindo o herói por 1,8 s;
   - cor do Giratório (o azul saturado é o que recomendei).

## Não conferi

- Os filmes da rodada 3 quadro a quadro, além das folhas, do quadro do Baixo e dos recortes de costas do Giratório.
- O custo: aceitei o `custo.csv` dele sem refazer a medida.
- O caminho online.
