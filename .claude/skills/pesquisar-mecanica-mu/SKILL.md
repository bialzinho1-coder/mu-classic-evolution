---
name: pesquisar-mecanica-mu
description: Pesquisa como uma mecânica funciona no MU Online clássico (habilidade, item, monstro, mapa, evento, fórmula, evolução) e entrega a regra com fontes, separando o que é confirmado do que é hipótese. Use antes de implementar qualquer coisa "como no original".
argument-hint: "[mecânica]"
---

# Pesquisar uma mecânica do MU

## Antes de pesquisar fora

1. `Documentation/Decisions/INDEX.md`: o projeto já decidiu isso?
2. Documentos de design em `Documentation/` (classes, habilidades, equipamentos, mundo, combate, eventos, guildas).
3. Código: `Server/src/MuClassicEvolution.Server.Persistence/` (`SkillCatalog`, `ClassicSkills`, `ItemCatalog`, `MonsterCatalog`, `ClassFormulas`, `*Rules.cs`). Os comentários citam a decisão de origem.
4. `Research/TECHNICAL_RESEARCH.md` e `Documentation/ReverseEngineering/`: pesquisas já feitas.

Se a resposta já está aí, não pesquise de novo: cite o arquivo.

## Fontes permitidas, na ordem

1. **OpenMU** em `Research/OpenMU` (licença MIT): leitura de comportamento, fórmulas e números. Não copiar código.
2. **Fontes públicas**: wikis, guias e material oficial público. Guarde o endereço.

## Fontes proibidas

- Arquivos do cliente da Webzen, extraídos ou não.
- Código vazado do cliente original (MuMain e derivados).
- `Research/Mu-LinuxMUClassicEvolution`.
- Engenharia reversa de qualquer binário que não seja do próprio projeto.

## Marcar cada dado

- **Confirmado**: está em pelo menos uma fonte permitida, citada (arquivo e linha, ou endereço).
- **Hipótese**: dedução, memória ou fonte única e fraca. Diga por que acha isso.
- **Não encontrado**: diga onde procurou. Não preencha com chute.

Versões do MU diferem entre si: registre de qual versão vem o dado. A referência do projeto é a era 97d/99i; para o que veio depois (classes novas), vale a versão em que a mecânica apareceu.

## Adaptar ao projeto

O original pressupõe coisas que o projeto não tem. Diga o que muda:

- Nível máximo 400, sem Reset e sem Master Level.
- 16 classes, com as evoluções registradas em `Documentation/CLASSES.md`.
- Fórmulas de combate e curva de XP já aprovadas.

## Saída

```
MECÂNICA:
NO ORIGINAL: (dado — Confirmado [fonte] / Hipótese [motivo])
JÁ EXISTE NO PROJETO: (arquivo, ou nada)
REGRA PROPOSTA: (fórmula, valores, requisitos, exceções por classe)
DIFERENÇAS DO ORIGINAL E MOTIVO:
NÃO ENCONTRADO:
```

Pesquisa que vai ser reaproveitada fica registrada no documento de design do assunto, para não ser refeita.
