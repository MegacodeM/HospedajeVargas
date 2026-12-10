using Microsoft.EntityFrameworkCore;
using Hv.BuildingBlocks.Events;
namespace Hv.Rooms.Infrastructure.Outbox;
public sealed class RoomsOutboxDbContext(DbContextOptions<RoomsOutboxDbContext> options) : DbContext(options), IOutboxMigrationContext;
