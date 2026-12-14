# ATV-33 — Monitorar o uso da localização

| Campo | Valor |
|---|---|
| Fase | 3 — Extras (opcional) |
| Prioridade | Baixa |
| Estimativa | 0,5–1 dia |
| Requisitos | Novo (1.3: "pode entrar no futuro, porque usam o mesmo mecanismo") |
| Seções da análise | 1.3, 4.1 |
| Depende de | ATV-05, ATV-06, ATV-12 |

## Objetivo
Estender o `CapabilityAccessProvider` para a capacidade `location` do `ConsentStore`, indicando quando um app usa a localização.

## Escopo
**Dentro**
- `DeviceKind.Location` mapeado para `ConsentStore\location`.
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
Indicação opcional de uso da localização, reaproveitando o mesmo mecanismo, sem impacto nos recursos principais.

## Definição de pronto
- [ ] Cenários acima verificados.
