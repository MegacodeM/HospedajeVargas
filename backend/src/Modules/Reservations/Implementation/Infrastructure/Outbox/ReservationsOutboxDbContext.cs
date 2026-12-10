using Microsoft.EntityFrameworkCore;
using Hv.BuildingBlocks.Events;
namespace Hv.Reservations.Infrastructure.Outbox;
public sealed class ReservationsOutboxDbContext(DbContextOptions<ReservationsOutboxDbContext> options) : DbContext(options), IOutboxMigrationContext;
