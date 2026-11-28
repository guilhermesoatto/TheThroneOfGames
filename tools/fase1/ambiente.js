'use strict';

/**
 * Sobe a API da Fase 1, compilada em Release, num banco SQL Server descartável.
 * A chave JWT e a senha do administrador são geradas a cada execução e não são gravadas.
 *
 * Variáveis de ambiente:
 *   FCG_SQL_SERVER    instância do SQL Server (padrão: localhost\SQLEXPRESS)
 *   FCG_SQL_USER      usuário do SQL Server; sem ele, usa a autenticação do Windows
 *   FCG_SQL_PASSWORD  senha desse usuário
 */

const { spawn, execFileSync } = require('node:child_process');
const crypto = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');

const RAIZ = path.resolve(__dirname, '..', '..');
const SAIDA = path.join(__dirname, 'saida');
const PROJETO = path.join(RAIZ, 'TheThroneOfGames.API');

const segredo = (bytes = 32) => crypto.randomBytes(bytes).toString('base64url');

/** Atende à política da API: 8 ou mais caracteres, com letra, número e caractere especial. */
const senhaForte = () => `Aa1!${segredo(12)}`;

const esperar = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

function sqlServer() {
  const servidor = process.env.FCG_SQL_SERVER || 'localhost\\SQLEXPRESS';
  const usuario = process.env.FCG_SQL_USER;
  const senha = process.env.FCG_SQL_PASSWORD;
  const autenticacao = usuario ? `User Id=${usuario};Password=${senha}` : 'Integrated Security=True';

  return {
    conexao: (banco) =>
      `Server=${servidor};Initial Catalog=${banco};${autenticacao};TrustServerCertificate=True;Encrypt=False`,
    comando(consulta) {
      const credenciais = usuario ? ['-U', usuario] : ['-E'];
      // A senha vai por variável de ambiente, para não aparecer na lista de processos.
      return execFileSync('sqlcmd', ['-S', servidor, ...credenciais, '-C', '-b', '-h', '-1', '-W', '-Q', consulta],
        { encoding: 'utf8', env: { ...process.env, SQLCMDPASSWORD: senha || '' } });
    },
  };
}

function compilar() {
  execFileSync('dotnet', ['build', PROJETO, '-c', 'Release', '--nologo', '-v', 'quiet'], { stdio: 'inherit' });
}

async function iniciarAmbiente({ nome = 'demo', porta = 5199, configuracao = {}, observarLinha } = {}) {
  compilar();

  const sql = sqlServer();
  const banco = `fcg_${nome}_${Date.now()}`;
  const baseUrl = `http://localhost:${porta}`;
  const admin = { name: 'Admin Demonstração', email: 'admin@fcg.local', password: senhaForte() };

  fs.mkdirSync(SAIDA, { recursive: true });
  const arquivoDeLog = path.join(SAIDA, `api-${nome}.log`);
  const destino = fs.createWriteStream(arquivoDeLog);
  const linhas = [];
  let resto = '';

  const processo = spawn('dotnet', [path.join(PROJETO, 'bin', 'Release', 'net10.0', 'TheThroneOfGames.API.dll')], {
    cwd: PROJETO,
    env: {
      ...process.env,
      // Produção, com as chaves de demonstração ligadas de forma explícita.
      ASPNETCORE_ENVIRONMENT: 'Production',
      Swagger__Enabled: 'true',
      GraphQL__Ide: 'true',
      GraphQL__EnderecoDaTela: `${baseUrl}/graphql`,
      Activation__ExposeTokenInResponse: 'true',
      ASPNETCORE_URLS: `http://localhost:${porta}`,
      ConnectionStrings__DefaultConnection: sql.conexao(banco),
      Jwt__Key: segredo(),
      Seed__Admin__Name: admin.name,
      Seed__Admin__Email: admin.email,
      Seed__Admin__Password: admin.password,
      ...configuracao,
    },
  });

  const receber = (pedaco) => {
    destino.write(pedaco);
    const partes = (resto + pedaco.toString('utf8')).split(/\r?\n/);
    resto = partes.pop();
    for (const linha of partes) {
      observarLinha?.(linha);
      linhas.push(linha);
    }
    // Sob carga, o log passa de centenas de MB. Com um observador, a memória guarda só o fim.
    if (observarLinha && linhas.length > 5000) linhas.splice(0, linhas.length - 500);
  };
  processo.stdout.on('data', receber);
  processo.stderr.on('data', receber);

  async function parar() {
    if (processo.exitCode === null) {
      const fim = new Promise((resolve) => processo.once('exit', resolve));
      processo.kill();
      await fim;
    }
    destino.end();
    sql.comando(`IF DB_ID('${banco}') IS NOT NULL BEGIN ` +
      `ALTER DATABASE [${banco}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${banco}]; END`);
  }

  for (let tentativa = 0; tentativa < 120; tentativa++) {
    if (processo.exitCode !== null) break;
    try {
      const resposta = await fetch(`${baseUrl}/api/usuario/public-info`);
      if (resposta.ok) {
        return { baseUrl, banco, admin, arquivoDeLog, linhasDeLog: () => linhas, consultar: sql.comando, parar };
      }
    } catch {
      // A API ainda está subindo.
    }
    await esperar(500);
  }

  const cauda = linhas.slice(-15).join('\n');
  await parar();
  throw new Error(`A API não respondeu em ${baseUrl}. Fim do log:\n${cauda}`);
}

module.exports = { iniciarAmbiente, senhaForte, esperar, RAIZ, SAIDA };
