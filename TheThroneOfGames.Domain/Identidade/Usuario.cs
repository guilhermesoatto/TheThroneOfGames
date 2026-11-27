using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Identidade;

public sealed class Usuario : AggregateRoot
{
    public const int TamanhoMaximoDoNome = 100;

    public static readonly ConflictError EmailEmUso = new("usuario.email_em_uso", "E-mail já cadastrado.");

    public static readonly NotFoundError NaoEncontrado = new("usuario.nao_encontrado", "Usuário não encontrado.");

    /// <summary>A mesma resposta para senha errada, conta inexistente e conta inativa.</summary>
    public static readonly UnauthorizedError AcessoNegado =
        new("usuario.acesso_negado", "Credenciais inválidas ou conta não ativada.");

    public static readonly ValidationError TokenInvalido =
        new("usuario.token_invalido", "Token inválido ou expirado.");

    private static readonly ForbiddenError PropriaConta =
        new("usuario.propria_conta", "O administrador não pode desativar nem rebaixar a própria conta.");

    private Usuario() { }

    public string Nome { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public string SenhaHash { get; private set; } = null!;
    public PerfilDeAcesso Perfil { get; private set; }
    public bool Ativo { get; private set; }

    /// <summary>Token de uso único (R9). Nulo depois de consumido ou invalidado.</summary>
    public string? TokenDeAtivacao { get; private set; }

    public SituacaoDaConta Situacao =>
        Ativo ? SituacaoDaConta.Ativa
        : TokenDeAtivacao is not null ? SituacaoDaConta.Pendente
        : SituacaoDaConta.Desativada;

    /// <summary>Cadastro público: o perfil é sempre Usuário (R1) e a conta nasce pendente.</summary>
    public static Result<Usuario> PreCadastrar(string? nome, Email email, string senhaHash, string tokenDeAtivacao,
        DateTimeOffset agora)
    {
        var criado = Novo(nome, email, senhaHash, PerfilDeAcesso.Usuario, ativo: false, tokenDeAtivacao);
        if (criado.IsSuccess)
            criado.Value.Registrar(new UsuarioPreCadastradoEvent(criado.Value.Id, agora));
        return criado;
    }

    /// <summary>Cadastro pelo painel: a conta nasce ativa, com o perfil escolhido (R13).</summary>
    public static Result<Usuario> CadastrarPorAdmin(string? nome, Email email, string senhaHash,
        PerfilDeAcesso perfil, DateTimeOffset agora)
    {
        var criado = Novo(nome, email, senhaHash, perfil, ativo: true, tokenDeAtivacao: null);
        if (criado.IsSuccess)
            criado.Value.Registrar(new UsuarioCadastradoPeloAdminEvent(criado.Value.Id, perfil, agora));
        return criado;
    }

    public static Result<Usuario> CriarAdministradorInicial(string? nome, Email email, string senhaHash,
        DateTimeOffset agora)
    {
        var criado = Novo(nome, email, senhaHash, PerfilDeAcesso.Administrador, ativo: true, tokenDeAtivacao: null);
        if (criado.IsSuccess)
            criado.Value.Registrar(new AdministradorInicialCriadoEvent(criado.Value.Id, agora));
        return criado;
    }

    public Result<Unit> Ativar(string? token, DateTimeOffset agora)
    {
        if (Situacao != SituacaoDaConta.Pendente || !string.Equals(token, TokenDeAtivacao, StringComparison.Ordinal))
            return TokenInvalido;

        Ativo = true;
        TokenDeAtivacao = null;
        Registrar(new UsuarioAtivadoEvent(Id, agora));
        return Result.Ok();
    }

    public Result<Unit> Autenticar(string senhaInformada, ISenhaHasher hasher, DateTimeOffset agora)
    {
        // A senha é conferida antes de olhar a situação, para o tempo de resposta não a revelar.
        var senhaConfere = hasher.Verificar(SenhaHash, senhaInformada);
        if (!senhaConfere || !Ativo)
            return AcessoNegado;

        Registrar(new AcessoConcedidoEvent(Id, agora));
        return Result.Ok();
    }

    public Result<Unit> AtualizarPerfil(string? nome, Email email, DateTimeOffset agora)
    {
        var nomeValido = ValidarNome(nome);
        if (nomeValido.IsFailure) return nomeValido.Error;

        Nome = nomeValido.Value;
        Email = email;
        Registrar(new PerfilAtualizadoEvent(Id, agora));
        return Result.Ok();
    }

    public Result<Unit> AlterarPerfilDeAcesso(PerfilDeAcesso perfil, Guid solicitanteId, DateTimeOffset agora)
    {
        if (perfil == Perfil) return Result.Ok();
        if (solicitanteId == Id) return PropriaConta;

        Perfil = perfil;
        Registrar(new PerfilDeAcessoAlteradoEvent(Id, perfil, agora));
        return Result.Ok();
    }

    /// <summary>É também o "excluir usuário" (R11). Um token pendente deixa de valer (R9).</summary>
    public Result<Unit> Desativar(Guid solicitanteId, DateTimeOffset agora)
    {
        if (solicitanteId == Id) return PropriaConta;
        if (Situacao == SituacaoDaConta.Desativada) return Result.Ok();

        Ativo = false;
        TokenDeAtivacao = null;
        Registrar(new UsuarioDesativadoEvent(Id, agora));
        return Result.Ok();
    }

    public Result<Unit> Reativar(DateTimeOffset agora)
    {
        if (Ativo) return Result.Ok();

        Ativo = true;
        TokenDeAtivacao = null;
        Registrar(new UsuarioReativadoEvent(Id, agora));
        return Result.Ok();
    }

    private static Result<Usuario> Novo(string? nome, Email email, string senhaHash, PerfilDeAcesso perfil,
        bool ativo, string? tokenDeAtivacao)
    {
        var nomeValido = ValidarNome(nome);
        if (nomeValido.IsFailure) return nomeValido.Error;

        return new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = nomeValido.Value,
            Email = email,
            SenhaHash = senhaHash,
            Perfil = perfil,
            Ativo = ativo,
            TokenDeAtivacao = tokenDeAtivacao
        };
    }

    private static Result<string> ValidarNome(string? nome) =>
        Texto.Obrigatorio(nome, TamanhoMaximoDoNome, "usuario.nome", "O nome");
}
