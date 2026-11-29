'use strict';

/** Páginas exibidas no vídeo: quadros, código, tabelas e saídas de comandos, em 1920 x 1080. */

const fs = require('node:fs');

const escapar = (t) => String(t).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

const ESTILO = `
  * { box-sizing: border-box; margin: 0; padding: 0; }
  body { width: 1920px; height: 1080px; overflow: hidden; background: #0f1b2d; color: #eef3fa;
         font-family: "Segoe UI", Arial, sans-serif; }
  header { padding: 34px 64px 0; }
  header h1 { font-size: 46px; font-weight: 650; }
  header p { font-size: 25px; color: #9fb3cc; margin-top: 6px; }
  main { position: absolute; left: 64px; right: 64px; top: 168px; bottom: 44px; }
  .capa { display: flex; flex-direction: column; justify-content: center; height: 1080px; padding: 0 140px; }
  .capa h1 { font-size: 82px; font-weight: 700; }
  .capa h2 { font-size: 40px; font-weight: 400; color: #7cc4ff; margin: 18px 0 46px; }
  .capa li { font-size: 31px; color: #cfdced; margin: 12px 0 0 34px; }
  ul.topicos li { font-size: 36px; line-height: 1.45; margin: 0 0 20px 40px; }
  table { width: 100%; border-collapse: collapse; background: #16263f; }
  th, td { text-align: left; padding: 14px 20px; border-bottom: 1px solid #2a3f60; }
  th { background: #1f3556; color: #bcd6f5; font-weight: 600; }
  tr.destaque td { background: #24496f; }
  pre { background: #0a1322; border: 1px solid #2a3f60; border-radius: 10px; padding: 24px 30px;
        font-family: "Cascadia Mono", Consolas, monospace; line-height: 1.45; white-space: pre;
        overflow: hidden; height: 100%; }
  pre .c { color: #7f9b84; } pre .k { color: #7cc4ff; } pre .s { color: #e8b778; }
  pre mark { background: #3d5a1e; color: #f2ffd9; }
  .moldura { width: 100%; height: 100%; background: #fff; border-radius: 10px; overflow: hidden; position: relative; }
  .moldura img { position: absolute; left: 0; top: 0; transform-origin: 0 0; transition: transform 2.4s ease-in-out; }
  .duas { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1fr); grid-template-rows: minmax(0, 1fr);
          gap: 28px; height: 100%; }
  .duas > div { min-width: 0; min-height: 0; display: flex; flex-direction: column; }
  .duas h3, .pilha h3 { font-size: 26px; color: #bcd6f5; margin-bottom: 8px; font-weight: 600; }
  .pilha { display: flex; flex-direction: column; gap: 16px; height: 100%; overflow: hidden; }
  .pilha > div { flex: none; }
  .pilha pre { height: auto; padding: 16px 30px; }
  pre.quebra { white-space: pre-wrap; overflow-wrap: anywhere; }
  .nota { font-size: 26px; color: #9fb3cc; margin-top: 22px; }
`;

// Reduz a fonte do código que não couber. O que ainda ficar cortado é marcado, e a gravação para.
const AJUSTE = `<script>
(() => {
  const area = document.querySelector('main');
  if (!area) return;
  const sobra = (e) => e.scrollWidth > e.clientWidth + 1 || e.scrollHeight > e.clientHeight + 1;
  const blocos = [...area.querySelectorAll('pre')];
  const pilha = area.querySelector('.pilha');
  const aReduzir = () => (pilha && sobra(pilha) ? blocos : blocos.filter(sobra));
  for (let passo = 0; passo < 40; passo++) {
    const alvos = aReduzir().filter((p) => parseFloat(p.style.fontSize) > 15);
    if (!alvos.length) break;
    for (const p of alvos) p.style.fontSize = (parseFloat(p.style.fontSize) - 0.5) + 'px';
  }
  document.body.dataset.cortado = aReduzir().length || sobra(area) ? 'sim' : '';
})();
</script>`;

const pagina = (corpo) => `<!doctype html><html lang="pt-BR"><head><meta charset="utf-8">
<style>${ESTILO}</style></head><body>${corpo}${AJUSTE}</body></html>`;

const comTitulo = (titulo, subtitulo, conteudo) =>
  pagina(`<header><h1>${escapar(titulo)}</h1><p>${escapar(subtitulo || '')}</p></header><main>${conteudo}</main>`);

const capa = (titulo, subtitulo, linhas) => pagina(`<div class="capa"><h1>${escapar(titulo)}</h1>
<h2>${escapar(subtitulo)}</h2><ul>${linhas.map((l) => `<li>${escapar(l)}</li>`).join('')}</ul></div>`);

const topicos = (titulo, subtitulo, itens) => comTitulo(titulo, subtitulo,
  `<ul class="topicos">${itens.map((i) => `<li>${escapar(i)}</li>`).join('')}</ul>`);

function tabelaHtml(cabecalho, linhas, { fonte = 27, destaques = [] } = {}) {
  return `<table style="font-size:${fonte}px"><thead><tr>${cabecalho.map((c) => `<th>${escapar(c)}</th>`).join('')}
</tr></thead><tbody>${linhas.map((l, i) => `<tr class="${destaques.includes(i) ? 'destaque' : ''}">${
    l.map((c) => `<td>${escapar(c)}</td>`).join('')}</tr>`).join('')}</tbody></table>`;
}

const tabela = (titulo, subtitulo, cabecalho, linhas, opcoes, nota) => comTitulo(titulo, subtitulo,
  tabelaHtml(cabecalho, linhas, opcoes) + (nota ? `<p class="nota">${escapar(nota)}</p>` : ''));

// Destaque simples de C#, Gherkin e JSON: comentários, textos e palavras-chave.
function colorir(codigo, destaques) {
  const palavras = /\b(public|private|sealed|static|class|record|return|var|new|if|is|null|async|await|true|false|this|get|override|readonly|Cenário|Dado|Quando|Então|E|Mas|Funcionalidade|Contexto)\b/g;
  return codigo.split('\n').map((linha) => {
    let html = escapar(linha);
    const comentario = /^\s*(\/\/|#)/.test(linha);
    if (comentario) {
      html = `<span class="c">${html}</span>`;
    } else {
      html = html.split(/("(?:[^"\\]|\\.)*")/).map((parte, i) =>
        i % 2 ? `<span class="s">${parte}</span>` : parte.replace(palavras, '<span class="k">$1</span>')).join('');
    }
    return destaques.some((d) => linha.includes(d)) ? `<mark>${html}</mark>` : html;
  }).join('\n');
}

const bloco = (codigo, fonte, destaques = [], quebrar = false) =>
  `<pre class="${quebrar ? 'quebra' : ''}" style="font-size:${fonte}px">${colorir(codigo, destaques)}</pre>`;

const codigo = (titulo, subtitulo, texto, { fonte = 23, destaques = [] } = {}) =>
  comTitulo(titulo, subtitulo, bloco(texto, fonte, destaques));

const partes = (lista) => lista.map((c) => `<div><h3>${escapar(c.titulo)}</h3>${
  c.html ?? bloco(c.texto, c.fonte || 20, c.destaques || [], c.quebrar)}</div>`).join('');

/** `larguras` define a proporção das colunas, como `[2, 1]`. */
const duasColunas = (titulo, subtitulo, esquerda, direita, larguras = [1, 1]) => comTitulo(titulo, subtitulo,
  `<div class="duas" style="grid-template-columns:${larguras.map((l) => `minmax(0, ${l}fr)`).join(' ')}">${
    partes([esquerda, direita])}</div>`);

/** Um bloco sobre o outro, cada um com a largura da tela: para código de linhas longas. */
const empilhados = (titulo, subtitulo, ...blocos) =>
  comTitulo(titulo, subtitulo, `<div class="pilha">${partes(blocos)}</div>`);

function tamanhoDoPng(bytes) {
  return { largura: bytes.readUInt32BE(16), altura: bytes.readUInt32BE(20) };
}

/** Um quadro grande dentro de uma moldura; `focar` aproxima uma região dele. */
function quadro(titulo, subtitulo, arquivoPng) {
  const bytes = fs.readFileSync(arquivoPng);
  const { largura, altura } = tamanhoDoPng(bytes);
  return comTitulo(titulo, subtitulo, `<div class="moldura"><img id="quadro" data-l="${largura}" data-a="${altura}"
src="data:image/png;base64,${bytes.toString('base64')}"></div>`);
}

/**
 * Aproxima uma região do quadro, em frações da largura e da altura da imagem. Sem argumentos,
 * mostra o quadro inteiro.
 */
async function focar(page, regiao = { x: 0, y: 0, l: 1, a: 1 }, semAnimacao = false) {
  await page.evaluate(([r, parado]) => {
    const img = document.getElementById('quadro');
    const caixa = img.parentElement.getBoundingClientRect();
    const largura = Number(img.dataset.l);
    const altura = Number(img.dataset.a);
    const escala = Math.min(caixa.width / (largura * r.l), caixa.height / (altura * r.a));
    const x = (caixa.width - largura * r.l * escala) / 2 - largura * r.x * escala;
    const y = (caixa.height - altura * r.a * escala) / 2 - altura * r.y * escala;
    if (parado) img.style.transition = 'none';
    img.style.transform = `translate(${x}px, ${y}px) scale(${escala})`;
    if (parado) requestAnimationFrame(() => { img.style.transition = ''; });
  }, [regiao, semAnimacao]);
}

module.exports = { capa, topicos, tabela, tabelaHtml, codigo, duasColunas, empilhados, comTitulo, quadro, focar, escapar };
