using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Nordly.Web;
using Nordly.Web.Pages.Products;

namespace Nordly.Tests;

public class ProductDetailsPageTests
{
    private static readonly Guid ProductId = StorefrontCatalog.Products[0].Id;

    [Test]
    public void Buy_Now_Adds_The_Product_And_Continues_To_Checkout_As_Post()
    {
        var session = new FakeSession();

        var result = CreateModel(session).OnPostBuyNow(ProductId, 2) as RedirectToPageResult;

        Assert.That(Cart.Load(session).QuantityOf(ProductId), Is.EqualTo(2));
        Assert.That(result?.PageName, Is.EqualTo("/Cart"));
        Assert.That(result?.PageHandler, Is.EqualTo("Checkout"));
        Assert.That(result?.PreserveMethod, Is.True);
    }

    [Test]
    public void Buy_Now_Does_Not_Double_A_Product_That_Is_Already_In_The_Cart()
    {
        var session = new FakeSession();
        var cart = Cart.Empty();
        cart.Add(ProductId, 2);
        cart.Save(session);

        CreateModel(session).OnPostBuyNow(ProductId, 1);

        Assert.That(Cart.Load(session).QuantityOf(ProductId), Is.EqualTo(2));
    }

    [Test]
    public void Buy_Now_Rejects_An_Unknown_Product()
    {
        var session = new FakeSession();

        var result = CreateModel(session).OnPostBuyNow(Guid.NewGuid(), 1);

        Assert.That(result, Is.TypeOf<NotFoundResult>());
        Assert.That(Cart.Load(session).Items, Is.Empty);
    }

    private static DetailsModel CreateModel(ISession session) => new()
    {
        PageContext = new PageContext { HttpContext = new DefaultHttpContext { Session = session } }
    };

    private sealed class FakeSession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();

        public bool IsAvailable => true;
        public string Id => "test";
        public IEnumerable<string> Keys => _store.Keys;

        public void Clear() => _store.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _store.Remove(key);
        public void Set(string key, byte[] value) => _store[key] = value;
        public bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out byte[]? value) => _store.TryGetValue(key, out value);
    }
}
