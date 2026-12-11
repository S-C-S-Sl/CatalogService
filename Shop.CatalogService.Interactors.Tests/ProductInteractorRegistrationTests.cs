using Shop.CatalogService.Interactors.Interfaces;
using Shop.CatalogService.Resources;
using Mappify;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Shop.CatalogService.Interactors.Tests;

public sealed class ProductInteractorRegistrationTests
{
    [Fact]
    public void AddProductInteractors_AssemblyContainsInteractorInterfaces_FindsThem()
    {
        var actualInterfaces = FindInteractorInterfaces();

        Assert.NotEmpty(actualInterfaces);
    }

    [Fact]
    public void AddProductInteractors_EveryInteractorInterface_CanBeResolved()
    {
        var interactorInterfaces = FindInteractorInterfaces();
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IProductRepository>());
        services.AddSingleton(Substitute.For<IProductEventPublisher>());
        services.AddSingleton(Substitute.For<IMappify>());
        services.AddProductInteractors();
        using var serviceProvider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var actualUnresolvedInterfaces = interactorInterfaces
            .Where(interactorInterface => serviceProvider.GetService(interactorInterface) is null)
            .Select(interactorInterface => interactorInterface.Name)
            .ToList();

        Assert.Empty(actualUnresolvedInterfaces);
    }

    private static List<Type> FindInteractorInterfaces()
    {
        return typeof(IProductQueryInteractor).Assembly
            .GetExportedTypes()
            .Where(type => type.IsInterface && type.Name.EndsWith("Interactor", StringComparison.Ordinal))
            .ToList();
    }
}
