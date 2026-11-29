# ADR-0012 — TheThroneOfGames.Monolith — Fase 1, conclusão da Fase D

> **Gerado por:** manualmente. O `tools/reflect.py` não aceita a fase `7-observability`, das tarefas
> E9 e E10, como já ocorreu na Fase A (ADR-0007).
> **Data:** 2026-11-29
> **Status:** **Accepted** — Fase D aprovada pelo Domain Expert em 2026-11-29.
> **Escopo:** somente a branch `release/fase-1-monolito`.

---

## Contexto

A Fase D é a última do plano (`docs/fase-1/PLANO-FASE-1.md`): entrega a documentação final (E9) e o
vídeo com o relatório de entrega (E10).

## Decisões

1. **Documentação:** o README foi validado seguindo só ele em um clone limpo. Documentos de outras
   fases ficam em `docs/fases-anteriores`.
2. **Vídeo gerado por código:** `tools/fase1/video/roteiro.js` é a fonte única das cenas e das
   falas. A voz é sintética e local, a captura mostra só a área do navegador, e as legendas saem do
   mesmo texto. O MP4 fica fora do Git. A versão aprovada tem a carga ao vivo no Grafana e o MongoDB
   real; sem Docker, o mesmo script usa evidências salvas e avisa isso na tela.
3. **Relatório:** `tools/generate-relatorio.js` gera o PDF com os dados de
   `tools/fase1/entrega.json`. O PDF só entra no repositório quando tiver o link do vídeo.
4. **Carga:** a rodada com o código da entrega, rotulada `entrega`, fica na evidência junto com as
   anteriores.
5. **Grafana:** o intervalo mínimo dos gráficos é de 5 s, igual ao da coleta da API.
6. **Imagens:** o `Dockerfile` da API usa imagens fixadas por digest, e o `Dockerfile` da raiz, sem
   uso, foi removido.

## Consequências

- Nada foi enviado ao GitHub. Os links do relatório e o GitHub Actions dependem desse envio, que só
  ocorre a pedido do Domain Expert.
- Não verificados: a construção da imagem da API, o `docker compose up` completo e o GitHub Actions.
- Senhas de desenvolvimento e chaves JWT de fases anteriores estão no histórico já publicado e devem
  ser tratadas como expostas.
- Para a entrega, faltam o link do vídeo e o PDF final.

## Supersede / Relacionados

- Supersede: *(nenhum)*
- Relacionado a: ADR-0006, ADR-0007, ADR-0011.
