# combat-design — checklist de validação

Responda sim ou não.

## Base
- [ ] A ficha `templates/ficha-de-habilidade.md` está preenchida sem campos em branco?
- [ ] Para classe do original, há a pesquisa de `pesquisar-mecanica-mu` com Confirmado/Hipótese?
- [ ] O papel da classe citado vem do documento aprovado?
- [ ] Todo número atual tem arquivo:linha aberto nesta data?

## Regras que já existem
- [ ] A habilidade passa pelo SD de 90% e pelo teto de 40%, ou a ficha pede decisão explícita para não passar?
- [ ] O controle respeita o teto de 1,5 s e a imunidade por tipo, e a ficha calcula o encadeamento com tipos diferentes?
- [ ] A recarga foi avaliada com o piso de 50% (Agilidade 50) e sem recarga global?
- [ ] A ficha diz se o efeito vale no PvP pelo caminho real (`WorldPvpService`/`SkillService`), e não só contra monstro (H-10)?
- [ ] A ficha não conta com a redução de PvP do catálogo nem com o deslocamento ou o travamento de movimento no servidor (H-9, H-11)?

## Desenho
- [ ] Cada efeito tem resposta do oponente, com quem a tem e o custo?
- [ ] A ficha diz o que o oponente precisa ver e quando (legibilidade)?
- [ ] O impacto foi medido com `pvp-balancing` em 1x1, grupo e massa?
- [ ] Foram comparadas pelo menos duas versões da habilidade?
- [ ] A proposta passou pelo filtro das dez perguntas?

## Encaminhamento
- [ ] A regra está prevista no servidor, com o teste que falha antes?
- [ ] O espelho no cliente offline (P-12) foi considerado?
- [ ] A categoria está definida e, se A, o caminho é `decisao-estrategica`?
- [ ] Nenhum valor foi apresentado como aprovado sem o "sim" do Diretor?
