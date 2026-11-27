using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Bibliotecas;

/// <summary>Um jogo adquirido. O preço pago é fixado na aquisição (R3).</summary>
public sealed class ItemDaBiblioteca
{
    private ItemDaBiblioteca() { }

    internal ItemDaBiblioteca(Guid usuarioId, Guid jogoId, Preco precoPago, Guid? promocaoId, DateTime adquiridoEm)
    {
        Id = Guid.NewGuid();
        UsuarioId = usuarioId;
        JogoId = jogoId;
        PrecoPago = precoPago;
        PromocaoId = promocaoId;
        AdquiridoEm = adquiridoEm;
    }

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Guid JogoId { get; private set; }
    public Preco PrecoPago { get; private set; } = null!;
    public Guid? PromocaoId { get; private set; }
    public DateTime AdquiridoEm { get; private set; }
}

public sealed record JogoAdquiridoEvent(Guid UsuarioId, Guid JogoId, decimal PrecoPago, Guid? PromocaoId,
    DateTimeOffset Quando)
    : DomainEvent("JogoAdquirido", nameof(Biblioteca), UsuarioId, Quando,
        new Dictionary<string, object>
        {
            ["jogoId"] = JogoId,
            ["precoPago"] = PrecoPago,
            ["promocaoId"] = PromocaoId?.ToString() ?? string.Empty
        });

/// <summary>Os jogos de um usuário. Há uma biblioteca por usuário, identificada pelo ID dele.</summary>
public sealed class Biblioteca : AggregateRoot
{
    public static readonly ConflictError JogoJaAdquirido =
        new("biblioteca.jogo_ja_adquirido", "Este jogo já está na sua biblioteca.");

    public static readonly ConflictError JogoIndisponivel =
        new("biblioteca.jogo_indisponivel", "Este jogo não está disponível para aquisição.");

    public static readonly ForbiddenError AdministradorNaoAdquire =
        new("biblioteca.administrador_nao_adquire",
            "O perfil Administrador não adquire jogos. Use uma conta com perfil Usuário.");

    private readonly List<ItemDaBiblioteca> _itens;
    private readonly List<ItemDaBiblioteca> _itensNovos = [];

    private Biblioteca(Guid usuarioId, IEnumerable<ItemDaBiblioteca> itens)
    {
        Id = usuarioId;
        _itens = [.. itens];
    }

    public Guid UsuarioId => Id;
    public IReadOnlyList<ItemDaBiblioteca> Itens => _itens;

    /// <summary>Itens adquiridos desde a carga, ainda não gravados.</summary>
    public IReadOnlyList<ItemDaBiblioteca> ItensNovos => _itensNovos;

    public static Biblioteca Carregar(Guid usuarioId, IEnumerable<ItemDaBiblioteca> itens) => new(usuarioId, itens);

    public bool Possui(Guid jogoId) => _itens.Any(item => item.JogoId == jogoId);

    public Result<ItemDaBiblioteca> Adquirir(Jogo jogo, CotacaoDePreco cotacao, PerfilDeAcesso perfilDoComprador,
        DateTimeOffset agora)
    {
        if (perfilDoComprador == PerfilDeAcesso.Administrador) return AdministradorNaoAdquire; // R18
        if (Possui(jogo.Id)) return JogoJaAdquirido;                                           // R4
        if (!jogo.Disponivel) return JogoIndisponivel;                                         // R5

        var item = new ItemDaBiblioteca(Id, jogo.Id, cotacao.Preco, cotacao.PromocaoId, agora.UtcDateTime);
        _itens.Add(item);
        _itensNovos.Add(item);
        Registrar(new JogoAdquiridoEvent(Id, jogo.Id, cotacao.Preco.Valor, cotacao.PromocaoId, agora));
        return item;
    }
}
