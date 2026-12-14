# ATV-24 — Detecção automática de compartilhamento de tela (`DeviceKind.Screen`)

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Média |
| Estimativa | 1 dia |
| Requisitos | RF15 |
| Seções da análise | 4.7 (Fonte 1), 5.4 (estado "tela"), 10 |
| Depende de | ATV-02 (resultado), ATV-04, ATV-09, ATV-12 |

> ⚠️ **Fonte em aberto:** esta atividade previa reaproveitar o provedor do registro (`graphicsCapture*` no `ConsentStore`), que provavelmente parou de ser atualizado (análise 4.3 e 4.7). A fonte será a que a ATV-02 confirmar. Se a ATV-02 não encontrar nenhuma que funcione sem administrador, esta atividade se reduz a expor `IsScreenDetectionSupported = false` e a borda funciona só no modo manual (ATV-27).

## Objetivo
Implementar o `ScreenCaptureProvider` com a fonte confirmada na ATV-02 para detectar a captura de tela, mostrando o estado "tela" no ícone e alimentando a borda automática.

## Escopo
**Dentro**
- `ScreenCaptureProvider` (`IDeviceUsageProvider` para `DeviceKind.Screen`) com a fonte confirmada na ATV-02.
- Se a fonte não existir na versão do Windows, o recurso fica indisponível sem erro.
- Estado `Screen` no agregador e visual roxo de monitor no ícone (5.4).
- Linha "Tela: Zoom (desde 15:10)" no tooltip e no painel.
- Toast "Tela sendo compartilhada: Zoom" (respeitando pausa e ignorados).
- Expor `IsScreenDetectionSupported` para a UI (Configurações mostram "Não suportado nesta versão do Windows").

**Fora**
- Desenhar a borda (ATV-25) e decidir o alvo (ATV-26/27).

## Tarefas
- [ ] Implementar o provedor e a ativação condicional.
- [ ] Atualizar o visual do ícone e os textos.
- [ ] Mensagem de compatibilidade na janela de Configurações e no "Sobre" (tabela da ATV-02).
- [ ] Testes unitários com uma fonte falsa.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| X1 | Compartilhar a tela no Meet (Chrome/Edge) | Estado `Screen`; ícone roxo; tooltip "Tela: Google Chrome" (T21) |
| X2 | Compartilhar no Teams e no Zoom | Resultado igual ao da tabela da ATV-02 (T22) |
| X3 | Parar o compartilhamento | Estado sai de `Screen` em ~1 s |
| X4 | Câmera + mic + tela no Teams | Pílula com os três ícones |
| X5 | Windows sem as chaves (Windows 10) | Recurso indisponível, sem erros, mensagem nas Configurações |
| X6 | OBS capturando monitor (Desktop Duplication) | Não detectado (limitação conhecida e documentada) |

### DEVE
- Detectar a captura de tela nos apps confirmados pela ATV-02.
- Combinar o estado de tela com câmera e microfone.
- Informar claramente quando o recurso não é suportado.

### NÃO DEVE
- Iniciar qualquer captura de tela.
- Gerar erro ou consumo extra quando as chaves não existem.
- Prometer na UI detectar apps que a ATV-02 mostrou não serem detectáveis.

### Resultado esperado
O ícone passa a indicar também o compartilhamento de tela, com o app responsável, nos casos suportados pelo Windows; os demais casos ficam documentados e cobertos pelo modo manual.

## Definição de pronto
- [ ] X1–X6 aprovados.
