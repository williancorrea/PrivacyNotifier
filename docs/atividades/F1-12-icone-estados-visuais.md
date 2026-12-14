# ATV-12 — Ícone flutuante: estados visuais e animação

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1 dia |
| Requisitos | RF04, RF05, RF11 (base), RNF01, RNF07 |
| Seções da análise | 5.4 |
| Depende de | ATV-09, ATV-11 |

## Objetivo
Desenhar o ícone em cada estado (microfone, câmera, os dois, e depois tela e pausa) com ícones vetoriais, contador de apps e uma animação de pulso curta no início do uso.

## Escopo
**Dentro**
- `IndicatorViewModel` (CommunityToolkit.Mvvm) com `State`, `ActiveApps`, `AppCount`, `IsPaused`.
- Visuais vetoriais (Path/Geometry, sem bitmaps) — escalam com DPI:
  | Estado | Visual |
  |---|---|
  | Só microfone | Círculo laranja + microfone |
  | Só câmera | Círculo vermelho + câmera |
  | Câmera + microfone | Pílula vermelha com os dois ícones |
  | Tela (Fase 2) | Ícone de monitor roxo na pílula — já deixar o *slot* previsto |
  | Pausado | Pequeno "pause" sobreposto |
- Contador de apps quando houver mais de um.
- Pulso suave por ~3 s no início do uso; depois estático.
- Tamanho padrão 40×40 px (DIPs, escalado pelo DPI).
- Ocultar quando `Idle` (modo padrão `OnlyWhenActive`), com o atraso de ~1 s já aplicado pelo agregador.

**Fora**
- Modo "sempre visível" cinza, tamanho e opacidade configuráveis (ATV-20).

## Tarefas
- [ ] Criar o ViewModel e ligá-lo ao `StateChanged` do agregador (`Dispatcher.BeginInvoke`).
- [ ] Criar os `DataTemplate`s/estilos por estado.
- [ ] Animação de pulso com `Storyboard` em `Opacity`/`ScaleTransform` (GPU), parada ao final.
- [ ] Contraste: contorno branco fino para o ícone ficar visível em fundos claros e escuros.
- [ ] Respeitar "Mostrar animações" do Windows (`SystemParameters.ClientAreaAnimation`) — sem pulso se desligado.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| I1 | Gravador de Voz | Círculo laranja com microfone (T02) |
| I2 | App Câmera | Círculo vermelho com câmera (T01) |
| I3 | Teams com câmera e microfone | Pílula vermelha com os dois (T03) |
| I4 | Dois apps no microfone | Contador "2" |
| I5 | Início do uso | Pulso por ~3 s e depois para |
| I6 | Monitor em 100%, 150% e 200% | Ícone nítido, sem serrilhado |
| I7 | Fundo branco e fundo preto | Ícone legível nos dois |
| I8 | Animações do Windows desligadas | Sem pulso |
| I9 | Ícone visível e parado por 10 min | CPU ~0% (sem animação contínua) |

### DEVE
- Diferenciar claramente microfone, câmera e os dois.
- Atualizar o visual em menos de 100 ms após o evento do agregador.
- Ser nítido em qualquer DPI.
- Parar a animação após o pulso inicial.

### NÃO DEVE
- Usar animação contínua (contradiz o RNF01 e distrai).
- Depender só de cor para diferenciar estados (o símbolo também muda — acessibilidade).
- Atualizar elementos de UI fora da thread do `Dispatcher`.

### Resultado esperado
Ícone claro e reconhecível em cada estado, com pulso discreto no início e consumo de CPU próximo de zero quando parado.

## Definição de pronto
- [ ] I1–I9 aprovados.
- [ ] Capturas de cada estado anexadas ao PR.
