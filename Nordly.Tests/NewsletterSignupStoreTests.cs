using Microsoft.EntityFrameworkCore;
using Nordly.Domain.Entities;
using Nordly.Infrastructure.Data;
using Nordly.Web.Services;

namespace Nordly.Tests;

public class NewsletterSignupStoreTests
{
    [TestCase(true)]
    [TestCase(false)]
    public async Task Saves_Prepared_New_Or_Inactive_Subscription(bool isNew)
    {
        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var oldVersion = Guid.NewGuid();
        var subscriber = new NewsletterSubscriber { Email = "customer@example.com" };
        if (!isNew)
        {
            subscriber.UnsubscribeVersion = oldVersion;
            await using var seed = new OrderDbContext(options);
            seed.NewsletterSubscribers.Add(subscriber);
            await seed.SaveChangesAsync();
        }

        var previousVersion = subscriber.UnsubscribeVersion;
        Assert.That(NewsletterSubscriptionState.TryActivate(subscriber), Is.True);
        var prepared = new PreparedNewsletterSignup(
            NewsletterSignupStatus.Ready, subscriber, previousVersion, isNew, "https://example.com");
        await using var db = new OrderDbContext(options);

        await new NewsletterSignupStore(db).SaveAsync(prepared);

        await using var check = new OrderDbContext(options);
        var saved = await check.NewsletterSubscribers.SingleAsync();
        Assert.That(saved.Id, Is.EqualTo(subscriber.Id));
        Assert.That(saved.IsSubscribed, Is.True);
        Assert.That(saved.ConsentText, Is.EqualTo(NewsletterSignupInput.ConsentText));
        Assert.That(saved.UnsubscribeVersion, Is.EqualTo(subscriber.UnsubscribeVersion));
        Assert.That(saved.UnsubscribeVersion, Is.Not.EqualTo(previousVersion));
    }

    [Test]
    public async Task Stale_Preparation_Cannot_Overwrite_Concurrent_Activation()
    {
        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var oldVersion = Guid.NewGuid();
        await using var seed = new OrderDbContext(options);
        seed.NewsletterSubscribers.Add(new NewsletterSubscriber
        {
            Email = "customer@example.com", UnsubscribeVersion = oldVersion
        });
        await seed.SaveChangesAsync();

        await using var staleDb = new OrderDbContext(options);
        var stale = await staleDb.NewsletterSubscribers.AsNoTracking().SingleAsync();
        Assert.That(NewsletterSubscriptionState.TryActivate(stale), Is.True);
        var prepared = new PreparedNewsletterSignup(
            NewsletterSignupStatus.Ready, stale, oldVersion, false, "https://example.com");

        await using var otherDb = new OrderDbContext(options);
        var concurrent = await otherDb.NewsletterSubscribers.SingleAsync();
        Assert.That(NewsletterSubscriptionState.TryActivate(concurrent), Is.True);
        var winningVersion = concurrent.UnsubscribeVersion;
        await otherDb.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(async () =>
            await new NewsletterSignupStore(staleDb).SaveAsync(prepared));
        await using var check = new OrderDbContext(options);
        var saved = await check.NewsletterSubscribers.SingleAsync();
        Assert.That(saved.IsSubscribed, Is.True);
        Assert.That(saved.UnsubscribeVersion, Is.EqualTo(winningVersion));
    }

    [Test]
    public async Task Rejects_Unprepared_Signup()
    {
        await using var db = new OrderDbContext(new DbContextOptionsBuilder<OrderDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var store = new NewsletterSignupStore(db);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await store.SaveAsync(new PreparedNewsletterSignup(NewsletterSignupStatus.ConsentRequired)));
        Assert.That(await db.NewsletterSubscribers.CountAsync(), Is.Zero);
    }
}
