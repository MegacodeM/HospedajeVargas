using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Hv.IntegrationTests;

public sealed class PaymentLockPermissionTests
{
    [Fact]
    public async Task Runtime_can_lock_an_approved_payment_but_cannot_rewrite_it()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "HospedajeVargas.sln")))
            root = root.Parent;
        Assert.NotNull(root?.Parent);
        var init = new FileInfo(Path.Combine(root!.Parent!.FullName, "database/postgresql/init/01-roles-schemas.sql"));
        var migratorPassword = Guid.NewGuid().ToString("N");
        var runtimePassword = Guid.NewGuid().ToString("N");
        await using var postgres = new PostgreSqlBuilder()
            .WithImage("postgres:18.1").WithDatabase("postgres")
            .WithPassword(Guid.NewGuid().ToString("N"))
            .WithEnvironment("HV_MIGRATOR_PASSWORD", migratorPassword)
            .WithEnvironment("HV_RUNTIME_PASSWORD", runtimePassword)
            .WithResourceMapping(init, "/docker-entrypoint-initdb.d/")
            .WithCreateParameterModifier(config =>
            {
                foreach (var bindings in config.HostConfig.PortBindings.Values)
                    foreach (var binding in bindings) binding.HostIP = "127.0.0.1";
            }).Build();
        await postgres.StartAsync();
        string Connection(string role, string password) =>
            new NpgsqlConnectionStringBuilder(postgres.GetConnectionString()) { Username = role, Password = password }.ConnectionString;
        var migrator = Connection("hv_migrator", migratorPassword);
        await IdentityMigrationTests.MigrateWithHostAsync(migrator);
        await InitialAdministratorTests.RunBootstrap(migrator, Guid.NewGuid().ToString("N") + "Aa9!");
        await using var setup = new NpgsqlConnection(migrator);
        await setup.OpenAsync();
        var type = Guid.NewGuid();
        var room = Guid.NewGuid();
        var reservation = Guid.NewGuid();
        var payment = Guid.NewGuid();
        await using var seed = new NpgsqlCommand($"""
            INSERT INTO rooms.room_types(id,name,normalized_name,description,capacity,active,version) VALUES('{type}','Doble','DOBLE','Sintética',2,true,1);
            INSERT INTO rooms.rooms(id,number,normalized_number,type_id,capacity,active,published,occupancy,cleaning,version) VALUES('{room}','A','A','{type}',2,true,false,'LIBRE','LIMPIA',1);
            INSERT INTO website.policies VALUES('lock-test',TIME '14:00',TIME '12:00',15,'BEFORE_CHECK_IN_TIME',true,clock_timestamp());
            INSERT INTO website.policy_texts(policy_version,revision,display_text,operational_text) VALUES('lock-test',1,'Sintético','Sintético');
            INSERT INTO reservations.reservations(id,code,room_id,owner_id,registered_by,channel,status,period,guests,total,currency,policy_version,policy_text_revision,created_at,expires_at,version)
              SELECT '{reservation}','LOCK-TEST','{room}',NULL,id,'PRESENCIAL','PENDIENTE',daterange(CURRENT_DATE+4,CURRENT_DATE+5,'[)'),1,123.45,'PEN','lock-test',1,statement_timestamp(),statement_timestamp()+interval '15 minutes',1
              FROM identity.users WHERE normalized_email='ADMIN@EXAMPLE.TEST';
            INSERT INTO billing.payment_attempts(id,reservation_id,amount,currency,status,scenario,recorded_at,recorded_by)
              SELECT '{payment}','{reservation}',123.45,'PEN','APROBADO','STANDARD_DEMO',clock_timestamp(),registered_by FROM reservations.reservations WHERE id='{reservation}';
            """, setup);
        await seed.ExecuteNonQueryAsync();
        await using var history = new NpgsqlCommand("""
            SELECT count(*) FROM billing.__payment_migrations WHERE "MigrationId"='20261213000100_PaymentLockPermission'
            """, setup);
        Assert.Equal(1L, await history.ExecuteScalarAsync());

        await using var runtime = new NpgsqlConnection(Connection("hv_runtime", runtimePassword));
        await runtime.OpenAsync();
        async Task<object?> Scalar(string sql)
        {
            await using var command = new NpgsqlCommand(sql, runtime);
            command.Parameters.AddWithValue("payment", payment);
            return await command.ExecuteScalarAsync();
        }
        Assert.Equal("hv_runtime", await Scalar("SELECT current_user"));
        Assert.Equal(true, await Scalar("""
            SELECT has_column_privilege(current_user,'billing.payment_attempts','id','UPDATE')
               AND NOT has_table_privilege(current_user,'billing.payment_attempts','UPDATE')
               AND NOT has_column_privilege(current_user,'billing.payment_attempts','amount','UPDATE')
               AND NOT has_table_privilege(current_user,'billing.payment_attempts','DELETE')
            """));
        Assert.Equal(payment, await Scalar("SELECT id FROM billing.payment_attempts WHERE id=@payment FOR UPDATE"));
        var denied = await Assert.ThrowsAsync<PostgresException>(() => Scalar("UPDATE billing.payment_attempts SET amount=1 WHERE id=@payment"));
        Assert.Equal("42501", denied.SqlState);
        var immutable = await Assert.ThrowsAsync<PostgresException>(() => Scalar("UPDATE billing.payment_attempts SET id=gen_random_uuid() WHERE id=@payment"));
        Assert.Equal("P0001", immutable.SqlState);
        Assert.Equal("payment history is immutable", immutable.MessageText);
        Assert.Equal(123.45m, await Scalar("SELECT amount FROM billing.payment_attempts WHERE id=@payment AND status='APROBADO'"));
    }
}
