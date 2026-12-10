using Nordly.Domain.Services;

namespace Nordly.Web;

/// <summary>
/// Teksten i kurvlinjen nederst på siden. Brukes både når siden lages og når kurven endres uten ny sidelasting.
/// </summary>
public sealed record CartSummary(int Count, string Items, string Total, string TotalNote, string Shipping, int FreeShippingPercent)
{
    public static CartSummary From(Cart cart)
    {
        var lines = cart.Items
            .Select(item => (item.Quantity, Product: StorefrontCatalog.Products.FirstOrDefault(product => product.Id == item.ProductId)))
            .Where(line => line.Product is not null)
            .ToArray();
        var count = lines.Sum(line => line.Quantity);
        var subtotal = lines.Sum(line => line.Product!.Price * line.Quantity);
        // Totalen er den samme som kunden møter hos Stripe, med frakt.
        var total = count == 0 ? 0m : subtotal + ShippingPolicy.CalculateShippingCost(subtotal);
        var untilFreeShipping = ShippingPolicy.CalculateAmountUntilFreeShipping(subtotal);

        return new CartSummary(
            count,
            count == 1 ? "1 vare" : $"{count} varer",
            $"{total:N0} kr",
            untilFreeShipping == 0m ? "" : "med frakt",
            untilFreeShipping == 0m ? "Du får gratis levering" : $"{untilFreeShipping:N0} kr til gratis levering",
            ShippingPolicy.CalculateFreeShippingProgressPercent(subtotal));
    }
}
