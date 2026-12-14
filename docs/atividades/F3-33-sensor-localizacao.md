# ATV-33 — Monitorar o uso da localização

| Campo | Valor |
|---|---|
| Fase | 3 — Extras (opcional) |
| Prioridade | Baixa |
| Estimativa | 0,5–1 dia |
| Requisitos | Novo (1.3: "pode entrar no futuro, se houver uma fonte que funcione sem administrador") |
| Seções da análise | 1.3, 4.3 |
| Depende de | ATV-04, ATV-09, ATV-12 |

> ⚠️ **Fonte em aberto:** esta atividade previa reaproveitar o registro (`ConsentStore\location`), que parou de ser atualizado (análise 4.3). Antes de implementar, fazer uma PoC para achar uma fonte que funcione sem administrador e em tempo real. Sem fonte, a atividade fica cancelada.

## Objetivo
Indicar quando um app usa a localização, com a fonte definida pela PoC acima.

## Escopo
**Dentro**
- `DeviceKind.Location` e um provedor para a fonte escolhida.
- Visual no ícone (pino azul) e linha no tooltip/painel.
- Opção "Monitorar localização" **desligada por padrão** (uso frequente por apps do sistema pode gerar ruído).
- Toast opcional.

**Fora**
- Outras capacidades (contatos, arquivos...).

## Fase de teste

### DEVE
- Detectar o app Mapas e um site com geolocalização no navegador.
- Permitir ligar/desligar sem reiniciar.
- Seguir as mesmas regras de validação de processo e ignorados.

### NÃO DEVE
- Ficar ligado por padrão.
- Alterar o comportamento de câmera, microfone e tela.
- Solicitar a localização pelo próprio app.

### Resultado esperado
Indicação opcional de uso da localização, sem impacto nos recursos principais.

## Definição de pronto
- [ ] Cenários acima verificados.
