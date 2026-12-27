# ATV-14 — Ícone flutuante: tooltip, painel de apps e interações

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Média (tooltip é critério de aceite do MVP) |
| Estimativa | 1 dia |
| Requisitos | RF07, RNF04 |
| Seções da análise | 5.4 (tooltip), 5.5 |
| Depende de | ATV-08, ATV-12, ATV-13 |

## Objetivo
Mostrar quais apps estão usando cada dispositivo (tooltip e painel) e implementar as interações de clique, clique duplo e botão direito.

## Alteração de 26/12/2026 (pedido do usuário)
O painel abre ao passar o mouse, sem clique. Substitui o tooltip e o "clique abre/fecha" descritos abaixo.
- Abre depois de 300 ms com o ponteiro no ícone, sem ativar a janela (RNF04); fecha assim que o ponteiro sai do ícone, do painel e do espaço entre os dois (posição conferida a cada 50 ms, só com o painel aberto; `PanelPlacement.KeepsOpen`), para dar para chegar ao painel e usar o menu de cada app.
- Clique no ícone ou no painel: fixa o painel (ativa a janela) até um clique fora, `Esc` ou outro clique no ícone.
- O tooltip saiu, porque repetiria o painel; o mesmo texto continua disponível para leitores de tela.
- Não abre com nada em uso (modo "sempre visível"), durante um arraste, com o menu do ícone aberto ou com click-through ligado.

Testes manuais novos:
1. **H-1** ✅: com a câmera em uso, pare o mouse no ícone. Esperado: o painel abre e a janela em uso continua com o foco.
2. **H-2** ☑️: passe rápido pelo ícone. Esperado: o painel não abre.
3. **H-3** ✅: leve o mouse do ícone ao painel e use o botão direito num app. Esperado: o painel continua aberto e o menu funciona.
4. **H-4** ✅: tire o mouse dos dois. Esperado: o painel fecha na hora.
5. **H-5** ✅: clique no ícone com o painel aberto e tire o mouse. Esperado: o painel fica; fecha com clique fora, `Esc` ou novo clique no ícone.
6. **H-6** ☑️: arraste o ícone, dê dois cliques e use o botão direito nele. Esperado: tudo funciona e o painel não atrapalha.
7. **H-7** ✅: clique com o botão direito no ícone e depois em outra janela; repita com `Esc`. Esperado: o menu fecha nos dois casos (correção de 26/12/2026: o ícone não recebe o foco, então o menu ficava preso na tela).

## Escopo
**Dentro**
- **Tooltip** ao passar o mouse: "Câmera: Microsoft Teams (desde 14:32) · Microfone: Teams, Discord".
- **Clique simples**: abre/fecha um painel pequeno, ancorado ao ícone, com a lista por dispositivo (nome + "desde HH:mm").
- **Clique duplo**: abre `ms-settings:privacy-webcam` (se câmera em uso) ou `ms-settings:privacy-microphone`.
- **Botão direito**: menu com "Ocultar até o próximo uso", "Configurações", "Sair".
- "Ocultar até o próximo uso": esconde o ícone até o estado passar por `Idle` e voltar a ter uso.
- Painel fecha ao clicar fora ou pressionar `Esc`.

**Fora**
- Ícones dos apps no painel (ATV-23).

## Tarefas
- [x] Tooltip ligado ao ViewModel (atualiza enquanto aberto).
- [x] Painel posicionado para não sair da tela. Ficou uma janela sem barra de tarefas que **é ativada** ao abrir: só assim recebe o `Esc` e percebe o clique fora (perde a ativação). O RNF04 permite, porque o usuário clicou no ícone; o ícone em si continua sem ativação.
- [x] Separar clique de clique duplo (o clique simples espera o tempo de clique duplo do Windows; o clique simples não abre e fecha o painel no duplo).
- [x] `Process.Start(new ProcessStartInfo("ms-settings:...") { UseShellExecute = true })`.
- [x] Menu de contexto com textos de `Strings.resx` ("Configurações" desabilitado até a ATV-19).
- [x] Lógica de "ocultar até o próximo uso" no ViewModel.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| T-1 | Passar o mouse com Teams usando câmera e mic | Tooltip lista Teams nas duas linhas, com horário |
| T-2 | Clique simples | Painel abre com a lista; segundo clique fecha |
| T-3 | Clique fora do painel / `Esc` | Painel fecha |
| T-4 | Clique duplo com câmera em uso | Abre Configurações → Privacidade → Câmera |
| T-5 | Clique duplo só com microfone | Abre Privacidade → Microfone |
| T-6 | "Ocultar até o próximo uso" | Ícone some; reaparece no próximo uso após `Idle` |
| T-7 | Novo app começa a usar com o painel aberto | Lista atualiza sem fechar |
| T-8 | Ícone no canto inferior direito | Painel abre para dentro da tela |
| T-9 | "Sair" | App fecha, ícone da bandeja some |

### DEVE
- Mostrar nome amigável e horário de início de cada app.
- Abrir a tela de privacidade correta no clique duplo.
- Manter o painel inteiro dentro da área visível.
- Usar textos do arquivo de recursos.

### NÃO DEVE
- Roubar o foco de outra janela ao mostrar o tooltip.
- Abrir o painel por engano durante um arraste.
- Deixar "Ocultar até o próximo uso" esconder o ícone para sempre.

### Resultado esperado
O usuário descobre em um gesto **quem** está usando a câmera e o microfone e chega rapidamente às configurações de privacidade do Windows.

## Definição de pronto
- [x] T-1 a T-9 aprovados (15/12/2026).

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Compile e abra o app. Para os passos com Teams, a pré-visualização do Meet no Chrome também serve.

### Sequência
1. **T-1 — Tooltip** ✅: entre numa chamada com câmera e microfone e passe o mouse no ícone. Esperado: o app nas duas linhas (câmera e microfone), com o horário de início.
2. **T-2 — Painel** ✅: clique uma vez no ícone; depois clique de novo. Esperado: o painel abre com a lista e fecha no segundo clique.
3. **T-3 — Fechar o painel** ✅: abra o painel e clique fora dele; abra de novo e pressione `Esc`. Esperado: fecha nos dois casos.
4. **T-7 — Lista ao vivo** ✅: com o painel aberto, comece a gravar no Gravador de Som. Esperado: a lista atualiza sem fechar o painel.
5. **T-4 — Clique duplo com câmera** ✅: dê dois cliques no ícone. Esperado: abre **Configurações → Privacidade → Câmera**.
6. **T-5 — Clique duplo só com microfone** ✅: saia da chamada, deixe só o Gravador gravando e dê dois cliques. Esperado: abre **Privacidade → Microfone**.
7. **T-8 — Ícone no canto** ✅: arraste o ícone para o canto inferior direito e abra o painel. Esperado: o painel abre para dentro da tela.
8. **T-6 — Ocultar até o próximo uso** ✅: botão direito → **Ocultar até o próximo uso**; pare todos os usos e comece um novo. Esperado: o ícone some e reaparece no novo uso.
9. **T-9 — Sair** ✅: botão direito → **Sair**. Esperado: o app fecha e o ícone da bandeja some.
