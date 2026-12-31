# Análise de concorrentes e risco de ban

Data da análise: 31 de Dezembro de 2026.

**Em resumo**

- O TravianBotSharp é forte em construção, multi-conta e proxies.
- Falta-lhe o que quase todos os concorrentes têm: farm por lista com reacção a perdas, envio de recursos entre aldeias, alertas, armazém automático, festas e ferraria.
- O maior risco para quem o usa é o ban. As regras do Travian proíbem qualquer automação, e os termos proíbem também a distribuição.
- Não encontrámos um nível de utilização comprovadamente seguro.

**Como ler a confiança**

| Etiqueta | Significado |
|---|---|
| Oficial | Regras, termos ou artigos de suporte do Travian |
| Código | Lido no código-fonte |
| Fabricante | O que o vendedor afirma; não foi testado |
| Relato | Experiência contada por jogadores |

Nenhum produto comercial foi instalado ou testado.

---

## 1. Risco de ban

### 1.1 O que dizem as regras

- Qualquer automação é proibida, incluindo ferramentas que só recolhem estatísticas ou actualizam páginas (oficial).
- Os [termos](https://agb.traviangames.com/terms-en.pdf), versão de Abril de 2022, §6(5), proíbem: *"Use or distribution of software programs that have an automation function that assists the User in playing the Game or takes over the Game in whole or in part."*
- O §6(7) prevê perda de progresso, suspensão ou fim do contrato. O §6(8) permite recusar um novo contrato depois de um bloqueio definitivo.
- Varrer o jogo ao vivo é proibido. O ficheiro diário `map.sql` é permitido (oficial).
- A penalização por automação é a mínima, não é negociável e aplica-se logo à primeira vez (oficial).
- Partilhar um IP não prova, por si só, que há várias contas da mesma pessoa (oficial).

Fontes de suporte: artigos [118](https://support.travian.com/en/articles/118-game-rules-faq), 119, 120, 121, 122 e 156 de support.travian.com.

### 1.2 Como são detectados os bots

O Travian usa sistemas automáticos e revisão manual, e não divulga os métodos (oficial). O resto é inferência:

| Causa provável | Confiança | Base |
|---|---|---|
| Ferramenta reconhecida em bloco, sobretudo após actualizações do jogo | Média | Relatos agrupados em datas próximas |
| Ciclos presos e cliques repetidos | Média | O TCommander admitiu, em Setembro de 2024, um ciclo infinito em listas de farm desactivadas que "was causing bot detection" |
| Rajadas de pedidos, varrimentos e envios ao segundo | Média | Relatos e recomendações de vários fabricantes |
| Muitas horas por dia | Baixa | Há relatos de ban com 2 a 3 h, 8 h e 9 h diárias |
| Regularidade dos intervalos ou tipo de IP | Baixa | Quase só opinião |

As taxas de ban anunciadas pelos fabricantes não são verificáveis.

### 1.3 O que os outros recomendam

| Fonte | Recomendação |
|---|---|
| TCommander | Até 10 h por dia, até 5 h seguidas, pausas de pelo menos 2 h |
| TraviBot | Cerca de 14 h por dia |
| Pilotrav | Aviso vermelho para intervalos de farm curtos; pára quando detecta um ban |
| TBot2 | Orçamento de actividade por hora |

### 1.4 Princípios deste projecto

Reduzimos o risco **fazendo menos e parando cedo**:

- limites diários e intervalos moderados de origem;
- paragem obrigatória em captcha, ban ou página desconhecida;
- nenhuma repetição sem limite;
- informação honesta ao utilizador.

Fora de âmbito: resolver captchas, falsificar a identidade do browser, esconder várias contas da mesma pessoa e criar contas em massa.

---

## 2. Produtos comerciais

Preços e funcionalidades segundo os fabricantes.

### 2.1 Os principais

| Produto | Tipo | Preço | Pontos fortes | Pontos fracos |
|---|---|---|---|---|
| [Vangrd](https://vangrd.bot/) | Cloud | €2,99 (ligação própria) a €8,99/mês | O conjunto mais completo; alertas de ataque por Discord e Telegram | As credenciais ficam nos servidores deles |
| [Strigard](https://strigard.app/pt/) | Windows | €6,99/mês + IVA | Pesquisa de inactivos, evasão, verificação da hora de chegada | Muito recente |
| [TCommander](https://www.tcommanderbot.com/) | Windows | $6/mês | Rotas de recursos, pré-requisitos automáticos | Alertas só por som; licença por conta |
| [TraviBot](https://travibot.com/en/) | Windows | $3 a $5/mês | Ajusta o esquadrão ao saque | A edição Lite não tem farm nem NPC; listas de Gold Club só na Elite |
| [TravianTactics](https://traviantactics.com/) | Extensão ou servidor | Grátis; servidor com donativo a partir de €20 | Repartição por prioridades, pesquisa no mapa | Sem defesa; em modo extensão o separador tem de ficar aberto |
| [TravianBot-Ultra](https://github.com/fetmamm/TravianBot-Ultra) | Windows/Linux | €2,99/mês (não confirmado) | Previsão de recursos, orçamento de ouro, 392 ficheiros de teste na v0.7.8 | Código fechado nas versões recentes |

### 2.2 Outros

| Produto | Nota |
|---|---|
| TBot2 | Windows. Grátis ou $9,99/mês. Orçamento horário, sessões agrupadas, papéis por aldeia |
| Pilotrav | Cloud. $7 a $43/mês sem proxy, $8,50 a $58 com proxy. Modo só de observação |
| Strategos | Android e Windows, servidores privados. Nunca passa para ligação directa |
| Travian Panel | Marca como "incerto" um envio que não conseguiu confirmar |
| HTravian | $10 por 30 dias |
| Traviadator | Gestor de listas de farm |
| Travian Guard | O README manda correr `TravianBotSharp.exe`. Pode derivar deste projecto; não está provado |
| TravAI, Travify, TTBOT Extreme, AutoTravian, Travora, Smart Commander, Travian Plague | Identificados, com pouca informação verificável |
| TKB | Só Travian Kingdoms |

---

## 3. Comparação de funcionalidades

✅ tem · 🟡 parcial · ❌ não tem · ? não documentado. O Ultra refere-se ao código da v0.7.8; os restantes, ao que o fabricante afirma.

| | **TBS** | Ultra | Vangrd | Strigard | TCommander | TraviBot | T. Tactics |
|---|---|---|---|---|---|---|---|
| Fila de construção | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Armazém e celeiro automáticos | ❌ | ✅ | ✅ | ✅ | ? | ✅ | ✅ |
| Demolição | ❌ | ✅ | ✅ | ✅ | ✅ | ✅ | ? |
| Intervalo por lista de farm | ❌ | ✅ | ✅ | ✅ | ✅ | 🟡 Elite | ✅ |
| Reagir a perdas | ❌ | ✅ | ✅ | ✅ | ✅ | 🟡 Elite | ✅ |
| Pesquisa de alvos | ❌ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ sem indicar inactivos |
| Recursos entre aldeias | ❌ | ✅ | ✅ | 🟡 só evacuação | ✅ | ✅ | ✅ |
| NPC | 🟡 só pelo celeiro | ✅ | ✅ | ✅ | ✅ | 🟡 não na Lite | ❌ |
| Festas | ❌ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Ferraria | ❌ | ✅ | ✅ | ? | ✅ | ✅ | ✅ |
| Detecção de ataques | 🟡 lê, não usa | ✅ | ✅ | ✅ | ✅ | ✅ | ? |
| Evasão de tropas | ❌ | ✅ | ✅ | ✅ | ✅ | ✅ | ? |
| Alertas externos | ❌ | ❌ som | Discord, Telegram | WhatsApp | ❌ som | Email | ? |
| Explicar porque espera | ❌ | 🟡 | ✅ | 🟡 | 🟡 | ? | 🟡 |
| Várias contas | ✅ | 🟡 instalações separadas | ✅ | 🟡 mais licenças | 🟡 mais licenças | ✅ | 🟡 |

O Vangrd documenta alertas por email só para falhas de ligação.

---

## 4. Código aberto

A pesquisa no GitHub encontrou 1162 repositórios com "travian". Foram vistos os metadados de cerca de 900 e o código ou a documentação de cerca de 20. A lista não é completa. O [tópico `travian-bot`](https://github.com/topics/travian-bot) mostra 7 repositórios.

### 4.1 Motores com melhores ideias

Nenhum dos três primeiros tem licença: **aproveitar ideias, não código**.

| Projecto | Ideias |
|---|---|
| [tomer60300/travian-auto-player](https://github.com/tomer60300/travian-auto-player) | Lucro por hora de cada saque, descontado pela idade da espionagem; rotas com o mínimo de mercadores; não repete uma construção que não conseguiu verificar |
| [BraianK/travian-assistant](https://github.com/BraianK/travian-assistant) (Kingdoms) | Distingue aldeias limitadas pela fila das limitadas por recursos; empréstimos com limite entre aldeias |
| [dagoda712-glitch/travian](https://github.com/dagoda712-glitch/travian) | Construir algo mais barato só se não atrasar o alvo; evasão que cobre várias vagas de ataque |
| [koragotkg-prog/travian-assistant](https://github.com/koragotkg-prog/travian-assistant) | Pausas crescentes conforme o risco; pára com texto de ban e espera em manutenção |
| [mihaelrodek/Travian-Ultimate](https://github.com/mihaelrodek/Travian-Ultimate) | Identifica a unidade atacante pelo tempo de viagem |
| [PosokaGaming/TravianBot](https://github.com/PosokaGaming/TravianBot) (MIT) | Socorro de cereal em duas fases: herói e depois NPC |
| [juanfra-martinez/atalaya](https://github.com/juanfra-martinez/atalaya) | Confiança explicada para dizer que um jogador está inactivo |

### 4.2 Upstream e forks

O upstream tem trabalho útil por integrar: [#176](https://github.com/vinaghost/TravianBotSharp/pull/176) (inactivos; depende de #174 e #175), [#179](https://github.com/vinaghost/TravianBotSharp/pull/179) (Telegram), [#162](https://github.com/vinaghost/TravianBotSharp/pull/162) (janelas de trabalho). Todos têm conflitos com o código actual.

### 4.3 Licenças

| Recurso | Licença | Uso |
|---|---|---|
| Upstream `vinaghost/TravianBotSharp` e forks | Nenhuma | Redistribuir uma versão modificada precisa de autorização do autor |
| [TravianMapSqlCrawler](https://github.com/vinaghost/TravianMapSqlCrawler) e [TravianMapSqlAnalytics](https://github.com/vinaghost/TravianMapSqlAnalytics) | MIT | Leitura de `map.sql` em C#. Testar nomes com apóstrofo |
| [traviantools](https://github.com/FrisovanDijk/traviantools) | MIT | Custos, tempos e população por nível |
| [parabellum](https://github.com/andreapavoni/parabellum) | MIT | Cálculo de combate; simplificado |
| [travian-automation](https://github.com/JJJ1mmyL/travian-automation) | Apache-2.0 | Dados e retorno de investimento; manter os avisos |
| Userscripts de `adipiciu` e `bourama1` | GPL-3.0 | Não misturar sem adoptar a GPL |
| `adit7494/TTwarsBotSharp` | Diz MIT | **Não usar como MIT:** deriva deste projecto, que não tem licença |
| TravianBot-Ultra | Própria, restritiva | Não copiar código |

---

## 5. O que os utilizadores pedem e criticam

**Pedem:** tempos por lista de farm e paragem com perdas, uso de recursos do herói, alertas de ataque, oásis.

**Criticam:** bans e avarias após actualizações do jogo.

Isto favorece uma ferramenta que diga o que está a fazer e que pare com segurança quando o jogo muda.

---

## 6. Roadmap sugerido

1. **Base:** migrações da base de dados, chaves próprias para aldeias e listas de farm, passwords cifradas.
2. **Alertas:** Telegram e Discord para ataque, conta retida e paragem.
3. **Farm inteligente:** intervalo por lista, paragem com perdas, inactivos por `map.sql`, lucro por hora.
4. **Economia:** armazém e celeiro automáticos, envio entre aldeias, festas, ferraria, socorro de cereal.
5. **Defesa activa:** evacuar recursos e, por último, tropas. Um erro aqui perde o exército.

Regra para todas: distinguir "desconhecido" de zero e "não verificado" de falhado, e mostrar a razão de cada decisão.

---

## 7. Limites desta análise

- O relatório de 2020 do Travian não pôde ser lido (certificado inválido), por isso não citamos os seus números.
- Greasy Fork e Codeberg recusaram a pesquisa automática; o Bitbucket não foi pesquisado.
- Páginas do Reddit não ficaram acessíveis para confirmação directa.
- As fórmulas dos projectos abertos não foram testadas contra o jogo.
