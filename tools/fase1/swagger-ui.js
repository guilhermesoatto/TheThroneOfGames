'use strict';

/** Usa o Swagger UI como uma pessoa: abre a rota, clica em "Try it out", preenche e executa. */
class SwaggerUi {
  constructor(page, baseUrl, { pausaMs = 0 } = {}) {
    this.page = page;
    this.baseUrl = baseUrl;
    this.pausaMs = pausaMs;
  }

  async abrir() {
    await this.page.goto(`${this.baseUrl}/swagger/index.html`);
    await this.page.locator('.opblock').first().waitFor();
  }

  async pausar(fator = 1) {
    if (this.pausaMs) await this.page.waitForTimeout(this.pausaMs * fator);
  }

  operacao(metodo, rota) {
    return this.page.locator(`.opblock.opblock-${metodo}`)
      .filter({ has: this.page.locator(`.opblock-summary-path[data-path="${rota}"]`) });
  }

  /**
   * Executa uma rota pela tela. Devolve o que a API respondeu e só retorna depois de o mesmo status
   * aparecer no quadro "Server response".
   */
  async executar(metodo, rota, { parametros = {}, corpo } = {}) {
    const bloco = this.operacao(metodo, rota);
    if (!(await bloco.getAttribute('class')).includes('is-open')) {
      await bloco.locator('.opblock-summary-control').click();
    }
    // O Swagger UI monta o conteúdo da rota aos poucos: o botão é o sinal de que terminou.
    // Depois de aberta, aparece também um botão "Reset" com a mesma classe.
    const experimentar = bloco.locator('button.try-out__btn:not(.reset)');
    await experimentar.waitFor();
    if ((await experimentar.innerText()).includes('Try it out')) await experimentar.click();

    const limpar = bloco.locator('button.btn-clear');
    if (await limpar.count()) await limpar.click();

    for (const [nome, valor] of Object.entries(parametros)) {
      await bloco.locator(`tr[data-param-name="${nome}"] input`).fill(String(valor));
    }
    if (corpo !== undefined) {
      await bloco.locator('textarea.body-param__text').fill(JSON.stringify(corpo, null, 2));
    }
    await this.pausar();

    const caminho = rota.replace(/\{(\w+)\}/g, (_, nome) => parametros[nome]);
    const chegada = this.page.waitForResponse((r) =>
      r.request().method() === metodo.toUpperCase() && new URL(r.url()).pathname === caminho);
    await bloco.locator('button.execute').click();
    const resposta = await chegada;

    const status = resposta.status();
    const quadro = bloco.locator('.live-responses-table tbody td.response-col_status').first();
    await quadro.filter({ hasText: String(status) }).waitFor();
    await bloco.locator('.live-responses-table').first().scrollIntoViewIfNeeded();
    await this.pausar(2);

    const texto = await resposta.text();
    let dados = texto;
    try {
      dados = texto ? JSON.parse(texto) : null;
    } catch {
      // Resposta sem JSON.
    }

    return { status, dados, correlationId: resposta.headers()['x-correlation-id'] };
  }

  async fechar(metodo, rota) {
    const bloco = this.operacao(metodo, rota);
    if ((await bloco.getAttribute('class')).includes('is-open')) {
      await bloco.locator('.opblock-summary-control').click();
    }
  }

  async #comAutorizacaoAberta(acao) {
    await this.page.locator('.auth-wrapper button.authorize').click();
    const janela = this.page.locator('.modal-ux');
    await janela.waitFor();
    await acao(janela);
    await janela.locator('button.btn-done').click();
    await janela.waitFor({ state: 'detached' });
  }

  async autorizar(token) {
    await this.#comAutorizacaoAberta(async (janela) => {
      const sair = janela.locator('button', { hasText: 'Logout' });
      if (await sair.count()) await sair.click();
      await janela.locator('input').fill(token);
      await this.pausar();
      await janela.locator('button[type="submit"]').click();
      await janela.locator('button', { hasText: 'Logout' }).waitFor();
      await this.pausar();
    });
  }

  async sair() {
    await this.#comAutorizacaoAberta(async (janela) => {
      const sair = janela.locator('button', { hasText: 'Logout' });
      if (await sair.count()) await sair.click();
      await this.pausar();
    });
  }
}

module.exports = { SwaggerUi };
