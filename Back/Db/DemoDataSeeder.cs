using NetTools;
using System.Net;
using System.Transactions;

namespace Back.Db;

internal static class DemoDataSeeder
{
    private const string SeedKey = "CMDB_DEMO_DATA_V1";

    public static async Task<int> SeedAsync(IDbContextFactory<DataContext> factory, CancellationToken cancellationToken)
    {
    
            await using var context = await factory.CreateDbContextAsync(cancellationToken);
            //if (await context.Set<DefaultSetting>().AnyAsync(x => x.Key == SeedKey, cancellationToken))
            //    return 0;

            AddDemoData(context);
            context.Add(new DefaultSetting { Key = SeedKey, Value = "1" });
            return await context.SaveChangesAsync(cancellationToken) - 1;

    }

    private static void AddDemoData(DataContext context)
    {
        const long firstDemoKey = 9_000_001;
        const string subnetMask = "192.0.2.0/24";
        var subnetRange = IPAddressRange.Parse(subnetMask);

        var team = new Team { Name = "DEMO — Эксплуатация платформы" };
        var os = new Os { Name = "DEMO — Linux", Type = EnumOsType.Unix, Support = true };
        var usage = new Usage { Name = "DEMO — Тестовая среда" };
        var clusterMethod = new ClusterMethod { Name = "DEMO — Активный/активный" };
        var appFunction = new VmFunction { Name = "DEMO — Сервер приложений" };
        var dbFunction = new VmFunction { Name = "DEMO — Сервер базы данных" };
        var ipType = new IpType { Name = "DEMO — Основной IP" };

        var vrf = new Vrf { Key = firstDemoKey, Name = "DEMO — Тестовая зона" };
        var subnet = new Subnet
        {
            Key = firstDemoKey,
            Mask = subnetMask,
            Start = subnetRange.Begin.ConvertFromIpAddressToLong(),
            End = subnetRange.End.ConvertFromIpAddressToLong(),
            Status = EnumSubnetStatus.Active,
            Vrf = vrf
        };

        var virtualizationCluster = new VmVirtualizationCluster { Name = "demo-hypervisor-cluster" };
        var site = new Site
        {
            Name = "DEMO — Учебный ЦОД",
            Address = "Демонстрационная площадка",
            Type = new SiteType { Name = "DEMO — ЦОД" }
        };
        var hardware = new HardwareMain
        {
            Name = "demo-hypervisor-01",
            SerialNumber = "DEMO-HV-001",
            InventoryNumber = "DEMO-INV-001",
            Rack = "D01",
            RackUnit = "12",
            UsageTypeId = DefaultGuid.ND,
            Site = site,
            Team = team,
            Model = new HardwareModel
            {
                Name = "DEMO Rack 2U",
                Vendor = new HardwareVendor { Name = "DEMO Systems" },
                TypeId = EnumHardwareType.ServerRack.ToGuid()
            }
        };
        var server = new HardwareServer
        {
            Hardware = hardware,
            Cluster = virtualizationCluster,
            Os = os,
            CpuTypeId = DefaultGuid.ND,
            RamTypeId = DefaultGuid.ND,
            CpuCores = 32,
            RamMembers = 128
        };
        context.AddRange(subnet, server);

        string[] systemNames = ["Каталог услуг", "Внутренний портал", "Мониторинг"];
        for (var index = 0; index < systemNames.Length; index++)
        {
            var name = $"demo-is-{index + 1:D2}";
            var system = new ItSystem
            {
                Key = firstDemoKey + index,
                Name = $"DEMO — {systemNames[index]}",
                ShortName = name,
                Description = "Демонстрационная ИТ-система для проверки паспорта и связей CMDB."
            };
            system.Teams.Add(new ItSystemTeam { Team = team });
            var cluster = new Cluster
            {
                Name = $"{name}-app",
                Method = clusterMethod,
                ItSystem = system
            };
            cluster.DnsNames.Add(new VmDnsName { Name = $"{cluster.Name}.example.test" });

            for (var node = 0; node < 3; node++)
            {
                var isDatabase = node == 2;
                var vmName = isDatabase ? $"{name}-db-01" : $"{name}-app-{node + 1:D2}";
                var address = $"192.0.2.{10 + index * 10 + node}";
                var vm = new Vm
                {
                    Name = vmName,
                    DnsName = $"{vmName}.example.test",
                    On = node != 1 || index != 2,
                    TypeId = EnumVmType.Virtual.ToGuid(),
                    Os = os,
                    Usage = usage,
                    ItSystem = system,
                    Cluster = isDatabase ? null : cluster,
                    VirtualizationCluster = virtualizationCluster,
                    Function = isDatabase ? dbFunction : appFunction,
                    CpuCores = isDatabase ? 8 : 4,
                    RamMembers = isDatabase ? 16 : 8
                };
                vm.Ips.Add(new Ip
                {
                    Address = address,
                    Value = IPAddress.Parse(address).ConvertFromIpAddressToLong(),
                    Type = ipType
                });
                context.Add(vm);
            }
        }
    }
}
