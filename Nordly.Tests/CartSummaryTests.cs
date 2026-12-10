using Nordly.Web;

namespace Nordly.Tests;

public class CartSummaryTests
{
    [Test]
    public void Empty_Cart_Has_No_Items_And_No_Shipping_Cost()
    {
        var summary = CartSummary.From(Cart.Empty());

        Assert.That(summary.Count, Is.Zero);
        Assert.That(summary.Total, Is.EqualTo("0 kr"));
    }

    [Test]
    public void Total_Includes_Shipping_Below_The_Free_Shipping_Limit()
    {
        var cart = Cart.Empty();
        cart.Add(ProductId("Alba keramikk kopp"));

        var summary = CartSummary.From(cart);

        Assert.That(summary.Items, Is.EqualTo("1 vare"));
        Assert.That(summary.Total, Is.EqualTo("328 kr"));
        Assert.That(summary.Shipping, Is.EqualTo("551 kr til gratis levering"));
        Assert.That(summary.FreeShippingPercent, Is.EqualTo(31));
    }

    [Test]
    public void Shipping_Is_Free_From_The_Limit()
    {
        var cart = Cart.Empty();
        cart.Add(ProductId("Alba keramikk kopp"));
        cart.Add(ProductId("Forma ullteppe"));

        var summary = CartSummary.From(cart);

        Assert.That(summary.Items, Is.EqualTo("2 varer"));
        Assert.That(summary.Total, Is.EqualTo("948 kr"));
        Assert.That(summary.Shipping, Is.EqualTo("Du får gratis levering"));
        Assert.That(summary.FreeShippingPercent, Is.EqualTo(100));
    }

    private static Guid ProductId(string name) =>
        StorefrontCatalog.Products.Single(product => product.Name == name).Id;
}
