# ATV-20 — Personalização do ícone: tamanho, opacidade, click-through, sempre visível, pulso contínuo e ocultar da captura

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Média |
| Estimativa | 1 dia |
| Requisitos | RF11, RF13, RF14, RNF04 |
| Seções da análise | 5.1, 5.2, 5.4, 8.1, 11.1 (T12) |
| Depende de | ATV-12, ATV-19 |

## Objetivo
Permitir que o usuário ajuste o ícone ao seu uso: tamanho, opacidade, modo "sempre visível", pulso contínuo, atravessar cliques e esconder o ícone de gravações e compartilhamentos de tela.

## Escopo
**Dentro**
- **Tamanho**: 24 a 64 px (DIPs), padrão 40.
- **Opacidade**: 40% a 100%, padrão 90%.
- **Sempre visível** (RF11): cinza translúcido em `Idle`.
- **Pulso contínuo** (pedido do usuário, 15/12/2026): opção "Manter o ícone pulsando enquanto houver uso", **desligada por padrão**. Ligada, o ícone flutuante pulsa sem parar enquanto houver uso (em vez do pulso de ~3 s da ATV-12) e para ao voltar a `Idle`. Desligada, vale o comportamento da ATV-12.
  - Só o ícone flutuante; o ícone da bandeja não anima.
  - Continua respeitando "Efeitos de animação" do Windows desligado (sem pulso nenhum).
  - Campo novo `pulseContinuously` no `settings.json` (análise, seção 8.1), com `AppSettings.PulseContinuously` = `false`.
- **Click-through**: alterna `WS_EX_TRANSPARENT | WS_EX_LAYERED` em tempo real. Com click-through ligado, o ícone não recebe cliques — o acesso ao painel e ao menu passa a ser pela bandeja.
- **Ocultar da captura** (RF13): `SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE)`.
  - Exige Windows 10 2004+. Em versões anteriores (o RNF06 aceita 1903), desabilitar a opção na UI com explicação. **Não** usar `WDA_MONITOR` como *fallback* (ele mostra uma caixa preta na captura, o que denuncia o ícone).

**Fora**

## Tarefas
- [x] Ligar tamanho/opacidade ao ViewModel do ícone.
- [x] Pulso contínuo: campo `PulseContinuously` em `AppSettings`, item nas Configurações, `Storyboard` com repetição infinita enquanto houver uso (mesma animação e mesma taxa de 30 quadros por segundo do pulso da ATV-12), parado em `Idle`, ao desligar a opção e ao pausar a animação do Windows; mudança aplicada na hora.
- [x] Estado `Idle` visual para "sempre visível".
- [x] Alternância de click-through sem recriar a janela.
- [x] Detecção de versão do Windows (`RtlGetVersion` / build ≥ 19041) para habilitar "ocultar da captura".
- [x] Item na bandeja "Desligar click-through" quando ele estiver ligado (para o usuário não "perder" o ícone).

### Decisões da implementação (16/12/2026)
- Tamanho por escala do desenho de 40 DIPs (`LayoutTransform`): a janela acompanha o tamanho e as formas são redesenhadas, nítidas. Os selos (contador e pausa) escalam junto.
- Opacidade aplicada à janela inteira; o pulso continua animando a opacidade do conteúdo (os dois se multiplicam).
- `Idle` no modo "sempre visível": círculo cinza translúcido com os dois símbolos (câmera e microfone) menores.
- "Mostrar o ícone flutuante" (desligado esconde o ícone em qualquer estado) também passou a valer, junto com o modo (`FloatingIconVisibility`).
- Click-through: liga `WS_EX_TRANSPARENT | WS_EX_LAYERED` e, ao desligar, tira só o `WS_EX_TRANSPARENT` (o WPF precisa do `WS_EX_LAYERED` na janela transparente). Ligado, fecha o painel e cancela clique ou arraste pendente.
- Versão do Windows por `Environment.OSVersion` (o .NET lê com `RtlGetVersion`), build ≥ 19041. Sem suporte, a opção fica desabilitada com o texto "Disponível a partir do Windows 10 versão 2004." e o valor salvo é ignorado.
- Pulso contínuo: `Storyboard` próprio com repetição infinita (mesma animação e 30 qps do pulso curto). Enquanto ele toca, o pulso curto não é pedido. "Efeitos de animação" desligados com o ícone pulsando param o pulso na hora (`SystemParameters.StaticPropertyChanged`).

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
| P9 | "Pulso contínuo" ligado e microfone em uso por 1 min | Ícone pulsa o tempo todo; para ao encerrar o uso |
| P10 | Desligar "Pulso contínuo" com o ícone pulsando | Pulso para na hora; o próximo uso tem só o pulso de ~3 s |
| P11 | "Pulso contínuo" ligado e "Efeitos de animação" do Windows desligado | Sem pulso |
| P12 | "Pulso contínuo" ligado, uso ativo por 10 min | CPU do app baixa (RNF01); anotar o valor no Gerenciador de Tarefas |

### DEVE
- Aplicar cada ajuste imediatamente, sem reiniciar.
- Excluir o ícone de capturas quando a opção estiver ligada e o Windows suportar.
- Oferecer sempre um caminho (bandeja) para desfazer o click-through.
- Manter o pulso de ~3 s (ATV-12) como padrão; o pulso contínuo só com a opção ligada.

### NÃO DEVE
- Usar `WDA_MONITOR` como alternativa (caixa preta na captura).
- Deixar o ícone sem forma de interação e sem aviso quando o click-through estiver ligado.
- Permitir opacidade abaixo de 40% (o ícone ficaria inútil como aviso).
- Pulsar com nada em uso (inclusive no modo "sempre visível") ou com as animações do Windows desligadas.

### Resultado esperado
Ícone ajustável ao gosto do usuário, que pode ficar invisível para quem assiste a uma apresentação e não atrapalhar cliques quando desejado.

## Definição de pronto
- [x] P1–P12 encerrados (P8 se houver VM disponível). Decisão do usuário em 27/12/2026.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Compile e abra o app; abra o app Câmera para deixar o ícone visível. P8 precisa de uma VM com Windows 10 1909.

### Sequência
1. **P1 — Tamanho** ☑️: nas Configurações, ponha o tamanho em 24 e depois em 64. Esperado: o ícone redimensiona, nítido.
2. **P2 — Opacidade** ☑️: ponha a opacidade em 40%. Esperado: translúcido, ainda legível.
3. **P3 — Sempre visível** ☑️: ligue **sempre visível** e feche a Câmera. Esperado: ícone cinza visível.
4. **P4 — Click-through** ☑️: ligue o click-through, ponha o ícone sobre um botão de outra janela e clique. Esperado: o clique vai para a janela de baixo.
5. **P5 — Desfazer pela bandeja** ☑️: desligue o click-through pelo menu da bandeja. Esperado: o ícone volta a receber cliques.
6. **P6 — Ocultar da captura em chamada** ☑️: ligue **Ocultar da captura**, compartilhe a tela no Teams ou no Meet e peça para alguém (ou uma segunda conta) olhar. Esperado: o ícone não aparece para quem assiste.
7. **P7 — Ocultar da gravação** ☑️: grave a tela com a Ferramenta de Captura ou o OBS. Esperado: o ícone não aparece na gravação.
8. **P8 — Windows 10 1909** ☑️: na VM, abra as Configurações. Esperado: **Ocultar da captura** desabilitada, com explicação. Sem VM: ➖.
9. **P9 — Pulso contínuo** ☑️: ligue **Manter o ícone pulsando** e grave no Gravador de Som por 1 min. Esperado: o ícone pulsa o tempo todo e para ao parar a gravação.
10. **P10 — Desligar o pulso contínuo** ☑️: com o ícone pulsando, desligue a opção. Esperado: o pulso para na hora; ao gravar de novo, só o pulso de ~3 s.
11. **P11 — Animações do Windows** ☑️: religue a opção e, em **Configurações → Acessibilidade → Efeitos visuais**, desligue **Efeitos de animação**; grave. Esperado: sem pulso. Religue os efeitos ao final.
12. **P12 — CPU** ☑️: com a opção ligada, deixe um uso ativo por 10 min e anote a CPU do app no Gerenciador de Tarefas. Esperado: baixa (RNF01).
