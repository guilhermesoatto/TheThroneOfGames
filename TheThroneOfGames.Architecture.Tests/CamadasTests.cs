using System.Collections;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using TheThroneOfGames.Application.Identidade;
using TheThroneOfGames.Domain.Bibliotecas;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;
using TheThroneOfGames.Infrastructure.Persistence;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace TheThroneOfGames.LayerTests;

/// <summary>
/// Impede que as camadas voltem a depender na direção errada:
/// API -> Infrastructure -> Application -> Domain.
/// </summary>
[TestClass]
public class CamadasTests
{
    private static readonly Assembly Dominio = typeof(Usuario).Assembly;
    private static readonly Assembly Aplicacao = typeof(UsuarioService).Assembly;
    private static readonly Assembly Infraestrutura = typeof(MainDbContext).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    private static readonly Architecture Arquitetura =
        new ArchLoader().LoadAssemblies(Dominio, Aplicacao, Infraestrutura, Api).Build();

    private static bool NaoDepende(Assembly origem, Assembly destino)
    {
        IArchRule regra = Types().That().ResideInAssembly(origem)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(destino));
        return regra.HasNoViolations(Arquitetura);
    }

    [TestMethod]
    public void Dominio_NaoDependeDasOutrasCamadas()
    {
        Assert.IsTrue(NaoDepende(Dominio, Aplicacao), "Domain -> Application");
        Assert.IsTrue(NaoDepende(Dominio, Infraestrutura), "Domain -> Infrastructure");
        Assert.IsTrue(NaoDepende(Dominio, Api), "Domain -> API");
    }

    [TestMethod]
    public void Aplicacao_NaoDependeDeInfraestruturaNemDaApi()
    {
        Assert.IsTrue(NaoDepende(Aplicacao, Infraestrutura), "Application -> Infrastructure");
        Assert.IsTrue(NaoDepende(Aplicacao, Api), "Application -> API");
    }

    [TestMethod]
    public void Infraestrutura_NaoDependeDaApi()
    {
        Assert.IsTrue(NaoDepende(Infraestrutura, Api), "Infrastructure -> API");
    }

    [TestMethod]
    public void Controle_AsRegrasEnxergamAsDependenciasQueExistem()
    {
        // Se estas dependências reais não fossem acusadas, os testes acima não provariam nada.
        Assert.IsFalse(NaoDepende(Aplicacao, Dominio));
        Assert.IsFalse(NaoDepende(Infraestrutura, Aplicacao));
        Assert.IsFalse(NaoDepende(Api, Aplicacao));
    }

    [TestMethod]
    public void Dominio_UsaSomenteABibliotecaPadrao()
    {
        var externas = Referencias(Dominio).Where(nome => !DaPlataforma(nome)).ToList();

        Assert.AreEqual(0, externas.Count, "O Domain referencia: " + string.Join(", ", externas));
    }

    [TestMethod]
    public void Aplicacao_UsaSomenteODominioEABibliotecaPadrao()
    {
        var externas = Referencias(Aplicacao)
            .Where(nome => !DaPlataforma(nome) && nome != Dominio.GetName().Name)
            .ToList();

        Assert.AreEqual(0, externas.Count, "A Application referencia: " + string.Join(", ", externas));
    }

    [TestMethod]
    [DataRow("TheThroneOfGames.Domain")]
    [DataRow("TheThroneOfGames.Application")]
    public void CamadasInternas_NaoDeclaramPacotes(string projeto)
    {
        var csproj = File.ReadAllText(Path.Combine(RaizDoRepositorio(), projeto, projeto + ".csproj"));

        Assert.IsFalse(csproj.Contains("PackageReference"), $"{projeto} declara um pacote NuGet.");
    }

    [TestMethod]
    public void Agregados_NaoTemSetterPublicoNemColecaoQuePossaSerAlterada()
    {
        var entidades = Dominio.GetTypes()
            .Where(tipo => !tipo.IsAbstract &&
                           (tipo.IsSubclassOf(typeof(AggregateRoot)) || tipo == typeof(ItemDaBiblioteca)))
            .ToList();
        Assert.IsTrue(entidades.Count >= 5, "esperados Usuario, Jogo, Promocao, Biblioteca e ItemDaBiblioteca");

        var violacoes = entidades
            .SelectMany(tipo => tipo.GetProperties(), (tipo, propriedade) => (tipo, propriedade))
            .Where(p => p.propriedade.SetMethod is { IsPublic: true }
                        || (p.propriedade.PropertyType != typeof(string)
                            && typeof(IList).IsAssignableFrom(p.propriedade.PropertyType)))
            .Select(p => $"{p.tipo.Name}.{p.propriedade.Name}")
            .ToList();

        Assert.AreEqual(0, violacoes.Count, "Expõem estado alterável: " + string.Join(", ", violacoes));
    }

    private static IEnumerable<string> Referencias(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!);

    private static bool DaPlataforma(string nome) =>
        nome.StartsWith("System", StringComparison.Ordinal) || nome is "netstandard" or "mscorlib";

    private static string RaizDoRepositorio()
    {
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);
        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "TheThroneOfGames.sln")))
            pasta = pasta.Parent;
        return pasta?.FullName ?? throw new InvalidOperationException("Raiz do repositório não encontrada.");
    }
}
