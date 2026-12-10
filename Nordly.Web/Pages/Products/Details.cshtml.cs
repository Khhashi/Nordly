using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Nordly.Web.Pages.Products;

public class DetailsModel : PageModel
{
    public StoreProduct? Product { get; private set; }
    public IReadOnlyList<StoreProduct> RelatedProducts => Product is null
        ? Array.Empty<StoreProduct>()
        : StorefrontCatalog.RelatedProductsFor(Product.Id);

    public IActionResult OnGet(Guid id)
    {
        Product = StorefrontCatalog.Products.FirstOrDefault(product => product.Id == id);
        if (Product == null)
            Response.StatusCode = StatusCodes.Status404NotFound;
        return Page();
    }

    public IActionResult OnPostAddToCart(Guid id, int quantity)
    {
        Product = StorefrontCatalog.Products.FirstOrDefault(product => product.Id == id);
        if (Product == null)
            return NotFound();

        var cart = Cart.Load(HttpContext.Session);
        cart.Add(id, Math.Max(quantity, 1));
        cart.Save(HttpContext.Session);

        if (string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
            return new JsonResult(new { success = true, quantity = cart.QuantityOf(id), cartCount = cart.Count, summary = CartSummary.From(cart) });

        TempData["Success"] = $"{Product.Name} er lagt i handlekurven";
        return RedirectToPage(new { id });
    }

    // Legger varen i kurven og sender kunden rett til betaling.
    public IActionResult OnPostBuyNow(Guid id, int quantity)
    {
        if (!StorefrontCatalog.Products.Any(product => product.Id == id))
            return NotFound();

        var cart = Cart.Load(HttpContext.Session);
        // Ligger varen i kurven fra før, økes antallet bare hvis kunden ba om flere enn det.
        cart.Add(id, Math.Max(quantity, 1) - cart.QuantityOf(id));
        cart.Save(HttpContext.Session);

        // 307 beholder POST, så betalingen starter i samme trykk.
        return RedirectToPagePreserveMethod("/Cart", "Checkout");
    }
}
