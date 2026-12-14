# ATV-20 — Personalização do ícone: tamanho, opacidade, click-through, sempre visível e ocultar da captura

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Média |
| Estimativa | 1 dia |
| Requisitos | RF11, RF13, RF14, RNF04 |
| Seções da análise | 5.1, 5.2, 5.4, 8.1, 11.1 (T12) |
| Depende de | ATV-12, ATV-19 |

## Objetivo
Permitir que o usuário ajuste o ícone ao seu uso: tamanho, opacidade, modo "sempre visível", atravessar cliques e esconder o ícone de gravações e compartilhamentos de tela.

## Escopo
**Dentro**
- **Tamanho**: 24 a 64 px (DIPs), padrão 40.
- **Opacidade**: 40% a 100%, padrão 90%.
- **Sempre visível** (RF11): cinza translúcido em `Idle`.
- **Click-through**: alterna `WS_EX_TRANSPARENT | WS_EX_LAYERED` em tempo real. Com click-through ligado, o ícone não recebe cliques — o acesso ao painel e ao menu passa a ser pela bandeja.
- **Ocultar da captura** (RF13): `SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE)`.
  - Exige Windows 10 2004+. Em versões anteriores (o RNF06 aceita 1903), desabilitar a opção na UI com explicação. **Não** usar `WDA_MONITOR` como *fallback* (ele mostra uma caixa preta na captura, o que denuncia o ícone).

**Fora**

## Tarefas
- [ ] Ligar tamanho/opacidade ao ViewModel do ícone.
- [ ] Estado `Idle` visual para "sempre visível".
- [ ] Alternância de click-through sem recriar a janela.
- [ ] Detecção de versão do Windows (`RtlGetVersion` / build ≥ 19041) para habilitar "ocultar da captura".
- [ ] Item na bandeja "Desligar click-through" quando ele estiver ligado (para o usuário não "perder" o ícone).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| P1 | Tamanho 24 e 64 | Ícone redimensiona, nítido |
| P2 | Opacidade 40% | Ícone translúcido, ainda legível |
| P3 | "Sempre visível" com nada em uso | Ícone cinza visível |
| P4 | Click-through ligado; clicar no ícone | O clique vai para a janela embaixo |
| P5 | Desligar click-through pela bandeja | Ícone volta a receber cliques |
| P6 | "Ocultar da captura" e compartilhar a tela no Teams/Meet | Ícone não aparece para quem assiste (T12) |
| P7 | "Ocultar da captura" e gravar com a Ferramenta de Captura / OBS | Ícone não aparece na gravação |
| P8 | Windows 10 1909 (VM) | Opção desabilitada com explicação |

### DEVE
- Aplicar cada ajuste imediatamente, sem reiniciar.
- Excluir o ícone de capturas quando a opção estiver ligada e o Windows suportar.
- Oferecer sempre um caminho (bandeja) para desfazer o click-through.

### NÃO DEVE
- Usar `WDA_MONITOR` como alternativa (caixa preta na captura).
- Deixar o ícone sem forma de interação e sem aviso quando o click-through estiver ligado.
- Permitir opacidade abaixo de 40% (o ícone ficaria inútil como aviso).

### Resultado esperado
Ícone ajustável ao gosto do usuário, que pode ficar invisível para quem assiste a uma apresentação e não atrapalhar cliques quando desejado.

## Definição de pronto
- [ ] P1–P8 aprovados (P8 se houver VM disponível).

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

### Preparação
- Compile e abra o app; abra o app Câmera para deixar o ícone visível. P8 precisa de uma VM com Windows 10 1909.

### Sequência
1. **P1 — Tamanho** ⏳: nas Configurações, ponha o tamanho em 24 e depois em 64. Esperado: o ícone redimensiona, nítido.
2. **P2 — Opacidade** ⏳: ponha a opacidade em 40%. Esperado: translúcido, ainda legível.
3. **P3 — Sempre visível** ⏳: ligue **sempre visível** e feche a Câmera. Esperado: ícone cinza visível.
4. **P4 — Click-through** ⏳: ligue o click-through, ponha o ícone sobre um botão de outra janela e clique. Esperado: o clique vai para a janela de baixo.
5. **P5 — Desfazer pela bandeja** ⏳: desligue o click-through pelo menu da bandeja. Esperado: o ícone volta a receber cliques.
6. **P6 — Ocultar da captura em chamada** ⏳: ligue **Ocultar da captura**, compartilhe a tela no Teams ou no Meet e peça para alguém (ou uma segunda conta) olhar. Esperado: o ícone não aparece para quem assiste.
7. **P7 — Ocultar da gravação** ⏳: grave a tela com a Ferramenta de Captura ou o OBS. Esperado: o ícone não aparece na gravação.
8. **P8 — Windows 10 1909** ⏳: na VM, abra as Configurações. Esperado: **Ocultar da captura** desabilitada, com explicação. Sem VM: ➖.
