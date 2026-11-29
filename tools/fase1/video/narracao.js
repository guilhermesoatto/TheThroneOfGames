'use strict';

/**
 * Narração: um áudio por fala, com a voz "Microsoft Maria Desktop" (pt-BR, local).
 * A legenda usa o texto escrito; a voz recebe o mesmo texto com a pronúncia ajustada.
 */

const { execFileSync } = require('node:child_process');
const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');

const TAXA = 22050;
const BYTES_POR_SEGUNDO = TAXA * 2;

// Só afeta a voz. A ordem importa: termos mais longos primeiro.
const PRONUNCIA = [
  [/\.NET 10/g, 'ponto nét dez'],
  [/\.NET 8/g, 'ponto nét oito'],
  [/\.NET/g, 'ponto nét'],
  [/\bJWT\b/g, 'jota dáblio tê'],
  [/\bDDD\b/g, 'dê dê dê'],
  [/\bBDD\b/g, 'bê dê dê'],
  [/\bTDD\b/g, 'tê dê dê'],
  [/\bAPI\b/g, 'a pê i'],
  [/\bSQL\b/g, 'ésse quê éle'],
  [/\bHTTP\b/g, 'agá tê tê pê'],
  [/GraphQL/g, 'Gréfe quê éle'],
  [/MongoDB/g, 'Mongo dê bê'],
  [/\bMongo\b/g, 'Mongo'],
  [/Dapper/g, 'Déper'],
  [/Swagger/g, 'Suéguer'],
  [/Reqnroll/g, 'Réquin rôl'],
  [/Grafana/g, 'Grafâna'],
  [/Prometheus/g, 'Promitíus'],
  [/\bk6\b/g, 'cá seis'],
  [/\bp95\b/g, 'percentil noventa e cinco'],
  [/Authorize/g, 'Ótorais'],
  [/Try it out/g, 'Trai it áut'],
  [/Value Objects/g, 'Váliu Óbjects'],
  [/Event Storming/g, 'Ivént Stórming'],
  [/Domain Storytelling/g, 'Domêin Stóri télin'],
  [/problem\+json/g, 'problem djêisson'],
  [/correlation id/g, 'correlêichon i dê'],
  [/\bR(\d+)\b/g, 'regra $1'],
  [/\bms\b/g, 'milissegundos'],
];

const pronunciar = (texto) => PRONUNCIA.reduce((t, [padrao, som]) => t.replace(padrao, som), texto);

/** Lê o PCM de um WAV, ignorando blocos que não sejam o de dados. */
function lerPcm(arquivo) {
  const bytes = fs.readFileSync(arquivo);
  let posicao = 12;
  while (posicao + 8 <= bytes.length) {
    const nome = bytes.toString('ascii', posicao, posicao + 4);
    const tamanho = bytes.readUInt32LE(posicao + 4);
    if (nome === 'data') return bytes.subarray(posicao + 8, posicao + 8 + tamanho);
    posicao += 8 + tamanho + (tamanho % 2);
  }
  throw new Error(`WAV sem dados: ${arquivo}`);
}

function gravarWav(arquivo, pcm) {
  const cabecalho = Buffer.alloc(44);
  cabecalho.write('RIFF', 0);
  cabecalho.writeUInt32LE(36 + pcm.length, 4);
  cabecalho.write('WAVEfmt ', 8);
  cabecalho.writeUInt32LE(16, 16);
  cabecalho.writeUInt16LE(1, 20);
  cabecalho.writeUInt16LE(1, 22);
  cabecalho.writeUInt32LE(TAXA, 24);
  cabecalho.writeUInt32LE(BYTES_POR_SEGUNDO, 28);
  cabecalho.writeUInt16LE(2, 32);
  cabecalho.writeUInt16LE(16, 34);
  cabecalho.write('data', 36);
  cabecalho.writeUInt32LE(pcm.length, 40);
  fs.writeFileSync(arquivo, Buffer.concat([cabecalho, pcm]));
}

/** Gera os áudios que faltam e devolve, para cada texto, o arquivo e a duração em segundos. */
function sintetizar(textos, pasta) {
  fs.mkdirSync(pasta, { recursive: true });
  const itens = new Map(textos.map((texto) => {
    const voz = pronunciar(texto);
    const nome = crypto.createHash('sha256').update(voz).digest('hex').slice(0, 16);
    return [texto, { voz, arquivo: path.join(pasta, `${nome}.wav`) }];
  }));

  const faltam = [...itens.values()].filter((item) => !fs.existsSync(item.arquivo));
  if (faltam.length) {
    const manifesto = path.join(pasta, 'manifesto.json');
    fs.writeFileSync(manifesto, JSON.stringify(faltam.map((i) => ({ texto: i.voz, arquivo: i.arquivo }))));
    execFileSync('powershell.exe', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
      path.join(__dirname, 'win-tts.ps1'), '-Manifesto', manifesto], { stdio: 'inherit' });
  }

  for (const item of itens.values()) {
    item.duracao = lerPcm(item.arquivo).length / BYTES_POR_SEGUNDO;
  }
  return itens;
}

/** Monta a trilha: cada fala no instante em que a cena a começou, com silêncio no restante. */
function montarTrilha(falas, duracaoTotal, destino) {
  const trilha = Buffer.alloc(Math.ceil(duracaoTotal * TAXA) * 2);
  for (const { inicio, arquivo } of falas) {
    const deslocamento = Math.max(0, Math.round(inicio * TAXA) * 2);
    lerPcm(arquivo).copy(trilha, deslocamento);
  }
  gravarWav(destino, trilha);
}

// Quebra a fala em trechos curtos, em pontuação quando possível.
function trechos(texto, limite = 84) {
  const partes = texto.match(/[^.!?;:,]+[.!?;:,]*\s*/g) || [texto];
  const saida = [];
  let atual = '';
  for (const parte of partes) {
    if (atual && (atual + parte).length > limite) {
      saida.push(atual.trim());
      atual = '';
    }
    atual += parte;
    while (atual.length > limite) {
      const corte = atual.lastIndexOf(' ', limite);
      saida.push(atual.slice(0, corte).trim());
      atual = atual.slice(corte + 1);
    }
  }
  if (atual.trim()) saida.push(atual.trim());
  return saida;
}

const instante = (segundos) => {
  const ms = Math.round(segundos * 1000);
  const parte = (v, n = 2) => String(v).padStart(n, '0');
  return `${parte(Math.floor(ms / 3600000))}:${parte(Math.floor(ms / 60000) % 60)}:` +
    `${parte(Math.floor(ms / 1000) % 60)},${parte(ms % 1000, 3)}`;
};

/** Legendas SRT a partir das mesmas falas; o tempo de cada trecho é proporcional ao tamanho. */
function legendas(falas) {
  const blocos = [];
  for (const { inicio, duracao, texto } of falas) {
    const partes = trechos(texto);
    const letras = partes.reduce((soma, p) => soma + p.length, 0);
    let t = inicio;
    for (const parte of partes) {
      const fim = t + (duracao * parte.length) / letras;
      blocos.push(`${blocos.length + 1}\n${instante(t)} --> ${instante(fim - 0.05)}\n${parte}\n`);
      t = fim;
    }
  }
  return blocos.join('\n');
}

module.exports = { sintetizar, montarTrilha, legendas, pronunciar };
