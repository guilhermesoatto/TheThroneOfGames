'use strict';

/**
 * Grava somente a área do navegador, pelos quadros do protocolo de depuração do Chromium. Nada da
 * tela do computador aparece. O Chromium só envia um quadro quando a página muda, então cada quadro
 * dura até o próximo.
 */

const { execFileSync } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');

class Gravador {
  constructor(pasta) {
    this.pasta = path.join(pasta, 'quadros');
    fs.rmSync(this.pasta, { recursive: true, force: true });
    fs.mkdirSync(this.pasta, { recursive: true });
    this.quadros = [];
  }

  async iniciar(page) {
    this.page = page;
    this.cdp = await page.context().newCDPSession(page);
    this.cdp.on('Page.screencastFrame', (quadro) => {
      const arquivo = path.join(this.pasta, `${String(this.quadros.length).padStart(6, '0')}.jpg`);
      fs.writeFileSync(arquivo, Buffer.from(quadro.data, 'base64'));
      this.quadros.push({ arquivo, instante: quadro.metadata.timestamp });
      this.cdp.send('Page.screencastFrameAck', { sessionId: quadro.sessionId }).catch(() => {});
    });
    await this.armar();
    // O relógio do vídeo começa no primeiro quadro.
    for (let i = 0; i < 100 && !this.quadros.length; i++) await page.waitForTimeout(50);
    if (!this.quadros.length) {
      await page.evaluate(() => { document.body.style.opacity = '0.999'; });
      await page.waitForTimeout(500);
    }
    if (!this.quadros.length) throw new Error('o navegador não enviou nenhum quadro');
  }

  /** A captura precisa ser pedida de novo depois de trocar de página. */
  async armar() {
    // Antes de iniciar, não há o que pedir.
    if (!this.cdp) return;
    await this.cdp.send('Page.startScreencast',
      { format: 'jpeg', quality: 90, maxWidth: 1920, maxHeight: 1080, everyNthFrame: 1 });
  }

  /** Segundos desde o início do vídeo. */
  agora() {
    return Date.now() / 1000 - this.quadros[0].instante;
  }

  async parar() {
    this.duracao = this.agora();
    await this.cdp.send('Page.stopScreencast').catch(() => {});
  }

  montar(trilha, destino) {
    const lista = path.join(this.pasta, 'lista.txt');
    const origem = this.quadros[0].instante;
    const linhas = [];
    this.quadros.forEach((quadro, i) => {
      const proximo = i + 1 < this.quadros.length ? this.quadros[i + 1].instante - origem : this.duracao;
      const duracao = Math.max(0.001, proximo - (quadro.instante - origem));
      linhas.push(`file '${quadro.arquivo.replace(/\\/g, '/')}'`, `duration ${duracao.toFixed(4)}`);
    });
    // O ffmpeg ignora a duração do último item, por isso o último quadro é repetido.
    linhas.push(`file '${this.quadros.at(-1).arquivo.replace(/\\/g, '/')}'`);
    fs.writeFileSync(lista, linhas.join('\n'));

    execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-f', 'concat', '-safe', '0', '-i', lista, '-i', trilha,
      '-vf', 'fps=30,scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:(ow-iw)/2:(oh-ih)/2,format=yuv420p',
      '-c:v', 'libx264', '-preset', 'medium', '-crf', '21', '-c:a', 'aac', '-b:a', '128k', '-ar', '44100',
      '-t', this.duracao.toFixed(3), '-movflags', '+faststart', destino], { stdio: 'inherit' });
  }
}

const duracaoDoVideo = (arquivo) => Number(execFileSync('ffprobe',
  ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', arquivo], { encoding: 'utf8' }));

module.exports = { Gravador, duracaoDoVideo };
