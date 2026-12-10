using Microsoft.EntityFrameworkCore;
using Hv.BuildingBlocks.Events;
namespace Hv.Billing.Infrastructure.Outbox;
public sealed class BillingOutboxDbContext(DbContextOptions<BillingOutboxDbContext> options) : DbContext(options), IOutboxMigrationContext;
