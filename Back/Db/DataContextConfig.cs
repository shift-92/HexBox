namespace Back.Db;

using AgreementModel = Common.Models.Agreement.Agreement;
using IpAddressModel = Common.Models.Ip.Ip;

public static class DataContextConfig
{
    internal const string CatalogEditable = "HexBox:CatalogEditable";
    internal const string CatalogCreateOnly = "HexBox:CatalogCreateOnly";
    internal const string CatalogReplaceParents = "HexBox:CatalogReplaceParents";
    internal const string CatalogOwnerTeam = "HexBox:CatalogOwnerTeam";
    internal const string CatalogReservation = "HexBox:CatalogReservation";
    internal const string CatalogCreate = "HexBox:CatalogCreate";
    internal const string CatalogBulkEdit = "HexBox:CatalogBulkEdit";
    internal const string CatalogDeleteParents = "HexBox:CatalogDeleteParents";
    // В истории используется первая заполненная ссылка из настроенного списка.
    internal const string CatalogHistoryParents = "HexBox:CatalogHistoryParents";

    internal static readonly string[] IpOwners = [nameof(IpAddressModel.VmId), nameof(IpAddressModel.ClusterId), nameof(IpAddressModel.ServerId),
        nameof(IpAddressModel.BackupId), nameof(IpAddressModel.ShdId), nameof(IpAddressModel.SanId), nameof(IpAddressModel.OtherId)];

    public static void OnModelCreating(ModelBuilder modelBuilder, IConfiguration configuration)
    {
        System(modelBuilder, configuration);
        History(modelBuilder);
        Service(modelBuilder);
        User(modelBuilder);
        Role(modelBuilder);
        ItSystem(modelBuilder);
        Team(modelBuilder);
        Hardware(modelBuilder);
        Shd(modelBuilder);
        Vm(modelBuilder);
        Backup(modelBuilder);
        Agreement(modelBuilder);
        Handbook(modelBuilder);
        Ticket(modelBuilder);
        Ip(modelBuilder);
        Rule(modelBuilder);
        Group(modelBuilder);
    }

    private static void System(ModelBuilder modelBuilder, IConfiguration configuration)
    {
        var schema = "system";
        modelBuilder.Entity<CatalogCommand>(entity =>
        {
            entity.ToTable("catalog_commands", schema);
            entity.HasKey(x => x.ActionId);
            entity.Property(x => x.ActionId).HasColumnName("action_id").ValueGeneratedNever();
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.RowId).HasColumnName("row_id");
            entity.Property(x => x.ObjectType).HasColumnName("object_type").HasMaxLength(50);
            entity.Property(x => x.RequestHash).HasColumnName("request_hash").HasMaxLength(32);
            entity.Property(x => x.Operation).HasColumnName("operation");
        });
        modelBuilder.Entity<ApiLog>(entity =>
        {
            var name = "api_log";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.TraceId, $"{name}_trace_id").IsUnique();
            entity.HasIndex(e => e.DateTimeUtc, $"{name}_datetime_utc");
            entity.HasIndex(e => e.Method, $"{name}_method");
            entity.HasIndex(e => e.IpService, $"{name}_ip_service");
            entity.HasIndex(e => e.Service, $"{name}_service");
            entity.HasIndex(e => e.Ip, $"{name}_ip");
            entity.HasIndex(e => e.User, $"{name}_user");
            entity.HasIndex(e => e.Status, $"{name}_status");
            entity.HasIndex(e => e.Path, $"{name}_path");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.TraceId).HasMaxLength(22).HasColumnName("trace_id").HasColumnOrder(order++);
            entity.Property(e => e.DateTimeUtc).HasColumnType("datetime").HasColumnName("datetime_utc").HasColumnOrder(order++);
            entity.Property(e => e.Method).HasMaxLength(10).HasColumnName("method").HasColumnOrder(order++);
            entity.Property(e => e.Path).HasMaxLength(100).HasColumnName("path").HasColumnOrder(order++);
            entity.Property(e => e.IpService).HasMaxLength(50).HasColumnName("ip_service").HasColumnOrder(order++);
            entity.Property(e => e.Service).HasMaxLength(50).HasColumnName("service").HasColumnOrder(order++);
            entity.Property(e => e.Ip).HasMaxLength(50).HasColumnName("ip").HasColumnOrder(order++);
            entity.Property(e => e.User).HasMaxLength(50).HasColumnName("user").HasColumnOrder(order++);
            entity.Property(e => e.Status).HasColumnName("status").HasColumnOrder(order++);
            entity.Property(e => e.Duration).HasPrecision(18, 2).HasColumnName("duration").HasColumnOrder(order++);
            entity.Property(e => e.Query).HasColumnName("query").HasColumnOrder(order++);
            entity.Property(e => e.Request).HasColumnName("request").HasColumnOrder(order++);
            entity.Property(e => e.Response).HasColumnName("response").HasColumnOrder(order++);
            entity.Property(e => e.Exception).HasColumnName("exception").HasColumnOrder(order++);
        });
        modelBuilder.Entity<DefaultSetting>(entity =>
        {
            entity.ToTable("defaults", schema);
            entity.HasKey(e => e.Key);
            var dn = configuration.GetValue<string>("ActiveDirectory:Dn");

            entity.HasData(new DefaultSetting { Key = "GROUP_DN", Value = dn == null ? "[]" : $"[\"{dn}\"]" },
                new DefaultSetting { Key = "GROUP_DN_EXCEPTIONS", Value = "[]" },
                new DefaultSetting { Key = "GROUP_WHEN_CHANGED", Value = "2000-01-01" },
                new DefaultSetting { Key = "USER_DN", Value = dn == null ? "[]" : $"[\"{dn}\"]" },
                new DefaultSetting { Key = "USER_DN_EXCEPTIONS", Value = "[]" },
                new DefaultSetting { Key = "USER_WHEN_CHANGED", Value = "2000-01-01" },
                new DefaultSetting { Key = "NETBOX_VRF_UPDATED", Value = "2000-01-01" },
                new DefaultSetting { Key = "NETBOX_SUBNET_UPDATED", Value = "2000-01-01" },
                new DefaultSetting { Key = "LOG_STORAGE", Value = "30" });

            entity.Property(e => e.Key).HasMaxLength(50).HasColumnName("key");
            entity.Property(e => e.Value).HasColumnName("value");
        });
        modelBuilder.Entity<WorkerState>(entity =>
        {
            entity.ToTable("worker_state", schema);
            entity.HasKey(e => e.Name);

            entity.Property(e => e.Name).HasMaxLength(32).HasColumnName("name");
            entity.Property(e => e.DateTimeUtc).HasColumnType("datetime").HasColumnName("datetime_utc");
            entity.Property(e => e.State).HasColumnName("state");
            entity.Property(e => e.DisplayName).HasMaxLength(50).HasColumnName("display_name");
            entity.Property(e => e.Description).HasMaxLength(250).HasColumnName("description");
            entity.Property(e => e.Setting).HasMaxLength(250).HasColumnName("setting");
        });
        modelBuilder.Entity<FeedBack>(entity =>
        {
            var name = "feedbacks";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.DateTimeUtc, $"{name}_datetime_utc");
            entity.HasIndex(e => e.UserId, $"{name}_user_id");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.DateTimeUtc).HasColumnType("datetime").HasColumnName("datetime_utc").ValueGeneratedOnAdd().HasDefaultValueSql("GETUTCDATE()").HasColumnOrder(order++);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++);
            entity.Property(e => e.Url).HasColumnName("url").HasColumnOrder(order++);
            entity.Property(e => e.Message).HasColumnName("message").HasColumnOrder(order++);

            entity.HasOne(d => d.User).WithMany(p => p.FeedBacks).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_feedbacks_users");
        });
        modelBuilder.Entity<FieldSetting>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "field_settings";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Type, $"{name}_type");
            entity.HasIndex(e => e.Field, $"{name}_field");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Type).HasColumnName("type").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Field).HasColumnName("field").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Title).HasColumnName("title").HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Order).HasColumnName("order").HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Width).HasColumnName("width").HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Visible).HasColumnName("visible").HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
    }

    private static void History(ModelBuilder modelBuilder)
    {
        var schema = "history";
        modelBuilder.Entity<History>(entity =>
        {
            var name = "histories";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.Type, e.Key }, $"{name}_type_key");
            entity.HasIndex(e => e.DateTimeUtc, $"{name}_datetime_utc");

            entity.Property(e => e.Id).HasDefaultValueSql("NEWID()").HasColumnName("id").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.DateTimeUtc).HasColumnType("datetime").HasColumnName("datetime_utc").HasColumnOrder(order++);
            entity.Property(e => e.ServiceId).HasColumnName("service_id").HasColumnOrder(order++);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++);
            entity.Property(e => e.MainType).HasColumnName("main_type").HasColumnOrder(order++);
            entity.Property(e => e.MainKey).HasColumnName("main_key").HasColumnOrder(order++);
            entity.Property(e => e.Type).HasColumnName("type").HasColumnOrder(order++);
            entity.Property(e => e.Key).HasColumnName("key").HasColumnOrder(order++);
            entity.Property(e => e.Action).HasConversion<byte>().HasColumnName("action").HasColumnOrder(order++);

            entity.HasOne(d => d.Service).WithMany(p => p.Histories).HasForeignKey(d => d.ServiceId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_histories_services");
            entity.HasOne(d => d.User).WithMany(p => p.HistoryUsers).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_histories_users");
        });
        modelBuilder.Entity<HistoryValue>(entity =>
        {
            var name = "history_values";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Field, $"{name}_field");

            entity.Property(e => e.Id).HasDefaultValueSql("NEWID()").HasColumnName("id").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.HistoryId).HasColumnName("history_id").HasColumnOrder(order++);
            entity.Property(e => e.Field).HasColumnName("field").HasColumnOrder(order++);
            entity.Property(e => e.Value).HasColumnName("value").HasColumnOrder(order++);
            entity.Property(e => e.Comment).HasColumnName("comment").HasColumnOrder(order++);

            entity.HasOne(d => d.History).WithMany(p => p.Values).HasForeignKey(d => d.HistoryId).OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_history_values_histories");
        });
    }

    public static void Service(ModelBuilder modelBuilder)
    {
        var schema = "service";
        modelBuilder.Entity<Service>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "services";

            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();

            entity.HasData(new Service { Id = DefaultGuid.SYSTEM_SERVICE, Name = "test-keycloakdefaultcmdb_service-1" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Disabled).HasColumnName("disabled").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
    }

    public static void User(ModelBuilder modelBuilder)
    {
        var schema = "user";
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "users";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.WhenChanged, $"{name}_when_changed");
            entity.HasIndex(e => e.Login, $"{name}_login");
            entity.HasIndex(e => e.DistinguishedName, $"{name}_distinguished_name");
            entity.HasIndex(e => e.Disable, $"{name}_disable");
            entity.HasIndex(e => e.Deleted, $"{name}_deleted");

            entity.HasData(new User { Id = DefaultGuid.SYSTEM_USER, WhenChanged = new DateTime(2000, 1, 1), Login = "CMDB", Disable = false },
                new User { Id = DefaultGuid.ADMIN_USER, WhenChanged = new DateTime(2000, 1, 1), Login = "OBYKOV", Disable = false });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.WhenChanged).HasColumnType("datetime").HasColumnName("when_changed").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Login).HasConversion(x => x.ToUpperInvariant(), x => x).HasColumnName("login").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Mail).HasColumnName("mail").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.LastName).HasColumnName("last_name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.FirstName).HasColumnName("first_name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.MiddleName).HasColumnName("middle_name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Title).HasColumnName("title").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DepartmentName).HasColumnName("department_name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DepartmentFullName).HasColumnName("department_full_name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Manager).HasColumnName("manager").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Telephone).HasColumnName("telephone").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Mobile).HasColumnName("mobile").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Photo).HasColumnName("photo").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DistinguishedName).HasColumnName("distinguished_name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Disable).HasColumnName("disable").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Deleted).HasColumnName("deleted").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
        });
        modelBuilder.Entity<UserSetting>(entity =>
        {
            var name = "user_settings";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++);
            entity.Property(e => e.Type).HasMaxLength(50).HasColumnName("type").HasColumnOrder(order++);
            entity.Property(e => e.Value).HasColumnName("value").HasColumnOrder(order++);

            entity.HasOne(d => d.User).WithMany(p => p.Settings).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_user_settings_users");
        });
    }

    public static void Role(ModelBuilder modelBuilder)
    {
        var schema = "role";
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "roles";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new Role { Id = EnumRole.Administrator.ToGuid(), Name = "Администратор", Description = "Администратор" },
                new Role { Id = EnumRole.AllUser.ToGuid(), Name = "Все пользователи", Description = "Все пользователи" },
                new Role { Id = EnumRole.OwnerItSystem.ToGuid(), Name = "Владелец ИТ-системы", Description = "Владелец ИТ-системы" },
                new Role { Id = EnumRole.Architect.ToGuid(), Name = "Согласант - Архитектор", Description = "Согласант - Архитектор" },
                new Role { Id = EnumRole.InformationSecurity.ToGuid(), Name = "Согласант - Информационная безопасность", Description = "Согласант - Информационная безопасность" },
                new Role { Id = EnumRole.NetworkInfrastructure.ToGuid(), Name = "Согласант - Сетевая инфраструктура", Description = "Согласант - Сетевая инфраструктура" },
                new Role { Id = EnumRole.ServerInfrastructure.ToGuid(), Name = "Согласант - Серверная инфраструктура", Description = "Согласант - Серверная инфраструктура" },
                new Role { Id = EnumRole.ManagerItSystem.ToGuid(), Name = "Ответственный ИТ-системы", Description = "Ответственный ИТ-системы" },
                new Role { Id = EnumRole.DirectorySyncOperator.ToGuid(), Name = nameof(EnumRole.DirectorySyncOperator), Description = "Обновление пользователей и групп из Active Directory" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<RoleAccess>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(RoleAccess.RoleId) });
            entity.HasAnnotation(CatalogHistoryParents, new[] { nameof(RoleAccess.RoleId) });
            var name = "accesses";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.RoleId, e.Access }, $"{name}_role_id_access").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.RoleId).HasColumnName("role_id").HasColumnOrder(order++).HasAnnotation(CatalogCreateOnly, true);
            entity.Property(e => e.Access).HasColumnName("access").HasColumnOrder(order++).HasAnnotation(CatalogCreateOnly, true);
            entity.Property(e => e.Level).HasConversion<int>().HasColumnName("level").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true).HasAnnotation(CatalogReplaceParents, new[] { nameof(RoleAccess.RoleId) });
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Role).WithMany(p => p.Accesses).HasForeignKey(d => d.RoleId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_role_accesses_roles");
        });
        modelBuilder.Entity<RoleService>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(RoleService.RoleId), nameof(RoleService.ServiceId) });
            var name = "services";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.RoleId, e.ServiceId }, $"{name}_role_id_service_id").IsUnique();

            entity.HasData(new RoleService { Id = DefaultGuid.SYSTEM_SERVICE, RoleId = EnumRole.Administrator.ToGuid(), ServiceId = DefaultGuid.SYSTEM_SERVICE });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.RoleId).HasColumnName("role_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ServiceId).HasColumnName("service_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Role).WithMany(p => p.Services).HasForeignKey(d => d.RoleId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_services_roles");
            entity.HasOne(d => d.Service).WithMany(p => p.RoleServices).HasForeignKey(d => d.ServiceId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_services_services");
        });
        modelBuilder.Entity<RoleTeam>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(RoleTeam.RoleId), nameof(RoleTeam.TeamId) });
            var name = "teams";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.RoleId, e.TeamId }, $"{name}_role_id_team_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.RoleId).HasColumnName("role_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TeamId).HasColumnName("team_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Role).WithMany(p => p.Teams).HasForeignKey(d => d.RoleId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_teams_roles");
            entity.HasOne(d => d.Team).WithMany(p => p.RoleTeams).HasForeignKey(d => d.TeamId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_teams_teams");
        });
        modelBuilder.Entity<RoleUser>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(RoleUser.RoleId), nameof(RoleUser.UserId) });
            var name = "users";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.RoleId, e.UserId }, $"{name}_role_id_user_id").IsUnique();

            entity.HasData(new RoleUser { Id = DefaultGuid.SYSTEM_USER, RoleId = EnumRole.Administrator.ToGuid(), UserId = DefaultGuid.SYSTEM_USER },
                new RoleUser { Id = DefaultGuid.ADMIN_USER, RoleId = EnumRole.Administrator.ToGuid(), UserId = DefaultGuid.ADMIN_USER });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.RoleId).HasColumnName("role_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Role).WithMany(p => p.Users).HasForeignKey(d => d.RoleId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_users_roles");
            entity.HasOne(d => d.User).WithMany(p => p.RoleUsers).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_users_users");
        });
    }

    public static void ItSystem(ModelBuilder modelBuilder)
    {
        var schema = "it_system";
        modelBuilder.Entity<ItSystem>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "it_systems";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasIndex(e => e.Key, $"{name}_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Key).HasColumnName("key").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Deleted).HasColumnName("deleted").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Passport).HasColumnName("passport").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.SmokeTest).HasColumnName("smoke_test").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);

            entity.Property(e => e.License).HasColumnName("license").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RBP).HasColumnName("rbp").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TargetStatus).HasColumnName("target_status").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.LifeCycle).HasColumnName("life_cycle").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Team).HasColumnName("team").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DevelopmentDirection).HasColumnName("development_direction").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ResourcePool).HasColumnName("resource_pool").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TargetApplication).HasColumnName("target_application").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.CriticalityClass).HasColumnName("criticality_class").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TechnologicalWindows).HasColumnName("technological_windows").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.BOS).HasColumnName("bos").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.COD).HasColumnName("cod").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.MarlinUrl).HasColumnName("marlin_url").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Stack).HasColumnName("stack").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Certificate).HasColumnName("certificate").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.URL).HasColumnName("url").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.EndUsers).HasColumnName("end_users").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Monitoring).HasColumnName("monitoring").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TypeService).HasColumnName("type_service").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ShortName).HasColumnName("short_name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);

            entity.Property(e => e.Schema).HasColumnName("schema").HasColumnOrder(order++);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<ItSystemExploitationPerson>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(ItSystemExploitationPerson.ItSystemId), nameof(ItSystemExploitationPerson.UserId) });
            var name = "exploitation_persons";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.ItSystemId, e.UserId }, $"{name}_it_system_id_user_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.ItSystemId).HasColumnName("it_system_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.ItSystem).WithMany(p => p.ExploitationPersons).HasForeignKey(d => d.ItSystemId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_exploitation_persons_it_systems");
            entity.HasOne(d => d.User).WithMany(p => p.ItSystemExploitationPersons).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_exploitation_persons_users");
        });
        modelBuilder.Entity<ItSystemOwner>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(ItSystemOwner.ItSystemId), nameof(ItSystemOwner.UserId) });
            var name = "owners";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.ItSystemId, e.UserId }, $"{name}_it_system_id_user_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.ItSystemId).HasColumnName("it_system_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
            entity.HasOne(d => d.ItSystem).WithMany(p => p.Owners).HasForeignKey(d => d.ItSystemId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_owners_it_systems");
            entity.HasOne(d => d.User).WithMany(p => p.ItSystemOwners).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_owners_users");
        });
        modelBuilder.Entity<ItSystemArchitect>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(ItSystemArchitect.ItSystemId), nameof(ItSystemArchitect.UserId) });
            var name = "architects";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.ItSystemId, e.UserId }, $"{name}_it_system_id_user_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.ItSystemId).HasColumnName("it_system_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.ItSystem).WithMany(p => p.Architects).HasForeignKey(d => d.ItSystemId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_architects_it_systems");
            entity.HasOne(d => d.User).WithMany(p => p.ItSystemArchitects).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_architects_users");
        });
        modelBuilder.Entity<ItSystemAdministrator>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(ItSystemAdministrator.ItSystemId), nameof(ItSystemAdministrator.UserId) });
            var name = "administrators";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.ItSystemId, e.UserId }, $"{name}_it_system_id_user_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.ItSystemId).HasColumnName("it_system_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.ItSystem).WithMany(p => p.Administrators).HasForeignKey(d => d.ItSystemId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_administrators_it_systems");
            entity.HasOne(d => d.User).WithMany(p => p.ItSystemAdministrators).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_administrators_users");
        });
        modelBuilder.Entity<ItSystemDependency>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(ItSystemDependency.ParentId), nameof(ItSystemDependency.ChildId) });
            entity.HasAnnotation(CatalogHistoryParents, new[] { nameof(ItSystemDependency.ParentId) });
            var name = "dependencies";
            var order = 0;
            entity.ToTable(name, schema, table =>
            {
                table.UseSqlOutputClause(false);
                table.HasCheckConstraint("CK_dependencies_different_systems", "[parent_id] <> [child_id]");
                table.IsTemporal(t =>
                {
                    t.HasPeriodStart(e => e.PeriodStart);
                    t.HasPeriodEnd(e => e.PeriodEnd);
                    t.UseHistoryTable("history_" + name, schema);
                });
            });
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.ParentId, e.ChildId }, $"{name}_parent_id_child_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.ParentId).HasColumnName("parent_id").HasColumnOrder(order++).HasAnnotation(CatalogCreateOnly, true);
            entity.Property(e => e.ChildId).HasColumnName("child_id").HasColumnOrder(order++).HasAnnotation(CatalogCreateOnly, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Parent).WithMany(p => p.ServerDependencies).HasForeignKey(d => d.ParentId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_dependencies_parent");
            entity.HasOne(d => d.Child).WithMany(p => p.ParentDependencies).HasForeignKey(d => d.ChildId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_dependencies_child");
        });
        modelBuilder.Entity<ItSystemTeam>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(ItSystemTeam.ItSystemId), nameof(ItSystemTeam.TeamId) });
            var name = "teams";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.ItSystemId, e.TeamId }, $"{name}_it_system_id_team_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.ItSystemId).HasColumnName("it_system_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TeamId).HasColumnName("team_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.ItSystem).WithMany(p => p.Teams).HasForeignKey(d => d.ItSystemId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_teams_it_systems");
            entity.HasOne(d => d.Team).WithMany(p => p.ItSystems).HasForeignKey(d => d.TeamId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_teams_teams");
        });
    }

    public static void Team(ModelBuilder modelBuilder)
    {
        var schema = "team";
        modelBuilder.Entity<Team>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(Common.Models.Team.Team.GroupId) });
            var name = "teams";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.GroupId).HasColumnName("group_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<TeamUser>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(TeamUser.TeamId), nameof(TeamUser.UserId) });
            var name = "users";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.TeamId, e.UserId }, $"{name}_team_id_user_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.TeamId).HasColumnName("team_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Groups).HasColumnName("groups").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Team).WithMany(p => p.TeamUsers).HasForeignKey(d => d.TeamId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_users_teams");
            entity.HasOne(d => d.User).WithMany(p => p.TeamUsers).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_users_users");
        });
        modelBuilder.Entity<TeamOwner>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(TeamOwner.TeamId), nameof(TeamOwner.UserId) });
            entity.HasAnnotation(CatalogHistoryParents, new[] { nameof(TeamOwner.TeamId) });
            var name = "owners";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.TeamId, e.UserId }, $"{name}_team_id_user_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.TeamId).HasColumnName("team_id").HasColumnOrder(order++).HasAnnotation(CatalogCreateOnly, true);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++).HasAnnotation(CatalogCreateOnly, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Team).WithMany(p => p.Owners).HasForeignKey(d => d.TeamId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_team_owners_teams");
            entity.HasOne(d => d.User).WithMany(p => p.TeamOwners).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_team_owners_users");
        });
        modelBuilder.Entity<TeamGroup>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "groups";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.UpdatedUtc).HasColumnName("updated_utc").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
        });
        modelBuilder.Entity<TeamChildGroup>(entity =>
        {
            var name = "child_groups";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Key).HasColumnName("key").HasColumnOrder(order++);
            entity.Property(e => e.GroupId).HasColumnName("group_id").HasColumnOrder(order++);
            entity.Property(e => e.UpdatedUtc).HasColumnType("datetime").HasColumnName("updated_utc").HasColumnOrder(order++);

            entity.HasOne(d => d.Group).WithMany(p => p.ChildGroups).HasForeignKey(d => d.GroupId).OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_child_groups_groups");
        });
    }

    public static void Hardware(ModelBuilder modelBuilder)
    {
        var schema = "hardware";
        modelBuilder.Entity<HardwareMain>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(HardwareMain.ModelId), nameof(HardwareMain.TeamId) });
            entity.HasAnnotation(CatalogOwnerTeam, nameof(HardwareMain.TeamId));
            var name = "hardware";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasIndex(e => e.Rack, $"{name}_rack");
            entity.HasIndex(e => e.RackUnit, $"{name}_rack_unit");
            entity.HasIndex(e => e.RackDetail, $"{name}_rack_detail");
            entity.HasIndex(e => e.SerialNumber, $"{name}_serial_number");
            entity.HasIndex(e => e.InventoryNumber, $"{name}_inventory_number");
            entity.HasIndex(e => e.StartUsageDate, $"{name}_start_usage_date");
            entity.HasIndex(e => e.EndSupportDate, $"{name}_end_support_date");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UsageTypeId).HasColumnName("usage_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.SiteId).HasColumnName("site_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Rack).HasColumnName("rack").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RackUnit).HasColumnName("rack_unit").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RackDetail).HasColumnName("rack_detail").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ModelId).HasColumnName("model_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.SerialNumber).HasColumnName("serial_number").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.InventoryNumber).HasColumnName("inventory_number").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.StartUsageDate).HasColumnType("date").HasColumnName("start_usage_date").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PurchaseId).HasColumnName("purchase_agreement_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.SupportId).HasColumnName("support_agreement_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.SupportTypeId).HasColumnName("support_type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.EndSupportDate).HasColumnType("date").HasColumnName("end_support_date").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TeamId).HasColumnName("team_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.UsageType).WithMany(p => p.Hardwares).HasForeignKey(d => d.UsageTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_hardware_usage_types");
            entity.HasOne(d => d.Site).WithMany(p => p.Hardwares).HasForeignKey(d => d.SiteId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_hardware_sites");
            entity.HasOne(d => d.Model).WithMany(p => p.Hardwares).HasForeignKey(d => d.ModelId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_hardware_models");
            entity.HasOne(d => d.Purchase).WithMany(p => p.PurchaseHardwares).HasForeignKey(d => d.PurchaseId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_hardware_purchase_agreements");
            entity.HasOne(d => d.Support).WithMany(p => p.SupportHardwares).HasForeignKey(d => d.SupportId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_hardware_support_agreements");
            entity.HasOne(d => d.SupportType).WithMany(p => p.Hardwares).HasForeignKey(d => d.SupportTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_hardware_support_types");
            entity.HasOne(d => d.Team).WithMany(p => p.Hardwares).HasForeignKey(d => d.TeamId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_hardware_teams");
        });
        modelBuilder.Entity<HardwareModel>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(HardwareModel.TypeId), nameof(HardwareModel.VendorId) });
            var name = "models";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.VendorId).HasColumnName("vendor_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TypeId).HasColumnName("type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Vendor).WithMany(p => p.Models).HasForeignKey(d => d.VendorId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_models_vendors");
            entity.HasOne(d => d.Type).WithMany(p => p.Models).HasForeignKey(d => d.TypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_models_types");
        });
        modelBuilder.Entity<HardwareType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasData(new HardwareType { Id = EnumHardwareType.ServerRack.ToGuid(), Name = "rack", Description = "Стоечный сервер" },
                new HardwareType { Id = EnumHardwareType.ServerBlade.ToGuid(), Name = "blade", Description = "Blade сервер" },
                new HardwareType { Id = EnumHardwareType.Shd.ToGuid(), Name = "array", Description = "Система хранения данных" },
                new HardwareType { Id = EnumHardwareType.ServerBackup.ToGuid(), Name = "backup", Description = "Сервер с дисками для хранения данных" },
                new HardwareType { Id = EnumHardwareType.San.ToGuid(), Name = "san", Description = "Коммутатор Storage Area Network" },
                new HardwareType { Id = EnumHardwareType.Chassis.ToGuid(), Name = "chassis", Description = "Шасси для блейд серверов" },
                new HardwareType { Id = EnumHardwareType.Crypt.ToGuid(), Name = "crypt", Description = "Криптографическое оборудование" },
                new HardwareType { Id = EnumHardwareType.TapeLibrary.ToGuid(), Name = "tape_library", Description = "Ленточная библиотека" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<HardwareUsageType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "usage_types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new HardwareUsageType { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<HardwareVendor>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "vendors";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<HardwareSan>(entity =>
        {
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            entity.HasAnnotation(CatalogOwnerTeam, nameof(HardwareSan.Hardware) + "." + nameof(HardwareMain.TeamId));
            var name = "sans";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.PortCount).HasColumnName("total_ports").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Hardware).WithOne(p => p.San).HasForeignKey<HardwareSan>(d => d.Id).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_sans_hardware_id");
        });
        modelBuilder.Entity<HardwareServer>(entity =>
        {
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            entity.HasAnnotation(CatalogOwnerTeam, nameof(HardwareServer.Hardware) + "." + nameof(HardwareMain.TeamId));
            var name = "servers";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.CpuCores, $"{name}_cores");
            entity.HasIndex(e => e.RamMembers, $"{name}_ram");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.CpuCores).HasColumnName("cores").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RamMembers).HasColumnName("ram").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.SystemDisk).HasPrecision(11, 3).HasColumnName("system_disk").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DataDisk).HasPrecision(11, 3).HasColumnName("data_disk").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.OsId).HasColumnName("os_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ClusterId).HasColumnName("cluster_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.CpuTypeId).HasColumnName("cpu_type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RamTypeId).HasColumnName("ram_type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Hardware).WithOne(p => p.Server).HasForeignKey<HardwareServer>(d => d.Id).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_servers_hardware_id");
            entity.HasOne(d => d.Os).WithMany(p => p.Servers).HasForeignKey(d => d.OsId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_servers_os");
            entity.HasOne(d => d.Cluster).WithMany(p => p.Servers).HasForeignKey(d => d.ClusterId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_servers_virtualization_clusters");
            entity.HasOne(d => d.CpuType).WithMany(p => p.Servers).HasForeignKey(d => d.CpuTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_servers_cpu_types");
            entity.HasOne(d => d.RamType).WithMany(p => p.Servers).HasForeignKey(d => d.RamTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_servers_ram_types");
        });
        modelBuilder.Entity<HardwareShd>(entity =>
        {
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            entity.HasAnnotation(CatalogOwnerTeam, nameof(HardwareShd.Hardware) + "." + nameof(HardwareMain.TeamId));
            var name = "shds";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.ManagerLink, $"{name}_manager_link");
            entity.HasIndex(e => e.RaidCapacity, $"{name}_raid_capacity");
            entity.HasIndex(e => e.AllowCapacity, $"{name}_allow_capacity");
            entity.HasIndex(e => e.DiskCount, $"{name}_disk_count");
            entity.HasIndex(e => e.DiskSize, $"{name}_disk_size");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.ManagerLink).HasColumnName("manager_link").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RaidCapacity).HasColumnName("raid_capacity").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.AllowCapacity).HasColumnName("allow_capacity").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DiskTypeId).HasColumnName("disk_type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DiskCount).HasColumnName("disk_count").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RaidId).HasColumnName("raid_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DiskSize).HasPrecision(11, 3).HasColumnName("disk_size").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TierId).HasColumnName("tier_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Hardware).WithOne(p => p.Shd).HasForeignKey<HardwareShd>(d => d.Id).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_shds_hardware_id");
            entity.HasOne(d => d.DiskType).WithMany(p => p.Shds).HasForeignKey(d => d.DiskTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_shds_disk_types");
            entity.HasOne(d => d.RaidType).WithMany(p => p.Shds).HasForeignKey(d => d.RaidId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_shds_raid_types");
            entity.HasOne(d => d.Tier).WithMany(p => p.Shds).HasForeignKey(d => d.TierId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_shds_tiers");
        });
        modelBuilder.Entity<HardwareBackup>(entity =>
        {
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            entity.HasAnnotation(CatalogOwnerTeam, nameof(HardwareBackup.Hardware) + "." + nameof(HardwareMain.TeamId));
            var name = "backups";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.CpuCores, $"{name}_cores");
            entity.HasIndex(e => e.RamMembers, $"{name}_ram");
            entity.HasIndex(e => e.SystemDisk, $"{name}_system_disk");
            entity.HasIndex(e => e.DataDisk, $"{name}_data_disk");
            entity.HasIndex(e => e.DiskCount, $"{name}_disk_count");
            entity.HasIndex(e => e.DiskCapacity, $"{name}_disk_capacity");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.OsId).HasColumnName("os_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.CpuCores).HasColumnName("cores").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RamMembers).HasColumnName("ram").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.SystemDisk).HasPrecision(11, 3).HasColumnName("system_disk").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DataDisk).HasPrecision(11, 3).HasColumnName("data_disk").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.CpuTypeId).HasColumnName("cpu_type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RamTypeId).HasColumnName("ram_type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DiskCount).HasColumnName("disk_count").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DiskCapacity).HasColumnName("disk_capacity").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RaidId).HasColumnName("raid_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Hardware).WithOne(p => p.Backup).HasForeignKey<HardwareBackup>(d => d.Id).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_backups_hardware_id");
            entity.HasOne(d => d.Os).WithMany(p => p.Backups).HasForeignKey(d => d.OsId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_backups_os");
            entity.HasOne(d => d.CpuType).WithMany(p => p.Backups).HasForeignKey(d => d.CpuTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_backups_cpu_types");
            entity.HasOne(d => d.RamType).WithMany(p => p.Backups).HasForeignKey(d => d.RamTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_backups_ram_types");
            entity.HasOne(d => d.RaidType).WithMany(p => p.Backups).HasForeignKey(d => d.RaidId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_backups_raid_types");
        });
        modelBuilder.Entity<HardwareOther>(entity =>
        {
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            entity.HasAnnotation(CatalogOwnerTeam, nameof(HardwareOther.Hardware) + "." + nameof(HardwareMain.TeamId));
            var name = "others";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.CpuCores, $"{name}_cores");
            entity.HasIndex(e => e.RamMembers, $"{name}_ram");
            entity.HasIndex(e => e.Disk, $"{name}_disk");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.OsId).HasColumnName("os_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.CpuCores).HasColumnName("cores").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RamMembers).HasColumnName("ram").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Disk).HasPrecision(11, 3).HasColumnName("disk").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.CpuTypeId).HasColumnName("cpu_type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RamTypeId).HasColumnName("ram_type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Hardware).WithOne(p => p.Other).HasForeignKey<HardwareOther>(d => d.Id).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_others_hardware_id");
            entity.HasOne(d => d.Os).WithMany(p => p.Others).HasForeignKey(d => d.OsId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_others_os");
            entity.HasOne(d => d.CpuType).WithMany(p => p.Others).HasForeignKey(d => d.CpuTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_others_cpu_types");
            entity.HasOne(d => d.RamType).WithMany(p => p.Others).HasForeignKey(d => d.RamTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_others_ram_types");
        });
    }

    public static void Shd(ModelBuilder modelBuilder)
    {
        var schema = "shd";
        modelBuilder.Entity<ShdLun>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(ShdLun.ShdId) });
            var name = "luns";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasIndex(e => e.Capacity, $"{name}_capacity");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ShdId).HasColumnName("shd_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Capacity).HasColumnName("capacity").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.StorageDrs).HasColumnName("sdrs").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Policy).HasColumnName("policy").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Shd).WithMany(p => p.Luns).HasForeignKey(d => d.ShdId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_luns_shds");
        });
        modelBuilder.Entity<ShdDiskType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "disk_types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new ShdDiskType { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<ShdTier>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "tiers";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new ShdTier { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<ShdLunCluster>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(ShdLunCluster.ClusterId), nameof(ShdLunCluster.LunId) });
            var name = "lun_clusters";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.LunId, e.ClusterId }, $"{name}_lun_id_cluster_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.LunId).HasColumnName("lun_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ClusterId).HasColumnName("cluster_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Lun).WithMany(p => p.Clusters).HasForeignKey(d => d.LunId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_lun_clusters_luns");
            entity.HasOne(d => d.Cluster).WithMany(p => p.Luns).HasForeignKey(d => d.ClusterId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_lun_clusters_virtualization_clusters");
        });
    }

    public static void Vm(ModelBuilder modelBuilder)
    {
        var schema = "vm";
        modelBuilder.Entity<Vm>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(Common.Models.Vm.Vm.ItSystemId), nameof(Common.Models.Vm.Vm.ClusterId) });
            entity.HasAnnotation(CatalogHistoryParents, new[] { nameof(Common.Models.Vm.Vm.ItSystemId) });
            var name = "vms";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasIndex(e => e.On, $"{name}_on");
            entity.HasIndex(e => e.CpuCores, $"{name}_cpu");
            entity.HasIndex(e => e.RamMembers, $"{name}_ram");
            entity.HasIndex(e => e.CreateUtc, $"{name}_create_utc");
            entity.HasIndex(e => e.UpdateUtc, $"{name}_update_utc");
            entity.HasIndex(e => e.Reservation, $"{name}_reservation");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DnsName).HasColumnName("dns_name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.On).HasColumnName("on").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UsageId).HasColumnName("usage_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TypeId).HasColumnName("type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.VirtualizationClusterId).HasColumnName("virtualization_cluster_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ServerId).HasColumnName("server_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ItSystemId).HasColumnName("it_system_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.OsId).HasColumnName("os_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.CpuCores).HasColumnName("cpu").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RamMembers).HasColumnName("ram").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.CreateUtc).HasColumnType("datetime").HasColumnName("create_utc").ValueGeneratedOnAdd().HasDefaultValueSql("GETUTCDATE()").HasColumnOrder(order++);
            entity.Property(e => e.UpdateUtc).HasColumnType("datetime").HasColumnName("update_utc").HasConversion(x => DateTime.UtcNow, x => x).HasColumnOrder(order++);
            entity.Property(e => e.Reservation).HasColumnName("reservation").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.FunctionId).HasColumnName("function_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.BackupTypeId).HasColumnName("backup_type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ClusterId).HasColumnName("cluster_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Usage).WithMany(p => p.Vms).HasForeignKey(d => d.UsageId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_vms_usages");
            entity.HasOne(d => d.Type).WithMany(p => p.Vms).HasForeignKey(d => d.TypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_vms_types");
            entity.HasOne(d => d.VirtualizationCluster).WithMany(p => p.Vms).HasForeignKey(d => d.VirtualizationClusterId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_vms_virtualization_clusters");
            entity.HasOne(d => d.Server).WithOne(p => p.Vm).HasForeignKey<Vm>(d => d.ServerId).OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_vms_servers");
            entity.HasOne(d => d.Os).WithMany(p => p.Vms).HasForeignKey(d => d.OsId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_vms_os");
            entity.HasOne(d => d.Function).WithMany(p => p.Vms).HasForeignKey(d => d.FunctionId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_vms_functions");
            entity.HasOne(d => d.BackupType).WithMany(p => p.Vms).HasForeignKey(d => d.BackupTypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_vms_backup_types");
            entity.HasOne(d => d.ItSystem).WithMany(p => p.Vms).HasForeignKey(d => d.ItSystemId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_vms_it_systems");
            entity.HasOne(d => d.Cluster).WithMany(p => p.Vms).HasForeignKey(d => d.ClusterId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_vms_clusters");
        });
        modelBuilder.Entity<VmDisk>(entity =>
        {
            entity.HasAnnotation(CatalogHistoryParents, new[] { nameof(VmDisk.VmId) });
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(VmDisk.VmId) });
            entity.HasAnnotation(CatalogCreate, true);
            var name = "disks";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.VmId, e.LunId, e.Number }, $"{name}_vm_id_lun_id_number").IsUnique();
            entity.HasIndex(e => e.Number, $"{name}_number");
            entity.HasIndex(e => e.Capacity, $"{name}_capacity");
            entity.HasIndex(e => e.Mount, $"{name}_mount");
            entity.HasIndex(e => e.Limit, $"{name}_limit");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.VmId).HasColumnName("vm_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.LunId).HasColumnName("lun_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Number).HasColumnName("number").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Capacity).HasColumnName("capacity").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Mount).HasColumnName("mount").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Limit).HasColumnName("limit").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Vm).WithMany(p => p.Disks).HasForeignKey(d => d.VmId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_disks_vms");
            entity.HasOne(d => d.Lun).WithMany(p => p.Disks).HasForeignKey(d => d.LunId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_disks_luns");
        });
        modelBuilder.Entity<VmFunction>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "functions";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new VmFunction { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<VmType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasData(new VmType { Id = EnumVmType.Physical.ToGuid(), Name = "Physical", Description = "Физический" },
                new VmType { Id = EnumVmType.Virtual.ToGuid(), Name = "Virtual", Description = "Виртуальный" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<VmVirtualizationCluster>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "virtualization_clusters";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<VmOwner>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(VmOwner.VmId), nameof(VmOwner.UserId) });
            var name = "owners";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.VmId, e.UserId }, $"{name}_vm_id_user_id").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.VmId).HasColumnName("vm_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Vm).WithMany(p => p.Owners).HasForeignKey(d => d.VmId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_owners_vms");
            entity.HasOne(d => d.User).WithMany(p => p.VmOwners).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_owners_users");
        });
        modelBuilder.Entity<VmAlias>(entity =>
        {
            var parents = new[] { nameof(VmAlias.VmId), nameof(VmAlias.ClusterId) };
            entity.HasAnnotation(CatalogHistoryParents, parents);
            entity.HasAnnotation(CatalogDeleteParents, parents);
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogBulkEdit, true);
            var name = "aliases";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.VmId).HasColumnName("vm_id").HasColumnOrder(order++).IsConcurrencyToken().HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ClusterId).HasColumnName("cluster_id").HasColumnOrder(order++).IsConcurrencyToken().HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Vm).WithMany(p => p.Aliases).HasForeignKey(d => d.VmId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_aliases_vms");
            entity.HasOne(d => d.Cluster).WithMany(p => p.Aliases).HasForeignKey(d => d.ClusterId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_aliases_clusters");
        });
        modelBuilder.Entity<VmSoftware>(entity =>
        {
            entity.HasAnnotation(CatalogHistoryParents, new[] { nameof(VmSoftware.VmId) });
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(VmSoftware.VmId) });
            entity.HasAnnotation(CatalogCreate, true);
            var name = "software";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.VmId, e.Name }, $"{name}_vm_id_name").IsUnique();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.VmId).HasColumnName("vm_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Vm).WithMany(p => p.Softwares).HasForeignKey(d => d.VmId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_software_vms");
        });
        modelBuilder.Entity<VmAdmin>(entity =>
        {
            entity.HasAnnotation(CatalogHistoryParents, new[] { nameof(VmAdmin.VmId) });
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(VmAdmin.VmId) });
            entity.HasAnnotation(CatalogCreate, true);
            var name = "admins";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.VmId, e.UserId }, $"{name}_vm_id_user_id").IsUnique();
            entity.HasIndex(e => e.UserId, $"{name}_user_id");
            entity.HasIndex(e => e.Logins, $"{name}_logins");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.VmId).HasColumnName("vm_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Logins).HasColumnName("logins").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Vm).WithMany(p => p.Admins).HasForeignKey(d => d.VmId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_admins_vms");
            entity.HasOne(d => d.User).WithMany(p => p.VmAdmins).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_admins_users");
        });
        modelBuilder.Entity<Cluster>(entity =>
        {
            var parents = new[] { nameof(Cluster.ItSystemId) };
            entity.HasAnnotation(CatalogHistoryParents, parents);
            entity.HasAnnotation(CatalogDeleteParents, parents);
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogBulkEdit, true);
            var name = "clusters";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.MethodId).HasColumnName("method_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ItSystemId).HasColumnName("it_system_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Method).WithMany(p => p.Clusters).HasForeignKey(d => d.MethodId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_clusters_cluster_methods");
            entity.HasOne(d => d.ItSystem).WithMany(p => p.Clusters).HasForeignKey(d => d.ItSystemId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_clusters_it_systems");
        });
        modelBuilder.Entity<VmDnsName>(entity =>
        {
            entity.HasAnnotation(CatalogHistoryParents, new[] { nameof(VmDnsName.ClusterId) });
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(VmDnsName.ClusterId) });
            entity.HasAnnotation(CatalogCreate, true);
            var name = "dns_names";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ClusterId).HasColumnName("cluster_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Cluster).WithMany(p => p.DnsNames).HasForeignKey(d => d.ClusterId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_dns_names_clusters");
        });
    }

    public static void Backup(ModelBuilder modelBuilder)
    {
        var schema = "backup";
        modelBuilder.Entity<BackupType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
    }

    public static void Agreement(ModelBuilder modelBuilder)
    {
        var schema = "agreement";
        modelBuilder.Entity<Agreement>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(AgreementModel.TypeId), nameof(AgreementModel.TeamId), nameof(AgreementModel.ContragentId) });
            entity.HasAnnotation(CatalogOwnerTeam, nameof(AgreementModel.TeamId));
            var name = "agreements";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasIndex(e => e.Active, $"{name}_active");
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Active).HasColumnName("active").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TypeId).HasColumnName("type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TeamId).HasColumnName("team_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ContragentId).HasColumnName("contragent_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Type).WithMany(p => p.Agreements).HasForeignKey(d => d.TypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_agreements_types");
            entity.HasOne(d => d.Team).WithMany(p => p.Agreements).HasForeignKey(d => d.TeamId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_agreements_teams");
            entity.HasOne(d => d.Contragent).WithMany(p => p.Agreements).HasForeignKey(d => d.ContragentId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_agreements_contragents");
        });
        modelBuilder.Entity<Contragent>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "contragents";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<SupportType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "support_types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<AgreementType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasMaxLength(30).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasMaxLength(300).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
    }

    public static void Handbook(ModelBuilder modelBuilder)
    {
        var schema = "handbook";
        modelBuilder.Entity<Site>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(Site.TypeId) });
            var name = "sites";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new Site { Id = DefaultGuid.ND, Name = "Н/Д", TypeId = DefaultGuid.ND });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TypeId).HasColumnName("type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Address).HasColumnName("address").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Type).WithMany(p => p.Sites).HasForeignKey(d => d.TypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_sites_sites_types");
        });
        modelBuilder.Entity<SiteType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "site_types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new SiteType { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<CpuType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "cpu_types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasIndex(e => e.Frequency, $"{name}_frequency");
            entity.HasIndex(e => e.Cores, $"{name}_cores");

            entity.HasData(new CpuType { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Frequency).HasColumnName("frequency").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Cores).HasColumnName("cores").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<RamType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "ram_types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new RamType { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<RaidType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "raid_types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new RaidType { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<Os>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "os";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasIndex(e => e.Support, $"{name}_support");
            entity.HasIndex(e => e.Type, $"{name}_type");

            entity.HasData(new Os { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Support).HasColumnName("support").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Type).HasConversion<byte>().HasColumnName("type").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<Usage>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
        var name = "usages";
        var order = 0;
        entity.ToTable(name, schema, x => x.IsTemporal(t =>
        {
            t.HasPeriodStart(e => e.PeriodStart);
            t.HasPeriodEnd(e => e.PeriodEnd);
            t.UseHistoryTable("history_" + name, schema);
        }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new Usage { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<ClusterMethod>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "cluster_methods";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.HasData(new ClusterMethod { Id = DefaultGuid.ND, Name = "Н/Д" });

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Notes).HasColumnName("notes").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
    }

    public static void Ticket(ModelBuilder modelBuilder)
    {
        var schema = "ticket";
        modelBuilder.Entity<TicketType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();
            entity.HasIndex(e => e.Type, $"{name}_type").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("NEWID()").HasColumnName("id").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Type).HasColumnName("type").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName("user_by").HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName("service_by").HasColumnOrder(order++);
        });
        modelBuilder.Entity<TicketApproval>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(TicketApproval.TypeId), nameof(TicketApproval.RoleId) });
            var name = "approvals";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();

            entity.Property(e => e.Id).HasDefaultValueSql("NEWID()").HasColumnName("id").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.TypeId).HasColumnName("type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Order).HasColumnName("order").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Always).HasColumnName("always").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.RoleId).HasColumnName("role_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.GroupKey).HasColumnName("group_key").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName("user_by").HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName("service_by").HasColumnOrder(order++);

            entity.HasOne(d => d.Type).WithMany(p => p.Approvals).HasForeignKey(d => d.TypeId).OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_approvals_types");
            entity.HasOne(d => d.Role).WithMany(p => p.Approvals).HasForeignKey(d => d.RoleId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_approvals_roles");
        });
        modelBuilder.Entity<Ticket>(entity =>
        {
            var name = "tickets";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.UserId, $"{name}_user_id");
            entity.HasIndex(e => e.MainObjectKey, $"{name}_main_object_key");
            entity.HasIndex(e => e.OuterKey, $"{name}_outer_key");
            entity.HasIndex(e => e.Status, $"{name}_status");

            entity.Property(e => e.Id).HasDefaultValueSql("NEWID()").HasColumnName("id").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.TypeId).HasColumnName("type_id").HasColumnOrder(order++);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++);
            entity.Property(e => e.MainObjectType).HasColumnName("main_object_type").HasColumnOrder(order++);
            entity.Property(e => e.MainObjectKey).HasColumnName("main_object_key").HasColumnOrder(order++);
            entity.Property(e => e.OuterKey).HasColumnName("outer_key").HasColumnOrder(order++);
            entity.Property(e => e.Status).HasConversion<byte>().HasColumnName("status").HasColumnOrder(order++);
            entity.Property(e => e.LastSequence).HasColumnName("last_sequence").HasColumnOrder(order++);
            entity.Property(e => e.OriginalJson).HasColumnName("original_json").HasColumnOrder(order++);
            entity.Property(e => e.CurrentJson).HasColumnName("current_json").HasColumnOrder(order++);

            entity.HasOne(d => d.Type).WithMany(p => p.Tickets).HasForeignKey(d => d.TypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_tickets_types");
            entity.HasOne(d => d.User).WithMany(p => p.Tickets).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_tickets_users");
        });
        modelBuilder.Entity<RuleTicketLink>(entity =>
        {
            entity.ToTable("rule_links", schema);
            entity.HasKey(link => new { link.RuleType, link.RuleId, link.TicketId });
            entity.Property(link => link.RuleType).HasMaxLength(50).HasColumnName("rule_type");
            entity.Property(link => link.RuleId).HasColumnName("rule_id");
            entity.Property(link => link.TicketId).HasColumnName("ticket_id");
            entity.Property(link => link.Created).HasColumnName("created");
            entity.HasOne(link => link.Ticket).WithMany().HasForeignKey(link => link.TicketId);
        });
        modelBuilder.Entity<TicketStatus>(entity =>
        {
            var name = "statuses";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();

            entity.Property(e => e.Id).HasDefaultValueSql("NEWID()").HasColumnName("id").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.TicketId).HasColumnName("ticket_id").HasColumnOrder(order++);
            entity.Property(e => e.DateTimeUtc).HasColumnType("datetime").HasColumnName("datetime_utc").HasColumnOrder(order++);
            entity.Property(e => e.Status).HasConversion<byte>().HasColumnName("status").HasColumnOrder(order++);
            entity.Property(e => e.RoleId).HasColumnName("role_id").HasColumnOrder(order++);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++);
            entity.Property(e => e.Comment).HasColumnName("comment").HasColumnOrder(order++);

            entity.HasOne(d => d.Ticket).WithMany(p => p.Statuses).HasForeignKey(d => d.TicketId).OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_statuses_tickets");
            entity.HasOne(d => d.Role).WithMany(p => p.TicketStatuses).HasForeignKey(d => d.RoleId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_statuses_roles");
            entity.HasOne(d => d.User).WithMany(p => p.TicketStatuses).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_statuses_users");
        });
        modelBuilder.Entity<TicketAction>(entity =>
        {
            var name = "actions";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(x => new { x.TicketId, x.Id }, $"{name}_").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("NEWID()").HasColumnName("id").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.TicketId).HasColumnName("ticket_id").HasColumnOrder(order++);
            entity.Property(e => e.Sequence).HasColumnName("sequence").HasColumnOrder(order++);
            entity.Property(e => e.UserId).HasColumnName("user_id").HasColumnOrder(order++);
            entity.Property(e => e.DateTimeUtc).HasColumnName("date_time_utc").HasColumnOrder(order++);
            entity.Property(e => e.RequestJson).HasColumnName("request_json").HasColumnOrder(order++);
            entity.Property(e => e.ActionJson).HasColumnName("action_json").HasColumnOrder(order++);

            entity.HasOne(d => d.Ticket).WithMany(p => p.Actions).HasForeignKey(d => d.TicketId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_actions_tickets");
            entity.HasOne(d => d.User).WithMany(p => p.Actions).HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_actions_users");
        });
    }

    public static void Ip(ModelBuilder modelBuilder)
    {
        var schema = "ip";
        modelBuilder.Entity<Vrf>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "vrfs";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name");
            entity.HasIndex(e => e.Key, $"{name}_key");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Key).HasColumnName("key").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<Subnet>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(Subnet.VrfId) });
            var name = "subnets";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Mask, $"{name}_mask").IsUnique();
            entity.HasIndex(e => new { e.Start, e.End }, $"{name}_start_end");
            entity.HasIndex(e => e.Status, $"{name}_status");
            entity.HasIndex(e => e.Key, $"{name}_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Key).HasColumnName("key").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Mask).HasColumnName("mask").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Start).HasColumnName("start").HasColumnOrder(order++);
            entity.Property(e => e.End).HasColumnName("end").HasColumnOrder(order++);
            entity.Property(e => e.VrfId).HasColumnName("vrf_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Status).HasConversion<byte>().HasColumnName("status").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Vrf).WithMany(p => p.Subnets).HasForeignKey(d => d.VrfId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_subnets_vrfs");
        });
        modelBuilder.Entity<Ip>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, IpOwners);
            entity.HasAnnotation(CatalogHistoryParents, IpOwners);
            entity.HasAnnotation(CatalogReservation, nameof(IpAddressModel.TicketId));
            var name = "ips";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Address, $"{name}_ip").IsUnique();
            entity.HasIndex(e => e.Value, $"{name}_value").IsUnique();
            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName("sequence_id").UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Address).HasColumnName("ip").HasColumnOrder(order++).HasAnnotation(CatalogCreateOnly, true)
                .HasAnnotation(CatalogReplaceParents, IpOwners);
            entity.Property(e => e.Value).HasColumnName("value").HasColumnOrder(order++);
            entity.Property(e => e.TypeId).HasColumnName("type_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TicketId).HasColumnName("ticket_id").IsConcurrencyToken().HasColumnOrder(order++);
            entity.Property(e => e.ServerId).HasColumnName("server_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.BackupId).HasColumnName("backup_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ShdId).HasColumnName("shd_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.SanId).HasColumnName("san_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.VmId).HasColumnName("vm_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ClusterId).HasColumnName("cluster_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.OtherId).HasColumnName("other_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Type).WithMany(p => p.Ips).HasForeignKey(d => d.TypeId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ips_types");
            entity.HasOne(d => d.Server).WithMany(p => p.Ips).HasForeignKey(d => d.ServerId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ips_servers");
            entity.HasOne(d => d.Backup).WithMany(p => p.Ips).HasForeignKey(d => d.BackupId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ips_backups");
            entity.HasOne(d => d.Shd).WithMany(p => p.Ips).HasForeignKey(d => d.ShdId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ips_shds");
            entity.HasOne(d => d.San).WithMany(p => p.Ips).HasForeignKey(d => d.SanId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ips_sans");
            entity.HasOne(d => d.Vm).WithMany(p => p.Ips).HasForeignKey(d => d.VmId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ips_vms");
            entity.HasOne(d => d.Cluster).WithMany(p => p.Ips).HasForeignKey(d => d.ClusterId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ips_clusters");
            entity.HasOne(d => d.Other).WithMany(p => p.Ips).HasForeignKey(d => d.OtherId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_ips_others");
        });
        modelBuilder.Entity<IpType>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "types";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
    }

    public static void Rule(ModelBuilder modelBuilder)
    {
        var schema = "rule";
        modelBuilder.Entity<RuleServerNet>(entity =>
        {
            string[] parents = [nameof(RuleServerNet.SourceId), nameof(RuleServerNet.ObjectSourceId), nameof(RuleServerNet.TargetId), nameof(RuleServerNet.ObjectTargetId)];
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, parents);
            entity.HasAnnotation(CatalogHistoryParents, parents);
            var name = "server_nets";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.ObjectSourceId, e.ObjectTargetId, e.SourceId, e.TargetId, e.PortType, e.StartPort, e.EndPort }, $"{name}_source_id_target_id_port_type_start_port_end_port").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.SourceId).HasColumnName("source_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.TargetId).HasColumnName("target_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ObjectSourceId).HasColumnName("object_source_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ObjectTargetId).HasColumnName("object_target_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PortType).HasConversion<byte>().HasColumnName("port_type").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.StartPort).HasColumnName("start_port").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.EndPort).HasColumnName("end_port").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.AccessPermission).HasColumnName("access_permission").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Source).WithMany(p => p.ServerNetSources).HasForeignKey(d => d.SourceId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_source_server_nets_ips");
            entity.HasOne(d => d.Target).WithMany(p => p.ServerNetTargets).HasForeignKey(d => d.TargetId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_target_server_nets_ips");
            entity.HasOne(d => d.ObjectSource).WithMany(p => p.ServerNetSources).HasForeignKey(d => d.ObjectSourceId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_object_source_id_server_nets_objects");
            entity.HasOne(d => d.ObjectTarget).WithMany(p => p.ServerNetTargets).HasForeignKey(d => d.ObjectTargetId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_object_target_server_nets_objects");
        });
        modelBuilder.Entity<RuleUserNet>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            string[] parents = [nameof(RuleUserNet.ItSystemId), nameof(RuleUserNet.GroupId)];
            entity.HasAnnotation(CatalogDeleteParents, parents);
            entity.HasAnnotation(CatalogHistoryParents, parents);
            var name = "user_nets";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.ItSystemId, e.GroupId }, $"{name}_it_system_id_group_id").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("NEWID()").HasColumnName("id").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.ItSystemId).HasColumnName("it_system_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.GroupId).HasColumnName("group_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.ItSystem).WithMany(p => p.RuleUserNets).HasForeignKey(d => d.ItSystemId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_user_nets_it_systems");
            entity.HasOne(d => d.Group).WithMany(p => p.RuleUserNets).HasForeignKey(d => d.GroupId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_user_nets_groups");
        });
        modelBuilder.Entity<RuleUserNetAccess>(entity =>
        {
            string[] parents = [nameof(RuleUserNetAccess.UserNetId), nameof(RuleUserNetAccess.IpId)];
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, parents);
            entity.HasAnnotation(CatalogHistoryParents, parents);
            var name = "user_net_accesses";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.UserNetId, e.IpId, e.PortType, e.StartPort, e.EndPort }, $"{name}_user_net_id_ip_id_port_type_start_port_end_port").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("NEWID()").HasColumnName("id").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.UserNetId).HasColumnName("user_net_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.IpId).HasColumnName("ip_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PortType).HasConversion<byte>().HasColumnName("port_type").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.StartPort).HasColumnName("start_port").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.EndPort).HasColumnName("end_port").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.AccessPermission).HasColumnName("access_permission").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.UserNet).WithMany(p => p.UserNetAccesses).HasForeignKey(d => d.UserNetId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_user_net_accesses_user_nets");
            entity.HasOne(d => d.Ip).WithMany(p => p.UserNetAccesses).HasForeignKey(d => d.IpId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_user_net_accesses_vms");
        });
        modelBuilder.Entity<RuleExternalNet>(entity =>
        {
            string[] parents = [nameof(RuleExternalNet.IpId)];
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, parents);
            entity.HasAnnotation(CatalogHistoryParents, parents);
            var name = "external_nets";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.IpId, e.Port, e.Name, e.PortType, e.StartPort, e.EndPort }, $"{name}_ip_id_port_name_port_type_start_port_end_port").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PortType).HasConversion<byte>().HasColumnName("port_type").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.StartPort).HasColumnName("start_port").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.EndPort).HasColumnName("end_port").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.IpId).HasColumnName("ip_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Port).HasColumnName("port").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Ip).WithMany(p => p.ExternalNets).HasForeignKey(d => d.IpId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_external_nets_ips");
        });
        modelBuilder.Entity<RuleExternalIp>(entity =>
        {
            string[] parents = [nameof(RuleExternalIp.RuleId)];
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogBulkEdit, true);
            entity.HasAnnotation(CatalogDeleteParents, parents);
            entity.HasAnnotation(CatalogHistoryParents, parents);
            var name = "external_ips";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => new { e.RuleId, e.Ip }, $"{name}_rule_id_ip").IsUnique();
            entity.HasIndex(e => e.Ip, $"{name}_ip");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.RuleId).HasColumnName("rule_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Ip).HasColumnName("ip").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.EndIp).HasColumnName("end_ip").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Rule).WithMany(p => p.Ips).HasForeignKey(d => d.RuleId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_external_ips_external_nets");
        });
        modelBuilder.Entity<RuleNetObject>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "net_objects";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.Name, $"{name}_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.Name).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);
        });
        modelBuilder.Entity<RuleNetObjectSubnet>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, new[] { nameof(RuleNetObjectSubnet.ObjectId), nameof(RuleNetObjectSubnet.SubnetId) });
            entity.HasAnnotation(CatalogHistoryParents, new[] { nameof(RuleNetObjectSubnet.ObjectId) });
            var name = "net_object_subnets";
            var order = 0;
            entity.ToTable(name, schema, x => x.IsTemporal(t =>
            {
                t.HasPeriodStart(e => e.PeriodStart);
                t.HasPeriodEnd(e => e.PeriodEnd);
                t.UseHistoryTable("history_" + name, schema);
            }));
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.SubnetId).HasColumnName("subnet_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.ObjectId).HasColumnName("object_id").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.PeriodStart).HasColumnName(IAuditable.START).HasColumnOrder(order++);
            entity.Property(e => e.PeriodEnd).HasColumnName(IAuditable.END).HasColumnOrder(order++);
            entity.Property(e => e.UserBy).HasColumnName(IAuditable.USER).HasColumnOrder(order++);
            entity.Property(e => e.ServiceBy).HasColumnName(IAuditable.SERVICE).HasColumnOrder(order++);

            entity.HasOne(d => d.Subnet).WithMany(p => p.NetObjects).HasForeignKey(d => d.SubnetId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_net_object_subnets_subnets");
            entity.HasOne(d => d.Object).WithMany(p => p.Subnets).HasForeignKey(d => d.ObjectId).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_net_object_subnets_net_objects");
        });
    }

    public static void Group(ModelBuilder modelBuilder)
    {
        var schema = "group";
        modelBuilder.Entity<Group>(entity =>
        {
            entity.HasAnnotation(CatalogCreate, true);
            entity.HasAnnotation(CatalogDeleteParents, Array.Empty<string>());
            var name = "groups";
            var order = 0;
            entity.ToTable(name, schema);
            entity.HasKey(e => e.Id).IsClustered(false);
            entity.HasIndex(e => e.SequenceId, $"{name}_{ISequence.SEQUENCE}").IsUnique().IsClustered();
            entity.HasIndex(e => e.WhenChanged, $"{name}_when_changed");
            entity.HasIndex(e => e.Name, $"{name}_name");
            entity.HasIndex(e => e.DistinguishedName, $"{name}_distinguished_name");
            entity.HasIndex(e => e.Deleted, $"{name}_deleted");

            entity.Property(e => e.Id).HasColumnName("id").HasDefaultValueSql("NEWID()").HasColumnOrder(order++);
            entity.Property(e => e.SequenceId).HasColumnName(ISequence.SEQUENCE).UseIdentityColumn().HasColumnOrder(order++).Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Ignore);
            entity.Property(e => e.WhenChanged).HasColumnType("datetime").HasColumnName("when_changed").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Name).HasConversion(x => x.ToUpperInvariant(), x => x).HasColumnName("name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Description).HasColumnName("description").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.DistinguishedName).HasColumnName("distinguished_name").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
            entity.Property(e => e.Deleted).HasColumnName("deleted").HasColumnOrder(order++).HasAnnotation(CatalogEditable, true);
        });
    }
}
