using Microsoft.EntityFrameworkCore;
using Hv.BuildingBlocks.Events;
namespace Hv.Website.Infrastructure.Outbox;
public sealed class WebsiteOutboxDbContext(DbContextOptions<WebsiteOutboxDbContext> options) : DbContext(options), IOutboxMigrationContext;
