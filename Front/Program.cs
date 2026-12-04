using Common.Models.Ticket;
using ServiceModel = Common.Models.Service.Service;
using DirectoryGroup = Common.Models.Group.Group;
using RoleModel = Common.Models.Role.Role;
using IChildUser = Common.Interfaces.IChildUser;
using Common.Models.Role;
using Common.Models.Team;
using TeamModel = Common.Models.Team.Team;
using DirectoryUser = Common.Models.User.User;
using Common.Models.ItSystem;
using ItSystemModel = Common.Models.ItSystem.ItSystem;
using VmModel = Common.Models.Vm.Vm;
using IpModel = Common.Models.Ip.Ip;
using Common.Models.Rule;
using static Front.Services.CatalogCollectionColumns;
using Common.Models.Ip;
using Front.UniversalTables.Configuration;
using static Front.UniversalTables.Configuration.ColumnReadRequirement;
using Common.Interfaces.Models;
using Common.Models.Backup;
using Common.Models.Vm;
using Common.Models.Shd;
using Common.Models.Handbook;
using Common.Models.Agreement;
using Common.Models.Hardware;
using Common.Ticket.Engine;
using Common.Ticket.Metadata;
using Common.Ticket.Services;
using Front;
using Common.Models.Sys;
using Front.Components;
using Front.Models.Cmdb.Hardware;
using Front.Models.Cmdb.Ip;
using Front.Models.Cmdb.ItSystem;
using Front.Models.Cmdb.Rule;
using Front.Services;
using Front.Services.Ticket;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.FileProviders;
using MudBlazor;
using MudBlazor.Services;
using NLog;
using NLog.Web;
using System.Globalization;
using Front.UniversalTables.Models;
using Front.UniversalTables.Drafts;
using Front.UniversalTables.Services;

var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();
try
{
    var builder = WebApplication.CreateBuilder(args);
    var defaultCulture = new CultureInfo("ru-RU");
    CultureInfo.DefaultThreadCurrentCulture = defaultCulture;
    CultureInfo.DefaultThreadCurrentUICulture = defaultCulture;
    builder.Services.AddRazorComponents().AddInteractiveServerComponents();
    if (File.Exists($"{AppContext.BaseDirectory}appsettings.{Environment.MachineName}.json"))
        builder.Configuration.AddJsonFile($"{AppContext.BaseDirectory}appsettings.{Environment.MachineName}.json").AddEnvironmentVariables();
    else builder.Configuration.AddJsonFile($"{AppContext.BaseDirectory}appsettings.json").AddEnvironmentVariables();
    if (!builder.Environment.IsDevelopment()) builder.Logging.ClearProviders();
    HexBox.Diagnostics.ApplicationConsole.Register(builder.Logging);
    builder.WebHost.UseNLog();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddAuthentication(builder.Configuration);
    builder.Services.AddHttpClient("cmdb").ConfigurePrimaryHttpMessageHandler(x => new HttpClientHandler() { ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => { return true; } });
    builder.Services.AddRazorPages();
    builder.Services.AddServerSideBlazor();
    builder.Services.AddResponseCompression(option => { option.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/octet-stream"]); });
    builder.Services.AddMudServices(option =>
    {
        option.SnackbarConfiguration.SnackbarVariant = Variant.Text;
        option.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight;
        option.SnackbarConfiguration.MaxDisplayedSnackbars = 2;
        option.SnackbarConfiguration.ClearAfterNavigation = true;
        option.SnackbarConfiguration.HideTransitionDuration = 200;
        option.SnackbarConfiguration.ShowTransitionDuration = 200;
        option.SnackbarConfiguration.VisibleStateDuration = 5000;
    });
    builder.Services.AddMudMarkdownServices();
    builder.Services.AddSignalR(e => { e.MaximumReceiveMessageSize = 102400000; });

    builder.Services.AddScoped<LocalStorageService>();
    builder.Services.AddScoped<LayoutService>();
    builder.Services.AddScoped<BackService>();
    builder.Services.AddScoped<IDirectorySync, DirectorySyncService>();
    builder.Services.AddScoped<ExcelService>();

    builder.Services.AddSingleton<TokenService>();
    builder.Services.AddSingleton<MetaDataService>();
    builder.Services.AddSingleton<EventHubService>();
    builder.Services.AddSingleton<ApplicationConsoleFeed>();
    builder.Services.AddSingleton<OnlineUserService>();
    builder.Services.AddScoped<CircuitHandler>(services => services.GetRequiredService<CurrentUserService>());
    builder.Services.AddSingleton<TicketCurrentUserService>();
    builder.Services.AddScoped<TicketViewerCircuit>();
    builder.Services.AddScoped<CircuitHandler>(services => services.GetRequiredService<TicketViewerCircuit>());
    builder.Services.AddSingleton<UserService>();
    builder.Services.AddSingleton<WebDataService>();
    builder.Services.AddSingleton<ITableFieldSettings>(services => services.GetRequiredService<WebDataService>());
    builder.Services.AddSingleton<ITableDefaultsProvider, CmdbTableDefaults>();

    builder.Services.AddHostedService<WorkerService>();

    builder.Services.AddSingleton(services => ModelRegistry.FromTypes(services.GetRequiredService<TableModelRegistry>().All
        .Select(model => model.Type).Where(type => type.IsDefined(typeof(HistoryTypeAttribute), false))));
    builder.Services.AddUniversalTables(registry =>
    {
        registry.ConfigurePresentation = Front.Components.Shared.UserTablePresentation.Configure;

        // настройка полей
        registry.Add<ItSystemModel>(ItSystemModel.OBJECT_TYPE, ItSystemModel.OBJECT_NAME, (services, columns) =>
        {
            var user = services.GetRequiredService<CurrentUserService>();
            var model = services.GetRequiredService<MetaDataService>().MetaData.GetValueOrDefault(ItSystemModel.OBJECT_TYPE);
            void Add<T>(System.Linq.Expressions.Expression<Func<ItSystemModel, T>> property, string title, int catalogOrder,
                int catalogWidth = 170, Func<ItSystemModel, string>? catalogText = null)
            {
                var name = ((System.Linq.Expressions.MemberExpression)property.Body).Member.Name;
                var field = model?.Fields.FirstOrDefault(f => f.Name == name);
                if (columns.IsCatalog || (user.IsAccess(model, EnumLevelAccess.TicketRead) && user.IsAccess(field, EnumLevelAccess.TicketRead)))
                {
                    var column = columns.Add(property).Title(title).CatalogLayout(catalogOrder, catalogWidth)
                        .Editable(user.IsAccess(model, EnumLevelAccess.TicketWrite) && user.IsAccess(field, EnumLevelAccess.TicketWrite), inCatalog: true);
                    if (columns.IsCatalog && catalogText is not null)
                    {
                        column.CatalogDisplay(catalogText);
                        column.Definition.ExportValue = row => catalogText((ItSystemModel)row);
                    }
                }
            }
            Add(x => x.Key, "Ключ", 0, 120, system => $"CMDB-{system.Key}");
            Add(x => x.Name, "Наименование", 1, 370);
            Add(x => x.Description, "Описание", 3, 240);
            Add(x => x.Passport, "Ссылка на паспорт системы", 10);
            Add(x => x.SmokeTest, "Ссылка на тест-кейс", 11);
            Add(x => x.License, "Тип лицензии", 12);
            Add(x => x.RBP, "РБП", 13);
            Add(x => x.TargetStatus, "Целевой статус", 14);
            Add(x => x.LifeCycle, "Жизненный цикл", 15);
            Add(x => x.Team, "Команда", 16);
            Add(x => x.DevelopmentDirection, "Направление разработки", 17);
            Add(x => x.ResourcePool, "Ресурсный пул", 18);
            Add(x => x.TargetApplication, "Целевое приложение", 19);
            Add(x => x.CriticalityClass, "Класс критичности", 20);
            Add(x => x.TechnologicalWindows, "Технологические окна", 21);
            Add(x => x.BOS, "Важно для БОС", 22);
            Add(x => x.COD, "ЦОД", 23);
            Add(x => x.MarlinUrl, "Ссылка в Marlin", 24);
            Add(x => x.Stack, "Стэк приложения", 25);
            Add(x => x.Certificate, "Сертификат", 26);
            Add(x => x.URL, "URL приложения", 27);
            Add(x => x.EndUsers, "Конечные пользователи", 28);
            Add(x => x.Monitoring, "Статус мониторинга", 29);
            Add(x => x.TypeService, "Внешний / Внутренний сервис", 30);
            if (columns.IsCatalog)
                columns.Add(x => x.Schema).Title("Архитектурная схема").CatalogLayout(31, 170)
                    .CatalogDisplay(system => string.IsNullOrEmpty(system.Schema) ? "" : "Есть схема");
            Add(x => x.ShortName, "Краткое наименование", 2, 200);
            if (columns.IsCatalog) Add(x => x.Deleted, "К удалению", 32, 110);
            void AddPeople<TLink>(System.Linq.Expressions.Expression<Func<ItSystemModel, ICollection<TLink>>> collection, string title, int order) where TLink : class, IModel, IChildUser, new()
            {
                string Label(TLink link) => columns.Data is { } data &&
                    link.User is { } user && data.CanReadCollectionItem(user)
                        ? user.MemberLabel(field => data.CanReadCollectionField(typeof(DirectoryUser), field)) : link.UserId.ToString();
                columns.AddCollection(collection, title, itemLabel: Label, format: links => string.Join(", ", links.Select(Label)),
                    canRead: [CollectionField(typeof(TLink), nameof(IChildUser.UserId)), Model(typeof(DirectoryUser))],
                    catalogFilterKey: link => link.UserId).CatalogLayout(order, 120);
            }
            AddPeople<ItSystemOwner>(system => system.Owners, "Бизнес-владельцы", 4);
            AddPeople<ItSystemExploitationPerson>(system => system.ExploitationPersons, "ИТ-владельцы", 5);
            AddPeople<ItSystemAdministrator>(system => system.Administrators, "Администраторы", 6);
            AddPeople<ItSystemArchitect>(system => system.Architects, "Архитекторы", 7);
            if (columns.IsCatalog)
                columns.AddCollection(x => x.RuleUserNets, "Группы сетевого доступа",
                    canRead: [CollectionField(typeof(RuleUserNet), nameof(RuleUserNet.GroupId)), Model(typeof(DirectoryGroup))],
                    itemLabel: link => columns.Data is { } data && data.CanReadField(typeof(DirectoryGroup), nameof(DirectoryGroup.Name)) &&
                        link.Group is { } group && data.CanReadCollectionItem(group)
                        ? group.Name : link.GroupId.ToString(), catalogFilterKey: link => link.GroupId).CatalogLayout(33, 160);
            if (columns.IsCatalog)
            {
                string ChildName(ItSystemDependency link) => link.Child is { } child && columns.Data?.CanReadCollectionItem(child) == true
                    ? child.Name : link.ChildId.ToString();
                columns.AddCollection(x => x.ServerDependencies, ItSystemDependency.TITLE, itemLabel: ChildName,
                    format: links => string.Join(", ", links.Select(ChildName)),
                    canRead: [CollectionField(typeof(ItSystemDependency), nameof(ItSystemDependency.ChildId)), CollectionField(typeof(ItSystemModel), nameof(ItSystemModel.Name))],
                    catalogFilterKey: link => link.ChildId).CatalogLayout(34, 210);
            }
            columns.AddCollection(x => x.Teams, ItSystemTeam.TITLE,
                format: teams => string.Join(", ", teams.Select(link => link.Team?.Name)),
                canRead: [CollectionField(typeof(ItSystemTeam), nameof(ItSystemTeam.TeamId)), CollectionField(typeof(TeamModel), nameof(TeamModel.Name))], catalogFilterKey: link => link.TeamId).CatalogLayout(8, 100);
            columns.AddCollection(x => x.Vms, VmModel.TITLE, itemLabel: vm =>
                columns.Data?.CanReadField(typeof(VmModel), nameof(VmModel.Name)) == true ? vm.Name : vm.Id.ToString()).CatalogLayout(9, 120);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(ItSystemModel.Name)), editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<ItSystemDependency>(ItSystemDependency.OBJECT_TYPE, ItSystemDependency.TITLE, (services, columns) =>
        {
            columns.Add(x => x.ParentId).Title("Родительская ИТ-система").Width(300)
                .Editable(false, onCatalogCreate: true).CatalogLabel(nameof(ItSystemModel.Name));
            var child = columns.Add(x => x.ChildId).Title("Дочерняя ИТ-система").Width(300)
                .Editable(false, onCatalogCreate: true).CatalogLabel(nameof(ItSystemModel.Name));
            if (columns.Data is { IsCatalogCreation: true } data &&
                data.CanReadField(typeof(ItSystemDependency), nameof(ItSystemDependency.ParentId)) &&
                data.CanReadField(typeof(ItSystemDependency), nameof(ItSystemDependency.ChildId)))
            {
                var links = services.GetRequiredService<WebDataService>().GetList<ItSystemDependency>(services.GetRequiredService<CurrentUserService>());
                var parents = links.ToLookup(link => link.ChildId, link => link.ParentId);
                var children = links.ToLookup(link => link.ParentId, link => link.ChildId);
                Guid? previousParent = null;
                HashSet<Guid> excluded = [];
                child.Predict<ItSystemModel>((draft, candidate) =>
                {
                    if (draft.GetValue(nameof(ItSystemDependency.ParentId)) is not Guid parentId) return false;
                    if (parentId != previousParent)
                    {
                        excluded.Clear();
                        var pending = new Stack<Guid>();
                        pending.Push(parentId);
                        while (pending.TryPop(out var id))
                            if (excluded.Add(id))
                                foreach (var parent in parents[id]) pending.Push(parent);
                        excluded.UnionWith(children[parentId]);
                        previousParent = parentId;
                    }
                    return !excluded.Contains(candidate.Id);
                });
            }
        }, catalogCreate: true, catalogDelete: new(nameof(ItSystemDependency.ChildId), nameof(ItSystemDependency.ParentId), nameof(ItSystemDependency.ChildId)),
            editCatalogFieldSettings: true, catalogDefault: true);

        void AddAssignment<T, TTarget>(System.Linq.Expressions.Expression<Func<T, Guid>> system,
            System.Linq.Expressions.Expression<Func<T, Guid>> target, string title, int systemWidth,
            Func<TTarget, Func<string, bool>, string?> label)
            where T : class, IModel, new() where TTarget : class, Common.Interfaces.Models.IModel
        {
            var systemField = ((System.Linq.Expressions.MemberExpression)system.Body).Member.Name;
            var targetField = ((System.Linq.Expressions.MemberExpression)target.Body).Member.Name;
            var model = new T();
            registry.Add<T>(model.GetObjectType(), model.GetObjectName(), (services, columns) =>
            {
                columns.Add(system).Editable(false, inCatalog: true).Title("ИТ-система").Width(systemWidth).CatalogLabel(nameof(ItSystemModel.Name));
                var targetColumn = columns.Add(target).Editable(false, inCatalog: true).Title(title).Width(300);
                targetColumn.CatalogLabel(label);
                if (typeof(T) == typeof(ItSystemTeam) && columns.Data is { Context.Mode: TableMode.Ticket } ticket)
                {
                    targetColumn.Definition.FormEditable = true;
                    var systemId = ticket.Rows(typeof(ItSystemModel)).Cast<ItSystemModel>().SingleOrDefault()?.Id;
                    var assigned = services.GetRequiredService<WebDataService>()
                        .GetList<ItSystemTeam>(services.GetRequiredService<CurrentUserService>())
                        .Where(link => link.ItSystemId == systemId).Select(link => link.TeamId).ToHashSet();
                    assigned.UnionWith(ticket.Rows(typeof(ItSystemTeam)).Cast<ItSystemTeam>()
                        .Where(link => !ticket.GetRowState(new(ItSystemTeam.OBJECT_TYPE, link.Id)).IsDeleted)
                        .Select(link => link.TeamId));
                    targetColumn.Predict<TeamModel>((_, team) => !assigned.Contains(team.Id));
                }
            }, catalogDefault: true, catalogCreate: true, catalogDelete: new(targetField, systemField, targetField), editCatalogFieldSettings: true, catalogMinWidth: 32);
            registry.Add<PassportAssignment<T>>(model.GetObjectType(), model.GetObjectName(), (_, columns) =>
            {
                var name = columns.Add(x => x.Name).Title(title).Width(320).Tooltip(row => row.ToDescription().DescriptionToRender());
                if (typeof(TTarget) == typeof(DirectoryUser))
                    name.Definition.CellTemplate = cell => ((PassportAssignment<T>)cell.Row).UserId is Guid id
                        ? Front.Components.Shared.UserView.ForId(id) : builder => builder.AddContent(0, cell.Value);
            }, isProjection: true);
        }
        void AddPersonAssignment<T>(System.Linq.Expressions.Expression<Func<T, Guid>> system)
            where T : class, IModel, IChildUser, new() =>
            AddAssignment<T, DirectoryUser>(system, x => x.UserId, "Пользователь", 310, (user, canRead) => user.ReadableName(canRead));

        AddPersonAssignment<ItSystemOwner>(x => x.ItSystemId);
        AddPersonAssignment<ItSystemExploitationPerson>(x => x.ItSystemId);
        AddPersonAssignment<ItSystemArchitect>(x => x.ItSystemId);
        AddPersonAssignment<ItSystemAdministrator>(x => x.ItSystemId);
        AddAssignment<ItSystemTeam, TeamModel>(x => x.ItSystemId, x => x.TeamId, "Команда", 170,
            (team, canRead) => canRead(nameof(TeamModel.Name)) ? team.Name : null);

        registry.Add<VmModel>(VmModel.OBJECT_TYPE, VmModel.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Наименование").Editable(inCatalog: true);
            columns.Add(x => x.On).Title("Вкл / выкл").Editable(inCatalog: true);
            columns.Add(x => x.UsageId).Title("Тип эксплуатации").Editable(inCatalog: true).CatalogLabel(nameof(Usage.Name));
            var physical = EnumVmType.Physical.ToGuid();
            var virtualType = EnumVmType.Virtual.ToGuid();
            object? PlacementType(FormDraft draft) => draft.GetValue(nameof(VmModel.TypeId))
                ?? (columns.IsCatalog ? (draft.Source as VmModel)?.TypeId : null);
            columns.Add(x => x.TypeId).Title("Тип сервера").Editable(inCatalog: true).CatalogLabel(nameof(VmType.Name))
                .ValuesChanged(values =>
                {
                    if (Equals(values[nameof(VmModel.TypeId)], physical)) values.Clear(nameof(VmModel.VirtualizationClusterId));
                    if (Equals(values[nameof(VmModel.TypeId)], virtualType)) values.Clear(nameof(VmModel.ServerId));
                });
            columns.Add(x => x.VirtualizationClusterId).Title("Кластер виртуализации").Editable(inCatalog: true).CatalogLabel(nameof(VmVirtualizationCluster.Name))
                .Disabled(draft => !Equals(PlacementType(draft), virtualType));
            columns.Add(x => x.ServerId).Title("Сервер").Editable(inCatalog: true)
                .Disabled(draft => !Equals(PlacementType(draft), physical))
                .CatalogLabel(nameof(HardwareServer.Hardware) + "." + nameof(HardwareMain.Name))
                .Predict<HardwareServer>((draft, server) => services.GetRequiredService<WebDataService>()
                    .IsServerAvailable(server, draft.Kind == ChangeKind.Edit ? draft.SourceId : null, columns.Data))
                .Definition.CopyValue = false;
            var siteAccess = columns.Data is { } source ? new HardwareSiteAccess(source) : null;
            columns.AddComputed(nameof(HardwareServer.Hardware.Site), vm => siteAccess?.Read(vm)?.Name ?? string.Empty,
                readPaths: HardwareSiteAccess.VmPaths)
                .Title("Площадка").Description("Площадка сервера ВМ или первого сервера её кластера виртуализации.").Width(90)
                .Definition.ReadAccessNote = HardwareSiteAccess.AccessNote;
            var system = columns.Add(x => x.ItSystemId).Title("ИТ-система").Editable(inCatalog: true).CatalogLabel(nameof(ItSystemModel.Name));
            system.Disabled(draft => draft.Kind == ChangeKind.Edit && draft.Source is VmModel { ClusterId: not null });
            columns.Add(x => x.OsId).Title("Операционная система").Editable(inCatalog: true).CatalogLabel(nameof(Os.Name));
            columns.Add(x => x.CpuCores).Title("Количество ядер CPU").Editable(inCatalog: true);
            columns.Add(x => x.RamMembers).Title("Количество RAM, GB").Editable(inCatalog: true);
            static string ReservationText(VmModel vm) => vm.Reservation ? "да" : "нет";
            columns.Add(x => x.Reservation).Title("Фиксированная производительность").Editable(inCatalog: true).CatalogDisplay(ReservationText).CatalogSort(ReservationText);
            columns.Add(x => x.Description).Title("Описание").Editable(inCatalog: true);
            columns.Add(x => x.FunctionId).Title("Тип функционала").Editable(inCatalog: true).CatalogLabel(nameof(VmFunction.Name));
            columns.Add(x => x.BackupTypeId).Title("Вариант резервного копирования").Editable(inCatalog: true).CatalogLabel(nameof(BackupType.Name));
            columns.Add(x => x.ClusterId).Title("Кластер").Editable(inCatalog: true).CatalogLabel(nameof(Cluster.Name))
                .Predict<Cluster>((draft, cluster) =>
                {
                    var systemId = draft.GetValue(nameof(VmModel.ItSystemId)) as Guid?;
                    if (columns.IsCatalog && draft.Source is VmModel vm)
                        systemId ??= vm.ItSystemId;
                    if (columns.Data is { Context.Mode: TableMode.Ticket } ticket)
                    {
                        // Снимок заявки содержит кластеры только текущего паспорта.
                        var passportId = ticket.Rows(typeof(ItSystemModel)).OfType<ItSystemModel>().SingleOrDefault()?.Id;
                        if (systemId is null || systemId == Guid.Empty) systemId = passportId;
                        if (!ticket.CanReadField(typeof(Cluster), nameof(Cluster.ItSystemId)))
                            return passportId.HasValue && systemId == passportId && ticket.Rows(typeof(Cluster)).Contains(cluster);
                    }
                    return systemId.HasValue && systemId != Guid.Empty && cluster.ItSystemId == systemId;
                }).Definition.InheritFromFixedParent = nameof(Cluster.ItSystemId);
            columns.Add(x => x.DnsName).Title("Dns имя").Editable(inCatalog: true);
            var disks = columns.AddCollection(x => x.Disks, "Диски", format: items => items.Sum(disk => disk.Capacity).ToString(),
                canRead: [CollectionField(typeof(VmDisk), nameof(VmDisk.Capacity))])
                .FilterValue(vm => vm.Disks.Sum(disk => disk.Capacity)).CatalogSort(vm => vm.Disks.Sum(disk => disk.Capacity)).Definition;
            disks.ExportValue = disks.FilterValue;
            if (columns.IsCatalog)
            {
                string OwnerLabel(VmOwner owner) => DirectoryLabel(owner.UserId);
                columns.AddCollection(x => x.Owners, VmOwner.TITLE, format: links => string.Join(", ", links.Select(OwnerLabel)),
                    canRead: [CollectionField(typeof(VmOwner), nameof(VmOwner.UserId)), Model(typeof(DirectoryUser))],
                    itemLabel: OwnerLabel, catalogFilterKey: link => link.UserId).Width(180);
            }
            var ips = columns.AddCollection(x => x.Ips, "IP адреса", format: items => string.Join(", ", items.Select(ip => ip.Address)),
                canRead: [CollectionField(typeof(IpModel), nameof(IpModel.Address))], requireForeignKey: !columns.IsCatalog);
            List<IpModel> Addresses(VmModel vm) => (List<IpModel>)ips.Definition.Read(vm)!;
            if (columns.IsCatalog && columns.Data?.CanReadField(typeof(IpModel), nameof(IpModel.Value)) == true)
                ips.CatalogSort(vm => Addresses(vm).Min(ip => (long?)ip.Value));
            if (columns.Data is { } sourceData &&
                sourceData.CanReadCollectionField(typeof(IpModel), nameof(IpModel.TypeId)) && sourceData.CanReadCollectionField(typeof(IpType), nameof(IpType.Name)))
            {
                ips.SearchText(vm => string.Join(", ", Addresses(vm).Select(ip =>
                {
                    var type = columns.IsCatalog ? ip.Type?.Name : sourceData.ResolveReference(typeof(IpType), ip.TypeId)?.Label;
                    return type is null ? ip.Address : $"{ip.Address} ({type})";
                })));
            }
            string DirectoryLabel(Guid userId)
            {
                var person = services.GetRequiredService<WebDataService>().User.FindById(userId);
                return columns.Data is { } data && person is not null && data.CanReadCollectionItem(person)
                    ? person.MemberLabel(field => data.CanReadCollectionField(typeof(DirectoryUser), field)) : userId.ToString();
            }
            string AdminNames(VmModel vm) => columns.Data?.CanReadCollectionField(typeof(VmAdmin), nameof(VmAdmin.UserId)) == true
                ? string.Join(", ", vm.Admins.Select(admin => DirectoryLabel(admin.UserId))) : string.Empty;
            string AdminLogins(VmModel vm) => columns.Data?.CanReadCollectionField(typeof(VmAdmin), nameof(VmAdmin.Logins)) == true
                ? string.Join(", ", vm.Admins.Select(admin => string.IsNullOrWhiteSpace(admin.Logins) ?
                    (columns.Data.CanReadCollectionField(typeof(VmAdmin), nameof(VmAdmin.UserId)) ? DirectoryLabel(admin.UserId) : null) : admin.Logins))
                : AdminNames(vm);
            if (columns.IsCatalog)
            {
                columns.AddCollection(x => x.Aliases, "Алиасы", format: items => string.Join(", ", items.Select(alias => alias.Name)),
                    canRead: [CollectionField(typeof(VmAlias), nameof(VmAlias.Name))])
                    .CatalogSort(vm => string.Join(", ", vm.Aliases.Select(alias => alias.Name)));
                columns.AddCollection(x => x.Softwares, "Программы", format: items => string.Join(", ", items.Select(software => software.Name)),
                    canRead: [CollectionField(typeof(VmSoftware), nameof(VmSoftware.Name))])
                    .CatalogSort(vm => string.Join(", ", vm.Softwares.Select(software => software.Name)));
            }
            else
            {
                columns.Add(x => x.Aliases).Title("Алиасы");
                columns.Add(x => x.Softwares).Title("Программы");
            }
            columns.Add(x => x.Admins).Title("Администраторы").CatalogDisplay(AdminNames)
                .SearchText(AdminLogins).CatalogSort(AdminLogins);
            const string catalogDateFormat = "yyyy-MM-dd HH:mm";
            columns.Add(x => x.CreateUtc).Title("Дата создания").CatalogDisplay(vm => vm.CreateUtc.ToString(catalogDateFormat))
                .SearchText(vm => vm.CreateUtc.ToString()).Definition.FormVisible = false;
            columns.Add(x => x.UpdateUtc).Title("Дата изменения").CatalogDisplay(vm => vm.UpdateUtc.ToString(catalogDateFormat))
                .SearchText(vm => vm.UpdateUtc.ToString()).Definition.FormVisible = false;
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(VmModel.Name), nameof(VmModel.ItSystemId), nameof(VmModel.ClusterId))
            { ConfirmationMessage = "Перед удалением ВМ удалите или перенесите её зависимые записи отдельными операциями." },
            catalogBulkEdit: true, catalogHistoryRestore: true, editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<VmDisk>(VmDisk.OBJECT_TYPE, VmDisk.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.VmId).Title("Виртуальная машина").Editable(inCatalog: true).CatalogLabel(nameof(VmModel.Name));
            columns.Add(x => x.LunId).Title("Лун").Editable(inCatalog: true).CatalogLabel(nameof(ShdLun.Name));
            columns.Add(x => x.Number).Title("Диск в vsphere").Editable(inCatalog: true);
            columns.Add(x => x.Capacity).Title("Объем, Гб").Editable(inCatalog: true);
            columns.Add(x => x.Mount).Title("Точка монтирования").Editable(inCatalog: true);
            columns.Add(x => x.Limit).Title("Лимит").Editable(inCatalog: true);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(VmDisk.Number), nameof(VmDisk.VmId)),
            catalogBulkEdit: true, catalogHistoryRestore: true, editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<VmSoftware>(VmSoftware.OBJECT_TYPE, VmSoftware.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Программа").Editable(inCatalog: true);
            columns.Add(x => x.VmId).Title("Виртуальная машина").Editable(inCatalog: true).CatalogLabel(nameof(VmModel.Name));
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(VmSoftware.Name), nameof(VmSoftware.VmId)),
            catalogBulkEdit: true, catalogHistoryRestore: true, editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<VmAdmin>(VmAdmin.OBJECT_TYPE, VmAdmin.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.VmId).Title("Виртуальная машина").Editable(inCatalog: true).CatalogLabel(nameof(VmModel.Name));
            columns.Add(x => x.UserId).Title("Пользователь").Editable(inCatalog: true)
                .Reference<DirectoryUser>(row => columns.IsCatalog ? row.User :
                    columns.Data?.ResolveReference(typeof(DirectoryUser), row.UserId)?.Item as DirectoryUser)
                .CatalogLabel<DirectoryUser>((user, read) => user.ReadableName(read));
            columns.Add(x => x.Logins).Title("Unix логины").Editable(inCatalog: true);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(VmAdmin.UserId), nameof(VmAdmin.VmId)),
            catalogBulkEdit: true, catalogHistoryRestore: true, editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<Cluster>(Cluster.OBJECT_TYPE, Cluster.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Имя кластера").Editable(inCatalog: true);
            columns.Add(x => x.MethodId).Title("Метод кластеризации").Editable(inCatalog: true).CatalogLabel(nameof(ClusterMethod.Name));
            columns.Add(x => x.ItSystemId).Title("ИТ-система").Editable(inCatalog: true).CatalogLabel(nameof(ItSystemModel.Name))
                .Disabled(draft => draft.Kind == ChangeKind.Edit && draft.Source is Cluster { Vms.Count: > 0 });
            columns.Add(x => x.Description).Title("Примечания").Editable(inCatalog: true);
            columns.AddCollection(x => x.Ips, "IP адреса", format: ips => string.Join(", ", ips.Select(ip => ip.Address)),
                canRead: [CollectionField(typeof(IpModel), nameof(IpModel.Address))]);
            if (columns.IsCatalog)
                columns.AddCollection(x => x.Aliases, "Алиасы", format: aliases => string.Join(", ", aliases.Select(alias => alias.Name)),
                    canRead: [CollectionField(typeof(VmAlias), nameof(VmAlias.Name))]);
            else columns.Add(x => x.Aliases).Title("Алиасы");
            columns.AddCollection(x => x.DnsNames, VmDnsName.TITLE, format: names => string.Join(", ", names.Select(dns => dns.Name)),
                canRead: [CollectionField(typeof(VmDnsName), nameof(VmDnsName.Name))]);
            columns.AddCollection(x => x.Vms, VmModel.TITLE, format: vms => string.Join(", ", vms.Select(vm => vm.Name)),
                canRead: [CollectionField(typeof(VmModel), nameof(VmModel.Name))]);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(Cluster.Name), nameof(Cluster.ItSystemId))
            { ConfirmationMessage = "Перед удалением кластера отвяжите все ВМ. Удалите или перенесите его IP-адреса, DNS-имена и алиасы отдельными операциями." },
            catalogBulkEdit: true, catalogHistoryRestore: true, editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<VmDnsName>(VmDnsName.OBJECT_TYPE, VmDnsName.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Имя").Editable(inCatalog: true);
            columns.Add(x => x.ClusterId).Title("Кластер").Editable(inCatalog: true).CatalogLabel(nameof(Cluster.Name));
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(VmDnsName.Name), nameof(VmDnsName.ClusterId)),
            catalogBulkEdit: true, catalogHistoryRestore: true, editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<VmAlias>(VmAlias.OBJECT_TYPE, VmAlias.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Алиас").Editable(inCatalog: true);
            columns.Add(x => x.VmId).Title("Виртуальная машина").Editable(inCatalog: true).CatalogLabel(nameof(VmModel.Name))
                .Disabled(draft => draft.IsFixed(nameof(VmAlias.ClusterId)))
                .ValuesChanged(values => { if (values[nameof(VmAlias.VmId)] is Guid) values.Clear(nameof(VmAlias.ClusterId)); });
            columns.Add(x => x.ClusterId).Title("Кластер").Editable(inCatalog: true).CatalogLabel(nameof(Cluster.Name))
                .Disabled(draft => draft.IsFixed(nameof(VmAlias.VmId)))
                .ValuesChanged(values => { if (values[nameof(VmAlias.ClusterId)] is Guid) values.Clear(nameof(VmAlias.VmId)); });
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(VmAlias.Name), nameof(VmAlias.VmId), nameof(VmAlias.ClusterId)) { MutuallyExclusive = true },
            catalogBulkEdit: true, catalogHistoryRestore: true, editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<IpModel>(IpModel.OBJECT_TYPE, IpModel.OBJECT_NAME, IpTableConfiguration.Configure,
            catalogDefault: true, catalogMinWidth: 32, editCatalogFieldSettings: true, catalogBulkEdit: true,
            catalogAssignmentFields: [nameof(IpModel.Address), .. IpTableConfiguration.OwnerFields],
            catalogReplacement: new(nameof(IpModel.Address), IpTableConfiguration.OwnerFields),
            catalogDelete: new(nameof(IpModel.Address), IpTableConfiguration.OwnerFields)
            { ConfirmationMessage = "Перед удалением IP снимите связанные правила на оборудовании и удалите их записи в CMDB." });
        registry.Add<Subnet>(Subnet.OBJECT_TYPE, Subnet.OBJECT_NAME, IpTableConfiguration.ConfigureSubnet,
            catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(Subnet.Mask), nameof(Subnet.VrfId)), editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<Vrf>(Vrf.OBJECT_TYPE, Vrf.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Key).Editable(false, inCatalog: true).Title("Ключ").Width(100);
            columns.Add(x => x.Name).Editable(false, inCatalog: true).Title("Наименование").Width(170);
            columns.Add(x => x.Description).Editable(false, inCatalog: true).Title("Описание").Width(200);
            columns.AddCollection(x => x.Subnets, Subnet.TITLE, itemLabel: subnet =>
                columns.Data?.CanReadField(typeof(Subnet), nameof(Subnet.Mask)) == true ? subnet.Mask : subnet.Id.ToString()).Width(200);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(Vrf.Name)), editCatalogFieldSettings: true, catalogMinWidth: 32);
        RuleTableConfiguration.Register(registry);

        static TableColumn AddKeyColumn<T>(Columns<T> columns, IReadOnlyDictionary<Guid, string> keyNames) where T : class, IModel
        {
            var column = columns.Add(x => x.Id).Title("Ключ").Width(100).Editable(false);
            column.Display(row => TableOptions.FormatKey(row.Id, keyNames));
            column.Definition.KeyNames = keyNames;
            return column.Definition;
        }

        void AddHandbook<T>(System.Linq.Expressions.Expression<Func<T, string>> name,
            System.Linq.Expressions.Expression<Func<T, string?>> detail,
            string collection,
            (int Name, int Detail) catalogWidths, IReadOnlyDictionary<Guid, string>? keyNames = null)
            where T : class, IModel, new()
        {
            var model = new T();
            registry.Add<T>(model.GetObjectType(), model.GetObjectName(), (services, columns) =>
            {
                if (keyNames is not null) AddKeyColumn(columns, keyNames);
                var nameColumn = columns.Add(name).Title("Наименование");
                var detailColumn = columns.Add(detail).Title("Описание");
                var vmColumn = AddRelatedChildren(services, columns, collection, (VmModel vm) =>
                    columns.IsCatalog && columns.Data?.CanReadField(typeof(VmModel), nameof(VmModel.Name)) == true
                        ? vm.Name : vm.Id.ToString());
                if (columns.IsCatalog)
                {
                    nameColumn.Width(catalogWidths.Name).Editable(inCatalog: true);
                    detailColumn.Width(catalogWidths.Detail).Editable(inCatalog: true);
                    vmColumn.Width(110);
                }
            }, catalogDefault: true, catalogCreate: true, catalogCreationKeys: keyNames?.Keys.ToArray(), editCatalogFieldSettings: true,
                catalogMinWidth: 32, catalogDelete: new(nameof(Common.Interfaces.Models.IName.Name)) { ProtectedKeys = keyNames?.Keys.ToHashSet() });
        }
        AddHandbook<Usage>(x => x.Name, x => x.Description, nameof(Usage.Vms), catalogWidths: (150, 350));
        AddHandbook<VmType>(x => x.Name, x => x.Description, nameof(VmType.Vms), catalogWidths: (120, 400),
            keyNames: Enum.GetValues<EnumVmType>().ToDictionary(type => type.ToGuid(), type => type.ToString()));
        static string HardwareLabel<T>(ITableDataSource? data, T row, HardwareMain? hardware) where T : Common.Interfaces.Models.IModel =>
            hardware is not null && data?.CanReadField(typeof(T), nameof(row.Id)) == true &&
            data.CanReadField(typeof(HardwareMain), nameof(HardwareMain.Name)) && data.CanReadCollectionItem(hardware)
                ? hardware.Name : row.Id.ToString();

        registry.Add<VmVirtualizationCluster>(VmVirtualizationCluster.OBJECT_TYPE, VmVirtualizationCluster.OBJECT_NAME, (services, columns) =>
        {
            var data = columns.Data;
            columns.Add(x => x.Name).Title("Наименование").Width(220).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(330).Editable(false, inCatalog: true);
            var siteAccess = data is null ? null : new HardwareSiteAccess(data);
            columns.AddComputed(nameof(HardwareMain.Site), cluster => siteAccess?.Read(cluster)?.Name ?? string.Empty,
                readPaths: [HardwareSiteAccess.ClusterPath])
                .Title("Площадка").Width(90).Tooltip(cluster =>
                {
                    if (data is null || siteAccess?.Read(cluster) is not { } site) return _ => { };
                    return Common.Models.ModelDescription.Join(site.Name,
                        data.CanReadField(typeof(Site), nameof(Site.Description)) ? site.Description : null,
                        data.CanReadField(typeof(Site), nameof(Site.Address)) ? site.Address : null).DescriptionToRender();
                }).Definition.ReadAccessNote = HardwareSiteAccess.AccessNote;
            columns.AddCollection(x => x.Servers, HardwareServer.TITLE, itemLabel: server =>
                HardwareLabel(data, server, server.Hardware)).Width(110);
            AddRelatedChildren(services, columns, nameof(VmVirtualizationCluster.Vms), (VmModel vm) =>
                data?.CanReadField(typeof(VmModel), nameof(VmModel.Name)) == true ? vm.Name : vm.Id.ToString()).Width(110);
            columns.AddCollection(x => x.Luns, ShdLunCluster.TITLE, itemLabel: link =>
                link.Lun is { } lun && data?.CanReadField(typeof(ShdLunCluster), nameof(ShdLunCluster.LunId)) == true &&
                data.CanReadField(typeof(ShdLun), nameof(ShdLun.Name)) && data.CanReadCollectionItem(lun)
                    ? lun.Name : link.Id.ToString()).Width(110);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(VmVirtualizationCluster.Name)),
            editCatalogFieldSettings: true, catalogMinWidth: 32);
        AddHandbook<VmFunction>(x => x.Name, x => x.Description, nameof(VmFunction.Vms), catalogWidths: (250, 400));
        AddHandbook<BackupType>(x => x.Name, x => x.Description, nameof(BackupType.Vms), catalogWidths: (220, 330));
        void AddCatalogHandbook<T>(Action<Front.UniversalTables.Configuration.Columns<T>> configure, CatalogParentage? deletion = null, IReadOnlyList<Guid>? creationKeys = null)
            where T : class, IModel, new()
        {
            var model = new T();
            registry.Add<T>(model.GetObjectType(), model.GetObjectName(), (_, columns) => configure(columns), catalogDefault: true,
                catalogCreate: true, catalogCreationKeys: creationKeys, catalogDelete: deletion ?? new(nameof(Common.Interfaces.Models.IName.Name)), editCatalogFieldSettings: true, catalogMinWidth: 32);
        }

        registry.Add<Agreement>(Agreement.OBJECT_TYPE, Agreement.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Имя договора").Width(200).Editable(false, inCatalog: true);
            columns.Add(x => x.Active).Title("Действующий").Width(120).Editable(false, inCatalog: true);
            columns.Add(x => x.TypeId).Title("Тип договора").Width(200).Editable(false, inCatalog: true).CatalogLabel(nameof(AgreementType.Name));
            columns.Add(x => x.TeamId).Title("Команда").Width(150).Editable(false, inCatalog: true)
                .CatalogLabel(nameof(TeamModel.Name));
            columns.Add(x => x.ContragentId).Title("Контрагент").Width(300).Editable(false, inCatalog: true).CatalogLabel(nameof(Contragent.Name));
            string HardwareName(HardwareMain item) => columns.Data?.CanReadField(typeof(HardwareMain), nameof(HardwareMain.Name)) == true ? item.Name : item.Id.ToString();
            columns.AddCollection(nameof(Agreement.PurchaseHardwares), row => RelatedRows(services, columns, row, nameof(Agreement.PurchaseHardwares), (HardwareMain h) => h.PurchaseId),
                nameof(HardwareMain.PurchaseId), "Закупка", itemLabel: HardwareName).Width(140);
            columns.AddCollection(nameof(Agreement.SupportHardwares), row => RelatedRows(services, columns, row, nameof(Agreement.SupportHardwares), (HardwareMain h) => h.SupportId),
                nameof(HardwareMain.SupportId), "Поддержка", itemLabel: HardwareName).Width(140);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(Agreement.Name), nameof(Agreement.TypeId), nameof(Agreement.TeamId), nameof(Agreement.ContragentId)));
        registry.Add<Contragent>(Contragent.OBJECT_TYPE, Contragent.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Название компании").Width(220).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Примечания").Width(400).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Agreements, Agreement.TITLE, itemLabel: item =>
                columns.Data?.CanReadField(typeof(Agreement), nameof(Agreement.Name)) == true ? item.Name : item.Id.ToString()).Width(120);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(Contragent.Name)));
        registry.Add<AgreementType>(AgreementType.OBJECT_TYPE, AgreementType.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Тип договора").Width(220).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Пояснения").Width(500).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Agreements, Agreement.TITLE, itemLabel: item =>
                columns.Data?.CanReadField(typeof(Agreement), nameof(Agreement.Name)) == true ? item.Name : item.Id.ToString()).Width(110);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(AgreementType.Name)));
        registry.Add<SupportType>(SupportType.OBJECT_TYPE, SupportType.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Тип поддержки").Width(240).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Пояснения").Width(500).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Hardwares, HardwareMain.TITLE, itemLabel: item =>
                columns.Data?.CanReadField(typeof(HardwareMain), nameof(HardwareMain.Name)) == true ? item.Name : item.Id.ToString()).Width(150);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(SupportType.Name)),
            editCatalogFieldSettings: true, catalogMinWidth: 32);

        registry.Add<HardwareVendor>(HardwareVendor.OBJECT_TYPE, HardwareVendor.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Вендор").Width(170).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(300).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Models, HardwareModel.TITLE, itemLabel: model =>
                columns.Data?.CanReadField(typeof(HardwareModel), nameof(HardwareModel.Name)) == true ? model.Name : model.Id.ToString()).Width(110);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(HardwareVendor.Name)));
        var hardwareKeyNames = Enum.GetValues<EnumHardwareType>().ToDictionary(type => type.ToGuid(), type => type.ToString());
        registry.Add<HardwareType>(HardwareType.OBJECT_TYPE, HardwareType.OBJECT_NAME, (_, columns) =>
        {
            var key = AddKeyColumn(columns, hardwareKeyNames);
            if (columns.IsCatalog && columns.Data is { } data)
            {
                key.CellHref = cell =>
                {
                    var target = HardwareTableConfiguration.CatalogForModelType(cell.Entity.Id);
                    return data.CanReadReferenceType(target) ? $"/types/{registry.Get(target).ObjectType.ToLowerInvariant()}" : null;
                };
            }
            columns.Add(x => x.Name).Title("Тип оборудования").Width(180).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(400).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Models, HardwareModel.TITLE, itemLabel: model =>
                columns.Data?.CanReadField(typeof(HardwareModel), nameof(HardwareModel.Name)) == true ? model.Name : model.Id.ToString()).Width(110);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogCreationKeys: HardwareTypeGuid.GetList(), catalogDelete: new(nameof(HardwareType.Name))
        {
            ProtectedKeys = Enum.GetValues<EnumHardwareType>().Where(type => type <= EnumHardwareType.TapeLibrary).Select(type => type.ToGuid()).ToHashSet()
        });
        registry.Add<HardwareUsageType>(HardwareUsageType.OBJECT_TYPE, HardwareUsageType.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Режим эксплуатации").Width(250).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(400).Editable(false, inCatalog: true);
            columns.AddCollection(nameof(HardwareUsageType.Hardwares), row => RelatedRows(services, columns, row, nameof(HardwareUsageType.Hardwares), (HardwareMain h) => h.UsageTypeId),
                nameof(HardwareMain.UsageTypeId), HardwareMain.TITLE, itemLabel: item =>
                columns.Data?.CanReadField(typeof(HardwareMain), nameof(HardwareMain.Name)) == true ? item.Name : item.Id.ToString()).Width(140);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(HardwareUsageType.Name)));
        registry.Add<HardwareModel>(HardwareModel.OBJECT_TYPE, HardwareModel.OBJECT_NAME, (services, columns) =>
        {
            IEnumerable<HardwareMain> Equipment(HardwareModel model) =>
                RelatedRows(services, columns, model, nameof(HardwareModel.Hardwares), (HardwareMain h) => h.ModelId);

            columns.Add(x => x.Name).Title("Модель").Width(310).Editable(false, inCatalog: true);
            columns.Add(x => x.TypeId).Title("Тип оборудования").Width(160).Editable(false, inCatalog: true).CatalogLabel(nameof(HardwareType.Name))
                .Disabled(draft => draft.Kind == ChangeKind.Edit && draft.Source is HardwareModel model && Equipment(model).Any());
            columns.Add(x => x.VendorId).Title("Вендор").Width(110).Editable(false, inCatalog: true).CatalogLabel(nameof(HardwareVendor.Name));
            columns.AddCollection(nameof(HardwareModel.Hardwares), Equipment, nameof(HardwareMain.ModelId), HardwareMain.TITLE, itemLabel: item =>
                columns.Data?.CanReadField(typeof(HardwareMain), nameof(HardwareMain.Name)) == true ? item.Name : item.Id.ToString()).Width(140);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(HardwareModel.Name), nameof(HardwareModel.TypeId), nameof(HardwareModel.VendorId)));
        registry.Add<SiteType>(SiteType.OBJECT_TYPE, SiteType.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Тип площадки").Width(200).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Sites, Site.TITLE, itemLabel: site =>
                columns.Data?.CanReadField(typeof(Site), nameof(Site.Name)) == true ? site.Name : site.Id.ToString()).Width(110);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(SiteType.Name)));
        registry.Add<Site>(Site.OBJECT_TYPE, Site.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Имя площадки").Width(150).Editable(false, inCatalog: true);
            columns.Add(x => x.TypeId).Title("Тип площадки").Width(130).Editable(false, inCatalog: true).CatalogLabel(nameof(SiteType.Name));
            columns.Add(x => x.Address).Title("Адрес площадки").Width(450).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Примечания").Width(400).Editable(false, inCatalog: true);
            columns.AddCollection(nameof(Site.Hardwares), row => RelatedRows(services, columns, row, nameof(Site.Hardwares), (HardwareMain h) => h.SiteId),
                nameof(HardwareMain.SiteId), HardwareMain.TITLE, itemLabel: item =>
                columns.Data?.CanReadField(typeof(HardwareMain), nameof(HardwareMain.Name)) == true ? item.Name : item.Id.ToString()).Width(150);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(Site.Name), nameof(Site.TypeId)));
        HardwareTableConfiguration.Register(registry);

        registry.Add<Os>(Os.OBJECT_TYPE, Os.OBJECT_NAME, (services, columns) =>
        {
            var data = columns.IsCatalog ? columns.Data : null;
            columns.Add(x => x.Name).Title("Наименование").Width(280).Editable(false, inCatalog: true);
            columns.Add(x => x.Support).Title("Поддержка").Width(110).Editable(false, inCatalog: true)
                .CatalogDisplay(os => os.Support ? "да" : "нет");
            columns.Add(x => x.Type).Title("Тип").Width(110).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(270).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Servers, HardwareServer.TITLE, itemLabel: server =>
                HardwareLabel(data, server, server.Hardware)).Width(110);
            AddRelatedChildren(services, columns, nameof(Os.Vms), (VmModel vm) =>
                data?.CanReadField(typeof(VmModel), nameof(VmModel.Name)) == true ? vm.Name : vm.Id.ToString()).Width(110);
            columns.AddCollection(x => x.Backups, HardwareBackup.TITLE, itemLabel: backup =>
                HardwareLabel(data, backup, backup.Hardware)).Width(110);
            columns.AddCollection(x => x.Others, HardwareOther.TITLE, itemLabel: other =>
                HardwareLabel(data, other, other.Hardware)).Width(110);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(Os.Name)),
            editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<CpuType>(CpuType.OBJECT_TYPE, CpuType.OBJECT_NAME, (services, columns) =>
        {
            var data = columns.IsCatalog ? columns.Data : null;
            columns.Add(x => x.Name).Title("Тип процессора").Width(300).Editable(false, inCatalog: true);
            columns.Add(x => x.Frequency).Title("Частота процессора").Width(160).Editable(false, inCatalog: true);
            columns.Add(x => x.Cores).Title("Ядра процессора").Width(140).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Servers, HardwareServer.TITLE, itemLabel: item =>
                HardwareLabel(data, item, item.Hardware)).Width(140);
            columns.AddCollection(x => x.Backups, HardwareBackup.TITLE, itemLabel: item =>
                HardwareLabel(data, item, item.Hardware)).Width(140);
            columns.AddCollection(x => x.Others, HardwareOther.TITLE, itemLabel: item =>
                HardwareLabel(data, item, item.Hardware)).Width(140);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(CpuType.Name)),
            editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<RamType>(RamType.OBJECT_TYPE, RamType.OBJECT_NAME, (services, columns) =>
        {
            var data = columns.IsCatalog ? columns.Data : null;
            columns.Add(x => x.Name).Title("Тип памяти").Width(150).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Servers, HardwareServer.TITLE, itemLabel: item =>
                HardwareLabel(data, item, item.Hardware)).Width(110);
            columns.AddCollection(x => x.Backups, HardwareBackup.TITLE, itemLabel: item =>
                HardwareLabel(data, item, item.Hardware)).Width(110);
            columns.AddCollection(x => x.Others, HardwareOther.TITLE, itemLabel: item =>
                HardwareLabel(data, item, item.Hardware)).Width(110);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(RamType.Name)),
            editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<RaidType>(RaidType.OBJECT_TYPE, RaidType.OBJECT_NAME, (services, columns) =>
        {
            var data = columns.IsCatalog ? columns.Data : null;
            columns.Add(x => x.Name).Title("Тип RAID").Width(180).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(350).Editable(false, inCatalog: true);
            columns.AddCollection(nameof(RaidType.Shds), row => RelatedRows(services, columns, row, nameof(RaidType.Shds), (HardwareShd child) => child.RaidId),
                nameof(HardwareShd.RaidId), HardwareShd.TITLE, itemLabel: item =>
                HardwareLabel(data, item, item.Hardware)).Width(110);
            columns.AddCollection(nameof(RaidType.Backups), row => RelatedRows(services, columns, row, nameof(RaidType.Backups), (HardwareBackup child) => child.RaidId),
                nameof(HardwareBackup.RaidId), HardwareBackup.TITLE, itemLabel: item =>
                HardwareLabel(data, item, item.Hardware)).Width(110);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(RaidType.Name)));
        registry.Add<ShdLunCluster>(ShdLunCluster.OBJECT_TYPE, ShdLunCluster.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.LunId).Title("LUN").Width(210).Editable(false, inCatalog: true).CatalogLabel(nameof(ShdLun.Name));
            columns.Add(x => x.ClusterId).Title("Кластер").Width(150).Editable(false, inCatalog: true).CatalogLabel(nameof(VmVirtualizationCluster.Name));
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(ShdLunCluster.LunId), nameof(ShdLunCluster.ClusterId), nameof(ShdLunCluster.LunId)));
        registry.Add<ShdLun>(ShdLun.OBJECT_TYPE, ShdLun.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Имя LUN").Width(210).Editable(false, inCatalog: true);
            columns.Add(x => x.ShdId).Title("СХД").Width(150).Editable(false, inCatalog: true)
                .CatalogLabel(nameof(HardwareShd.Hardware) + "." + nameof(HardwareMain.Name));
            columns.Add(x => x.Capacity).Title("Объём диска на массиве, Гб").Width(190).Editable(false, inCatalog: true);
            columns.Add(x => x.StorageDrs).Title("sDRS").Width(150).Editable(false, inCatalog: true);
            columns.Add(x => x.Policy).Title("Политика").Width(170).Editable(false, inCatalog: true);
            static long TotalCapacity(List<VmDisk> disks) => disks.Sum(disk => (long)disk.Capacity);
            AddRelatedChildren<ShdLun, VmDisk>(services, columns, nameof(ShdLun.Disks), format: disks => $"{disks.Count} / {TotalCapacity(disks)}",
                canRead: [CollectionField(typeof(VmDisk), nameof(VmDisk.Capacity))],
                label: disk => disk.Capacity.ToString(), catalogSort: disks => TotalCapacity(disks)).Width(170);
            columns.AddCollection(x => x.Clusters, ShdLunCluster.TITLE, itemLabel: link =>
                link.Cluster is { } cluster && columns.Data?.CanReadField(typeof(ShdLunCluster), nameof(ShdLunCluster.ClusterId)) == true &&
                columns.Data.CanReadField(typeof(VmVirtualizationCluster), nameof(VmVirtualizationCluster.Name)) && columns.Data.CanReadCollectionItem(cluster)
                    ? cluster.Name : link.Id.ToString()).Width(170);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(ShdLun.Name), nameof(ShdLun.ShdId)));
        registry.Add<ShdDiskType>(ShdDiskType.OBJECT_TYPE, ShdDiskType.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Наименование").Width(150).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(350).Editable(false, inCatalog: true);
            columns.AddCollection(nameof(ShdDiskType.Shds), row => RelatedRows(services, columns, row, nameof(ShdDiskType.Shds), (HardwareShd child) => child.DiskTypeId),
                nameof(HardwareShd.DiskTypeId), HardwareShd.TITLE, itemLabel: shd =>
                HardwareLabel(columns.Data, shd, shd.Hardware)).Width(110);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(ShdDiskType.Name)));
        registry.Add<ShdTier>(ShdTier.OBJECT_TYPE, ShdTier.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Наименование").Width(150).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(400).Editable(false, inCatalog: true);
            columns.AddCollection(nameof(ShdTier.Shds), row => RelatedRows(services, columns, row, nameof(ShdTier.Shds), (HardwareShd child) => child.TierId),
                nameof(HardwareShd.TierId), HardwareShd.TITLE, itemLabel: shd =>
                HardwareLabel(columns.Data, shd, shd.Hardware)).Width(110);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(ShdTier.Name)));
        registry.Add<ClusterMethod>(ClusterMethod.OBJECT_TYPE, ClusterMethod.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Наименование").Width(280).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(280).Editable(false, inCatalog: true);
            columns.Add(x => x.Notes).Title("Примечания").Width(280).Editable(false, inCatalog: true);
            AddRelatedChildren(services, columns, nameof(ClusterMethod.Clusters), (Cluster cluster) =>
                columns.IsCatalog && columns.Data?.CanReadField(typeof(Cluster), nameof(Cluster.Name)) == true
                    ? cluster.Name : cluster.Id.ToString()).Width(110);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(ClusterMethod.Name)),
            editCatalogFieldSettings: true, catalogMinWidth: 32);
        void AddMembers<TParent, TLink>(Front.UniversalTables.Configuration.Columns<TParent> columns,
            System.Linq.Expressions.Expression<Func<TParent, ICollection<TLink>>> members, int width, string? id = null)
            where TParent : class, IModel, new() where TLink : class, IModel, IChildUser, new()
        {
            var data = columns.Data;
            string MemberLabel(TLink link)
            {
                if (link.User is not { } user || data is null || !data.CanReadCollectionItem(user)) return link.UserId.ToString();
                bool CanRead(string field) => data.CanReadCollectionField(typeof(DirectoryUser), field);
                return user.MemberLabel(CanRead);
            }
            columns.AddCollection(members, new TLink().GetTitle(), format: links => string.Join(", ", links.Select(MemberLabel)),
                canRead: [CollectionField(typeof(TLink), nameof(IChildUser.UserId)), Model(typeof(DirectoryUser))],
                itemLabel: MemberLabel, catalogFilterKey: link => link.UserId, id: id).Width(width);
        }
        registry.Add<TeamModel>(TeamModel.OBJECT_TYPE, TeamModel.OBJECT_NAME, (_, columns) =>
        {
            var data = columns.Data;
            columns.Add(x => x.Name).Editable(false, inCatalog: true).Title("Наименование").Width(170);
            columns.Add(x => x.Description).Editable(false, inCatalog: true).Title("Описание").Width(300);
            columns.Add(x => x.GroupId).Editable(false, inCatalog: true).Title("Группа").Width(170).CatalogLabel(nameof(TeamGroup.Name))
                .Disabled(draft => draft.Kind == ChangeKind.Edit && data is CatalogTableData<TeamModel> catalog && !catalog.CanEditGroup(draft.Root.Id));
            AddMembers(columns, x => x.TeamUsers, 120);
            AddMembers(columns, x => x.Owners, 170);
            columns.AddCollection(x => x.ItSystems, ItSystemModel.TITLE,
                itemLabel: link => data?.CanReadField(typeof(ItSystemModel), nameof(ItSystemModel.Name)) == true ? link.ItSystem.Name : link.ItSystemId.ToString(),
                catalogTarget: link => link.ItSystem).Width(120);
            columns.AddCollection(x => x.Hardwares, HardwareMain.TITLE, itemLabel: item =>
                data?.CanReadField(typeof(HardwareMain), nameof(HardwareMain.Name)) == true ? item.Name : item.Id.ToString()).Width(120);
            columns.AddCollection(x => x.Agreements, Agreement.TITLE, itemLabel: item =>
                data?.CanReadField(typeof(Agreement), nameof(Agreement.Name)) == true ? item.Name : item.Id.ToString()).Width(120);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(TeamModel.Name), nameof(TeamModel.GroupId)), editCatalogFieldSettings: true, catalogMinWidth: 32);
        AddCatalogHandbook<TeamUser>(columns =>
        {
            columns.Add(x => x.Groups).Editable(false, inCatalog: true).Title("Группы").Width(200);
            columns.Add(x => x.TeamId).Editable(false, inCatalog: true).Title("Команда").Width(170).CatalogLabel(nameof(TeamModel.Name))
                .Predict<TeamModel>((_, team) => !team.GroupId.HasValue);
            columns.Add(x => x.UserId).Editable(false, inCatalog: true).Title("Пользователь").Width(300).CatalogLabel<DirectoryUser>((user, canRead) => user.ReadableName(canRead));
        }, deletion: new(nameof(TeamUser.UserId), nameof(TeamUser.TeamId), nameof(TeamUser.UserId)));
        AddCatalogHandbook<TeamOwner>(columns =>
        {
            columns.Add(x => x.TeamId).Editable(false, onCatalogCreate: true).Title("Команда").Width(170).CatalogLabel(nameof(TeamModel.Name));
            columns.Add(x => x.UserId).Editable(false, onCatalogCreate: true).Title("Пользователь").Width(300).CatalogLabel<DirectoryUser>((user, canRead) => user.ReadableName(canRead));
        }, deletion: new(nameof(TeamOwner.UserId), nameof(TeamOwner.TeamId), nameof(TeamOwner.UserId)));
        AddCatalogHandbook<TeamGroup>(columns =>
        {
            columns.Add(x => x.Name).Editable(false, inCatalog: true).Title("Имя").Width(170);
            columns.Add(x => x.UpdatedUtc).Editable(false, inCatalog: true).Title("Дата изменения").Width(170);
        });
        AddCatalogHandbook<DirectoryUser>(columns =>
        {

            columns.Add(x => x.WhenChanged).Editable(false, inCatalog: true).Title("Дата изменения").Width(170);
            columns.Add(x => x.Photo).Editable(false, inCatalog: true).Title("Фото").Width(100)
                .FilterValue(row => row.Photo == null ? 0 : row.Photo.Length).CatalogSort(row => row.Photo?.Length ?? 0)
                .Display(row => row.Photo is { Length: > 0 } photo ? $"{photo.Length} Б" : string.Empty);
            columns.Add(x => x.DepartmentFullName).Editable(false, inCatalog: true).Title("Полное подразделение").Width(200);
            columns.Add(x => x.Manager).Editable(false, inCatalog: true).Title("Руководитель").Width(200);
            columns.Add(x => x.Telephone).Editable(false, inCatalog: true).Title("Телефон").Width(200);
            columns.Add(x => x.Mobile).Editable(false, inCatalog: true).Title("Мобильный телефон").Width(200);
            columns.Add(x => x.DistinguishedName).Editable(false, inCatalog: true).Title("Distinguished Name").Width(200);
            columns.Add(x => x.LastName).Editable(false, inCatalog: true).Title("Фамилия").Width(150);
            columns.Add(x => x.FirstName).Editable(false, inCatalog: true).Title("Имя").Width(150);
            columns.Add(x => x.MiddleName).Editable(false, inCatalog: true).Title("Отчество").Width(150);
            columns.Add(x => x.Login).Editable(false, inCatalog: true).Title("Логин").Width(150);
            columns.Add(x => x.Mail).Editable(false, inCatalog: true).Title("Почта").Width(150);
            columns.Add(x => x.Title).Editable(false, inCatalog: true).Title("Должность").Width(300);
            columns.Add(x => x.DepartmentName).Editable(false, inCatalog: true).Title("Подразделение").Width(300);
            columns.Add(x => x.Disable).Editable(false, inCatalog: true).Title("Отключен").Width(100);
            columns.Add(x => x.Deleted).Editable(false, inCatalog: true).Title("Удален").Width(100);
        }, deletion: new(nameof(DirectoryUser.Login)));
        AddCatalogHandbook<DirectoryGroup>(columns =>
        {

            columns.Add(x => x.WhenChanged).Editable(false, inCatalog: true).Title("Дата изменения").Width(170);            columns.Add(x => x.DistinguishedName).Editable(false, inCatalog: true).Title("Distinguished Name").Width(200);
            columns.Add(x => x.Name).Editable(false, inCatalog: true).Title("Наименование").Width(350);
            columns.Add(x => x.Description).Editable(false, inCatalog: true).Title("Описание").Width(600);
            columns.Add(x => x.Deleted).Editable(false, inCatalog: true).Title("Удален").Width(100);
        });
        AddCatalogHandbook<ServiceModel>(columns =>
        {
            columns.Add(x => x.Disabled).Editable(false, inCatalog: true).Title("Выключен").Width(200);
            columns.Add(x => x.Name).Editable(false, inCatalog: true).Title("Наименование").Width(170);
            columns.Add(x => x.Description).Editable(false, inCatalog: true).Title("Описание").Width(300);
        });
        registry.Add<VmOwner>(VmOwner.OBJECT_TYPE, VmOwner.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.VmId).Editable(false, inCatalog: true).Title("ВМ").Width(310).CatalogLabel(nameof(VmModel.Name));
            columns.Add(x => x.UserId).Editable(false, inCatalog: true).Title("Пользователь").Width(300)
                .CatalogLabel<DirectoryUser>((user, canRead) => user.ReadableName(canRead));
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32, catalogDelete: new(nameof(VmOwner.UserId), nameof(VmOwner.VmId), nameof(VmOwner.UserId)));
        AddCatalogHandbook<RoleModel>(columns =>
        {
            var data = columns.Data;
            columns.AddComputed("IsSystem", x => RoleGuid.GetList().Contains(x.Id)).Title("Системная").Width(90);
            columns.Add(x => x.Name).Editable(false, inCatalog: true).Title("Наименование").Width(300)
                .Disabled(draft => draft.Kind == ChangeKind.Edit && draft.Source is RoleModel role && RoleGuid.GetList().Contains(role.Id));
            columns.AddCollection(x => x.Accesses, RoleAccess.TITLE,
                itemLabel: access => data?.CanReadField(typeof(RoleAccess), nameof(RoleAccess.Access)) == true ? access.Access : access.Id.ToString(),
                catalogFilterByLabel: true, id: "RoleAccesses").Width(125);
            columns.Add(x => x.Description).Editable(false, inCatalog: true).Title("Описание").Width(300);
            columns.AddCollection(x => x.Services, RoleService.TITLE,
                canRead: [CollectionField(typeof(RoleService), nameof(RoleService.ServiceId))],
                itemLabel: link => data?.CanReadField(typeof(ServiceModel), nameof(ServiceModel.Name)) == true && data.CanReadCollectionItem(link.Service)
                    ? link.Service.Name : link.ServiceId.ToString(), catalogFilterKey: link => link.ServiceId, id: "RoleServices").Width(125);
            columns.AddCollection(x => x.Teams, RoleTeam.TITLE,
                canRead: [CollectionField(typeof(RoleTeam), nameof(RoleTeam.TeamId))],
                itemLabel: link => data?.CanReadField(typeof(TeamModel), nameof(TeamModel.Name)) == true && data.CanReadCollectionItem(link.Team)
                    ? link.Team.Name : link.TeamId.ToString(), catalogFilterKey: link => link.TeamId, id: "RoleTeams").Width(115);
            AddMembers(columns, x => x.Users, 220, "RoleUsers");
            foreach (var column in columns.Items.Where(column => column.CollectionPresentation is not null))
                column.SettingsObjectType = RoleModel.OBJECT_TYPE;
        }, deletion: new(nameof(RoleModel.Name)) { ProtectedKeys = RoleGuid.GetList().ToHashSet() });
        registry.Add<RoleAccess>(RoleAccess.OBJECT_TYPE, RoleAccess.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.RoleId).Title("Роль").Width(200).CatalogLabel(nameof(RoleModel.Name));
            columns.Add(x => x.Access).Title("Доступ").Width(200);
            columns.Add(x => x.Level).Title("Уровень доступа").Width(300);
        }, catalogDefault: true, editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<RoleUser>(RoleUser.OBJECT_TYPE, RoleUser.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.RoleId).Editable(false, inCatalog: true).Title("Роль").Width(170).CatalogLabel(nameof(RoleModel.Name));
            columns.Add(x => x.UserId).Editable(false, inCatalog: true).Title("Пользователь").Width(300).CatalogLabel<DirectoryUser>((user, canRead) => user.ReadableName(canRead));
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32, catalogDelete: new(nameof(RoleUser.UserId), nameof(RoleUser.RoleId), nameof(RoleUser.UserId)));
        AddCatalogHandbook<RoleService>(columns =>
        {
            columns.Add(x => x.RoleId).Editable(false, inCatalog: true).Title("Роль").Width(170).CatalogLabel(nameof(RoleModel.Name));
            columns.Add(x => x.ServiceId).Editable(false, inCatalog: true).Title("Сервис").Width(300).CatalogLabel(nameof(ServiceModel.Name));
        }, deletion: new(nameof(RoleService.ServiceId), nameof(RoleService.RoleId), nameof(RoleService.ServiceId)));
        registry.Add<RoleTeam>(RoleTeam.OBJECT_TYPE, RoleTeam.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.RoleId).Editable(false, inCatalog: true).Title("Роль").Width(170).CatalogLabel(nameof(RoleModel.Name));
            columns.Add(x => x.TeamId).Editable(false, inCatalog: true).Title("Команда").Width(300).CatalogLabel(nameof(TeamModel.Name));
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32, catalogDelete: new(nameof(RoleTeam.TeamId), nameof(RoleTeam.RoleId), nameof(RoleTeam.TeamId)));
        AddCatalogHandbook<TicketType>(columns =>
        {
            columns.Add(x => x.Name).Editable(false, inCatalog: true).Title("Наименование").Width(200);
            columns.Add(x => x.Description).Editable(false, inCatalog: true).Title("Описание").Width(300);
            columns.Add(x => x.Type).Editable(false, inCatalog: true).Title("Тип объекта").Width(200);
            columns.AddCollection(x => x.Approvals, TicketApproval.TITLE, format: approvals => approvals.Count.ToString(),
                itemLabel: approval => columns.Data?.CanReadField(typeof(TicketApproval), nameof(TicketApproval.RoleId)) == true &&
                    columns.Data.CanReadField(typeof(RoleModel), nameof(RoleModel.Name)) && columns.Data.CanReadCollectionItem(approval.Role)
                        ? approval.Role.Name : approval.Id.ToString()).Width(300);
        });
        AddCatalogHandbook<TicketApproval>(columns =>
        {
            columns.Add(x => x.TypeId).Editable(false, inCatalog: true).Title("Тип").Width(300).CatalogLabel(nameof(TicketType.Name));
            columns.Add(x => x.Order).Editable(false, inCatalog: true).Title("Порядок").Width(80);
            columns.Add(x => x.Always).Editable(false, inCatalog: true).Title("Всегда").Width(80);
            columns.Add(x => x.RoleId).Editable(false, inCatalog: true).Title("Роль").Width(300).CatalogLabel(nameof(RoleModel.Name));
            columns.Add(x => x.GroupKey).Editable(false, inCatalog: true).Title("Группа").Width(150);
        }, deletion: new(nameof(TicketApproval.RoleId), nameof(TicketApproval.TypeId), nameof(TicketApproval.RoleId)));
        registry.Add<FieldSetting>(FieldSetting.OBJECT_TYPE, FieldSetting.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Type).Editable(false, inCatalog: true).Title("Тип").Width(100);
            columns.Add(x => x.Field).Editable(false, inCatalog: true).Title("Свойство").Width(100);
            columns.Add(x => x.Description).Editable(false, inCatalog: true).Title("Описание").Width(400);
            columns.Add(x => x.Title).Editable(false, inCatalog: true).Title("Заголовок").Width(200);
            columns.Add(x => x.Order).Editable(false, inCatalog: true).Title("Порядок").Width(100);
            columns.Add(x => x.Width).Editable(false, inCatalog: true).Title("Ширина, пиксели").Width(100);
            columns.Add(x => x.Visible).Editable(false, inCatalog: true).Title("Видимость столбца").Width(100);
        }, catalogDefault: true, catalogCreate: true, catalogDelete: new(nameof(FieldSetting.Field)),
            editCatalogFieldSettings: true, catalogMinWidth: 32);
        registry.Add<IpType>(IpType.OBJECT_TYPE, IpType.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.Name).Title("Наименование").Width(170).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(200).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Ips, IpModel.TITLE, itemLabel: ip =>
                columns.Data?.CanReadField(typeof(IpModel), nameof(IpModel.Address)) == true ? ip.Address : ip.Id.ToString()).Width(130);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(IpType.Name))
            { ConfirmationMessage = "Удаление возможно, когда у типа нет IP-адресов, включая зарезервированные заявками." });
    });
    builder.Services.AddUniversalTableForms();
    builder.Services.AddHttpClient("TicketApi", http => http.BaseAddress = new Uri(builder.Configuration["TicketApi:BaseUrl"] ?? throw new InvalidOperationException("Не задан TicketApi:BaseUrl.")));
    builder.Services.AddScoped<TicketEditor>();
    builder.Services.AddSingleton<EditorObjectFactory>();
    builder.Services.AddSingleton<HistoryEngine>();
    builder.Services.AddSingleton<BulkDeletePlanner>();
    builder.Services.AddSingleton<RestorePlanner>();
    builder.Services.AddSingleton<CommandPlanner>();
    builder.Services.AddScoped<RoleAccessCommands>();
    builder.Services.AddScoped<ICommandTransport, TableCommandTransport>();
    builder.Services.AddScoped<ITableLayoutStore, TableLayoutStore>();
    builder.Services.AddScoped<IDeletionService, DeletionService>();

    builder.Services.AddScoped<EditorStateDiffer>();
    builder.Services.AddScoped(services => TicketChangeLabels.Create(services.GetRequiredService<WebDataService>(), services.GetRequiredService<CurrentUserService>()));
    builder.Services.AddScoped<ChangePresenter>();
    builder.Services.AddScoped<ChangeViewBuilder>();

    var app = builder.Build();
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
    app.UseStaticFiles();
    var fileStorage = app.Configuration.GetValue<string>("FileStorage");
    if (Directory.Exists(fileStorage))
    {
        var storage = Path.GetFullPath(fileStorage, AppDomain.CurrentDomain.BaseDirectory);
        var legacySchemas = Path.Combine(storage, "it_systems") + Path.DirectorySeparatorChar;
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(storage),
            RequestPath = Configure.FILES_STORAGE,
            OnPrepareResponse = file =>
            {
                if (file.File.PhysicalPath?.StartsWith(legacySchemas, StringComparison.OrdinalIgnoreCase) != true) return;
                var response = file.Context.Response;
                response.StatusCode = StatusCodes.Status404NotFound;
                response.ContentLength = 0;
                response.Headers.CacheControl = "no-store";
                response.Body = Stream.Null;
            }
        });
    }
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseAntiforgery();
    app.UseRequestLocalization(new RequestLocalizationOptions().AddSupportedCultures(["ru-RU", "en-US"]).AddSupportedUICultures(["ru-RU", "en-US"]));
    app.MapGet("/login", async (HttpContext context, Guid? returnKey, string? redirectUri) =>
    {
        var properties = new AuthenticationProperties { RedirectUri = "/" };
        if (returnKey.HasValue)
            properties.Items[LoginReturnUrlStore.PropertyKey] = returnKey.Value.ToString("N");
        else if (!string.IsNullOrEmpty(redirectUri))
        {
            // Existing login links can contain an absolute URL on this Front.
            var origin = new Uri($"{context.Request.Scheme}://{context.Request.Host.ToUriComponent()}/");
            if (Uri.TryCreate(origin, redirectUri, out var page) && page.Scheme == origin.Scheme && page.Authority == origin.Authority)
                properties.RedirectUri = page.PathAndQuery + page.Fragment;
        }
        await context.ChallengeAsync(OpenIdConnectDefaults.AuthenticationScheme, properties);
    });
    app.MapGet("/logout", async (HttpContext context, string redirectUri = "/") =>
    {
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await context.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme, new AuthenticationProperties { RedirectUri = redirectUri });
    });
    app.MapCmdbEndpoints();
    app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
    app.Run();
}
catch (Exception ex)
{
    logger.Error(ex.ToString());
    throw;
}
finally
{
    LogManager.Shutdown();
}
