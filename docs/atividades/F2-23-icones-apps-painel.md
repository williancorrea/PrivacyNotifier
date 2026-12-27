# ATV-23 — Ícones dos apps no painel

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Baixa |
| Estimativa | 0,5–1 dia |
| Requisitos | RF07 (enriquecimento) |
| Seções da análise | 7.2 (`AppInfoResolver`: nome amigável + ícone), 12 (Fase 2) |
| Depende de | ATV-08, ATV-14 |

## Objetivo
Mostrar o ícone de cada app ao lado do nome no painel e nos toasts, para identificação visual rápida.

## Escopo
**Dentro**
- Win32: ícone extraído do executável (`SHGetFileInfo` / `IShellItemImageFactory`) em 32 px, ajustado ao DPI.
- Empacotados: logo do manifesto do pacote (`Package.Logo`), com *fallback* para ícone genérico.
- Ícone genérico quando o arquivo não existe ou não tem ícone.
- Cache em memória por `AppId` + tamanho.
- Ícone no toast via `AppLogoOverride` (copiar para pasta temporária do app, se necessário).

**Fora**
- Ícones no menu da bandeja.

## Tarefas
- [x] Estender `IAppInfoResolver` com `GetIcon(appId, sizePx)` assíncrono. *(Feito numa interface própria, `IAppIconResolver<TImage>.GetIconAsync(appId, packageFamilyName, sizePx)`: o Core não depende do WPF, então o tipo da imagem é genérico e o App usa `BitmapSource`.)*
- [x] Converter `HICON` para `BitmapSource` congelado (`Freeze()`) e liberar o `HICON` (`DestroyIcon`).
- [x] Atualizar o template do painel.
- [x] Limpar arquivos temporários de ícones de toast ao sair.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| K1 | Teams, Chrome, Discord, OBS em uso | Ícones corretos no painel |
| K2 | App Câmera (empacotado) | Logo do pacote |
| K3 | Executável sem ícone | Ícone genérico |
| K4 | Monitor 200% | Ícone nítido |
| K5 | Abrir/fechar o painel 500× | Contagem de GDI *handles* estável |
| K6 | Toast de início de uso | Mostra o ícone do app |

### DEVE
- Exibir o ícone correto de apps Win32 e empacotados.
- Liberar todos os *handles* de ícone.
- Carregar ícones fora da thread da UI.

### NÃO DEVE
- Vazar GDI *handles* ou memória.
- Atrasar a abertura do painel esperando ícones (mostrar o genérico e trocar quando carregar).
- Buscar ícones na internet.

### Resultado esperado
Painel e toasts com o ícone de cada app, deixando a identificação imediata, sem custo perceptível de desempenho.

## Definição de pronto
- [x] K1–K6 encerrados. Decisão do usuário em 27/12/2026.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Compile e abra o app. Para o K5, ligue no Gerenciador de Tarefas → **Detalhes** a coluna **Objetos GDI**.

### Sequência
1. **K1 — Apps Win32** ☑️: use câmera ou microfone no Teams, Chrome, Discord e OBS (os que tiver) e abra o painel. Esperado: o ícone certo de cada app.
2. **K2 — App empacotado** ☑️: abra o app Câmera. Esperado: o logo do pacote no painel.
3. **K3 — Executável sem ícone** ☑️: use o microfone num executável sem ícone (ex.: um app de console de teste). Esperado: ícone genérico.
4. **K6 — Toast** ☑️: confira o toast de início de uso do passo 1. Esperado: mostra o ícone do app.
5. **K4 — DPI 200%** ☑️: mude a escala para 200% e abra o painel. Esperado: ícones nítidos.
6. **K5 — Vazamento de GDI** ☑️: anote **Objetos GDI** do app, abra e feche o painel muitas vezes (ou deixe o agente automatizar as 500 vezes) e compare. Esperado: contagem estável.
